using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using System.Text;
using System.Text.RegularExpressions;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Service for transforming DDL scripts (Stored Procedures, Views, Functions).
/// Responsible for converting CREATE/ALTER scripts into interactive forms (with DECLARE variables)
/// that the user can test directly in the editor, as well as reversing the process.
/// </summary>
public class SpWorkflowService : ISpWorkflowService
{
   // ==========================================
   // 1. CONSTANTS AND MARKERS
   // ==========================================

   private const string HEADER_START = "/* =========================================================";
   private const string HEADER_END = "   ========================================================= */";

   private const string PARAMS_START = "/* -- @DbManagerPro: PARAMS_START -- */";
   private const string PARAMS_END = "/* -- @DbManagerPro: PARAMS_END -- */";


   // ==========================================
   // 2. LOGIC FOR STORED PROCEDURES
   // ==========================================

   /// <summary>
   /// Converts a CREATE/ALTER PROCEDURE script into a testable Query with DECLARE variables.
   /// Allows the user to F5 the code inside the procedure without having to save it first.
   /// </summary>
   public string ConvertSpToQuery(string schema, string spName, string spDefinition)
   {
      // Regex that catches the name, parameters (everything up to the word AS), and the procedure body (everything after AS)
      var match = Regex.Match(spDefinition, @"(?si)(?:CREATE|ALTER)\s+(?:PROCEDURE|PROC)\s+(.*?)(?=\bAS\b)\bAS\b(.*)");

      if (!match.Success)
      {
         // Fallback if we cannot parse for some reason
         return $"-- Failed to parse procedure {schema}.{spName}\n{spDefinition}";
      }

      string rawSignature = match.Groups[1].Value.Trim();
      string body = match.Groups[2].Value;

      // Remove the procedure name from the signature so only parameters remain
      string procNamePattern = $@"(?i)\[?{schema}\]?\.\[?{spName}\]?|\[?{spName}\]?";
      string paramString = Regex.Replace(rawSignature, procNamePattern, "").Trim();

      // Remove outer parentheses around parameters if they exist
      if (paramString.StartsWith("(") && paramString.EndsWith(")"))
      {
         paramString = paramString.Substring(1, paramString.Length - 2).Trim();
      }

      var sb = new StringBuilder();

      // 1. GENERATE HEADER
      sb.AppendLine(HEADER_START);
      sb.AppendLine("   @DbManagerPro: SP_EDIT_MODE");
      sb.AppendLine($"   @Schema: {schema}");
      sb.AppendLine($"   @Procedure: {spName}");
      sb.AppendLine("   =========================================================");
      sb.AppendLine("   WARNING: Do not delete these comments! They are used to ");
      sb.AppendLine("   reverse-generate the ALTER PROCEDURE script.");
      sb.AppendLine(HEADER_END);
      sb.AppendLine();

      // 2. GENERATE PARAMETERS (DECLARE block)
      sb.AppendLine(PARAMS_START);

      if (!string.IsNullOrWhiteSpace(paramString))
      {
         // Magic Regex: Split by comma, but IGNORE commas inside parentheses (e.g., decimal(18,2))
         var parameters = Regex.Split(paramString, @",(?![^\(\)]*\))");

         foreach (var p in parameters)
         {
            string cleanParam = p.Trim();
            if (string.IsNullOrWhiteSpace(cleanParam)) continue;

            // Remove OUTPUT and READONLY keywords because we don't need them in DECLARE
            cleanParam = Regex.Replace(cleanParam, @"(?i)\b(OUTPUT|OUT|READONLY)\b", "").Trim();

            // If the parameter already has a default value (e.g., @Active BIT = 1)
            if (cleanParam.Contains("="))
            {
               sb.AppendLine($"DECLARE {cleanParam};");
            }
            else
            {
               // If it doesn't, add = NULL so the script is executable
               sb.AppendLine($"DECLARE {cleanParam} = NULL;");
            }
         }
      }
      sb.AppendLine(PARAMS_END);
      sb.AppendLine();

      // 3. GENERATE BODY
      sb.AppendLine("-- =============== ORIGINAL PROCEDURE BODY =============== ");

      // Clean leading whitespaces from the body
      sb.Append(body.TrimStart());

      return sb.ToString();
   }

   /// <summary>
   /// Converts a testable Query from the Monaco editor back into a clean ALTER PROCEDURE script
   /// suitable for execution against the database.
   /// </summary>
   public string ConvertQueryToSp(string editorText)
   {
      // 1. Extract Schema and Name from comments
      var schemaMatch = Regex.Match(editorText, @"@Schema:\s*([^\r\n]+)");
      var procMatch = Regex.Match(editorText, @"@Procedure:\s*([^\r\n]+)");

      // If it's not our format (no header), return the text as is
      if (!schemaMatch.Success || !procMatch.Success)
         return editorText;

      string schema = schemaMatch.Groups[1].Value.Trim();
      string spName = procMatch.Groups[1].Value.Trim();

      var sb = new StringBuilder();
      sb.AppendLine($"ALTER PROCEDURE [{schema}].[{spName}]");

      // 2. Extract and convert parameters from the DECLARE block
      int startParamsIdx = editorText.IndexOf(PARAMS_START);
      int endParamsIdx = editorText.IndexOf(PARAMS_END);

      if (startParamsIdx >= 0 && endParamsIdx > startParamsIdx)
      {
         startParamsIdx += PARAMS_START.Length;
         string paramsBlock = editorText.Substring(startParamsIdx, endParamsIdx - startParamsIdx).Trim();

         if (!string.IsNullOrWhiteSpace(paramsBlock))
         {
            sb.AppendLine("(");
            var lines = paramsBlock.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var paramLines = new List<string>();

            foreach (var line in lines)
            {
               string p = line.Trim();
               if (p.StartsWith("DECLARE", StringComparison.OrdinalIgnoreCase))
               {
                  // Remove 'DECLARE ' and the trailing ';'
                  p = p.Substring(7).Trim().TrimEnd(';');

                  // Remove '= NULL' (artificially added) if the user left it, 
                  // but keep actual defaults (e.g., '= 1')
                  if (p.EndsWith("= NULL", StringComparison.OrdinalIgnoreCase))
                  {
                     p = p.Substring(0, p.Length - 6).Trim();
                  }

                  paramLines.Add($"    {p}");
               }
            }

            sb.AppendLine(string.Join(",\n", paramLines));
            sb.AppendLine(")");
         }
      }

      sb.AppendLine("AS");

      // 3. Extract the body (everything after the PARAMS_END marker)
      int bodyStartIdx = endParamsIdx + PARAMS_END.Length;
      string body = editorText.Substring(bodyStartIdx).Trim();

      // Remove our visual comment for the start of the body if it exists
      body = body.Replace("-- =============== ORIGINAL PROCEDURE BODY =============== ", "").TrimStart();

      sb.AppendLine(body);

      return sb.ToString();
   }


   // ==========================================
   // 3. LOGIC FOR VIEWS AND FUNCTIONS
   // ==========================================

   /// <summary>
   /// Quick check if the editor currently contains a Query that originated from a procedure, view, or function.
   /// </summary>
   public bool IsInEditMode(string editorText)
   {
      if (string.IsNullOrWhiteSpace(editorText))
         return false;

      return editorText.Contains("@DbManagerPro: SP_EDIT_MODE") ||
             editorText.Contains("@DbManagerPro: VIEW_EDIT_MODE") ||
             editorText.Contains("@DbManagerPro: FUNCTION_EDIT_MODE");
   }

   /// <summary>
   /// Prepares a View or Function for editing (Converts CREATE to ALTER and adds a Header block).
   /// </summary>
   public string PrepareAlterScriptForEditor(string schema, string objectName, string definition, string objectType)
   {
      // Replace the first occurrence of CREATE with ALTER (using Regex due to unknown number of spaces)
      string alterScript = Regex.Replace(definition, $@"(?si)^\s*CREATE\s+{objectType}", $"ALTER {objectType}");

      var sb = new StringBuilder();
      sb.AppendLine(HEADER_START);
      sb.AppendLine($"   @DbManagerPro: {objectType}_EDIT_MODE");
      sb.AppendLine($"   @Schema: {schema}");
      sb.AppendLine($"   @Name: {objectName}");
      sb.AppendLine("   =========================================================");
      sb.AppendLine($"   WARNING: This script will be saved as {objectType}.");
      sb.AppendLine(HEADER_END);
      sb.AppendLine();
      sb.AppendLine(alterScript);

      return sb.ToString();
   }

   /// <summary>
   /// Removes the control header block before sending an ALTER VIEW/FUNCTION script for execution.
   /// </summary>
   public string CleanEditorScriptForSave(string editorText)
   {
      int headerEndIdx = editorText.IndexOf(HEADER_END);
      if (headerEndIdx >= 0)
      {
         // Take everything located below the header
         return editorText.Substring(headerEndIdx + HEADER_END.Length).TrimStart();
      }

      return editorText;
   }
}