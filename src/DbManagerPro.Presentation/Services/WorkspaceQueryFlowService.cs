using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Components.Dialogs;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// Coordinates AST synchronization, missing schema detection, saved queries management,
/// and object-to-SQL script workflows (Drag & Drop, CRUD templates, SP/View/Function editing).
/// </summary>
public sealed class WorkspaceQueryFlowService
{
   // ==========================================
   // 1. DEPENDENCIES
   // ==========================================

   private readonly WorkspaceStateService _workspaceState;
   private readonly IVisualQueryOrchestratorService _orchestrator;
   private readonly ISqlGeneratorService _sqlGenerator;
   private readonly ISqlParserService _sqlParser;
   private readonly ISqlTemplateService _sqlTemplates;
   private readonly ISpWorkflowService _spWorkflow;
   private readonly IDbExplorerService _dbExplorer;
   private readonly IUserPreferencesService _preferencesService;
   private readonly IDialogService _dialogService;
   private readonly IStatusMessageService _statusMessages;
   private readonly ILogger<WorkspaceQueryFlowService> _logger;

   // ==========================================
   // 2. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="WorkspaceQueryFlowService"/> class.
   /// </summary>
   public WorkspaceQueryFlowService(
      WorkspaceStateService workspaceState,
      IVisualQueryOrchestratorService orchestrator,
      ISqlGeneratorService sqlGenerator,
      ISqlParserService sqlParser,
      ISqlTemplateService sqlTemplates,
      ISpWorkflowService spWorkflow,
      IDbExplorerService dbExplorer,
      IUserPreferencesService preferencesService,
      IDialogService dialogService,
      IStatusMessageService statusMessages,
      ILogger<WorkspaceQueryFlowService> logger)
   {
      _workspaceState = workspaceState ?? throw new ArgumentNullException(nameof(workspaceState));
      _orchestrator = orchestrator ?? throw new ArgumentNullException(nameof(orchestrator));
      _sqlGenerator = sqlGenerator ?? throw new ArgumentNullException(nameof(sqlGenerator));
      _sqlParser = sqlParser ?? throw new ArgumentNullException(nameof(sqlParser));
      _sqlTemplates = sqlTemplates ?? throw new ArgumentNullException(nameof(sqlTemplates));
      _spWorkflow = spWorkflow ?? throw new ArgumentNullException(nameof(spWorkflow));
      _dbExplorer = dbExplorer ?? throw new ArgumentNullException(nameof(dbExplorer));
      _preferencesService = preferencesService ?? throw new ArgumentNullException(nameof(preferencesService));
      _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
      _statusMessages = statusMessages ?? throw new ArgumentNullException(nameof(statusMessages));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
   }

   // ==========================================
   // 3. PUBLIC PROPERTIES
   // ==========================================

   /// <summary>
   /// Gets the case-insensitive set of table names currently selected for automatic visual builder orchestration.
   /// </summary>
   public HashSet<string> SelectedTablesForBuilder { get; } = new(StringComparer.OrdinalIgnoreCase);

   // ==========================================
   // 4. AST & MISSING SCHEMA SYNCHRONIZATION
   // ==========================================

   /// <summary>
   /// Validates referenced schema objects, parses the active SQL editor text into an AST,
   /// and updates the visual query builder state when VQE mode is enabled.
   /// </summary>
   /// <returns><c>true</c> if parsing and synchronization succeeded or VQE is disabled; otherwise <c>false</c>.</returns>
   public async Task<bool> ParseSqlToAstAsync()
   {
      if (!_workspaceState.IsVqeEnabled)
         return true;

      string sqlText = _workspaceState.SqlQuery;

      bool isSchemaValid = await EnsureSchemaExistsAsync(sqlText);
      if (!isSchemaValid)
         return false;

      if (string.IsNullOrWhiteSpace(sqlText))
      {
         _workspaceState.CurrentQueryDefinition = new QueryDefinition();
         SelectedTablesForBuilder.Clear();
         _statusMessages.AddMessage("Editor je prazan.", StatusMessageType.Warning);
         return true;
      }

      try
      {
         var parsedAst = _sqlParser.ParseToAst(sqlText);
         _workspaceState.CurrentQueryDefinition = parsedAst;

         SelectedTablesForBuilder.Clear();
         if (!string.IsNullOrEmpty(parsedAst.MainTable))
            SelectedTablesForBuilder.Add(parsedAst.MainTable);

         if (parsedAst.Joins != null)
         {
            foreach (var join in parsedAst.Joins)
            {
               if (!string.IsNullOrEmpty(join.TargetTable))
                  SelectedTablesForBuilder.Add(join.TargetTable);
            }
         }

         _statusMessages.AddMessage("SQL uspješno sinhronizovan sa Visual Builderom!", StatusMessageType.Success);
         return true;
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "Error parsing SQL to AST.");
         _statusMessages.AddMessage($"Greška pri parsiranju: {ex.Message}", StatusMessageType.Error);
         return false;
      }
   }

   /// <summary>
   /// Inspects the SQL query for tables or foreign key relationships missing from the active database schema,
   /// prompting the user to execute an auto-generated DDL creation script if needed.
   /// </summary>
   /// <param name="sqlText">SQL query text to inspect against the current schema cache.</param>
   /// <returns><c>true</c> if all referenced objects exist or were successfully created; otherwise <c>false</c>.</returns>
   public async Task<bool> EnsureSchemaExistsAsync(string sqlText)
   {
      if (string.IsNullOrWhiteSpace(sqlText))
         return true;

      var existingTables = _workspaceState.CurrentSchema?.Tables?.ToList() ?? new List<TableInfo>();
      var missingSchema = _sqlParser.DetectMissingSchema(sqlText, existingTables);

      if (missingSchema == null)
         return true;

      var parameters = new DialogParameters<CreateTableConfirmationDialog>
      {
         { x => x.Proposal, missingSchema }
      };

      var options = new DialogOptions
      {
         CloseButton = true,
         MaxWidth = MaxWidth.Medium,
         FullWidth = true
      };

      var dialog = await _dialogService.ShowAsync<CreateTableConfirmationDialog>(
         "Automatsko proširenje šeme",
         parameters,
         options);

      var result = await dialog.Result;

      if (result is { Canceled: false })
      {
         try
         {
            if (_workspaceState.ActiveConnection == null)
            {
               _statusMessages.AddMessage("Nema aktivne konekcije sa bazom!", StatusMessageType.Warning);
               return false;
            }

            var execResult = await _dbExplorer.ExecuteUserQueryAsync(
               _workspaceState.ActiveConnection.ConnectionString,
               missingSchema.FullDdlScript);

            if (!string.IsNullOrEmpty(execResult.ErrorMessage))
            {
               _statusMessages.AddMessage($"SQL Greška pri kreiranju šeme: {execResult.ErrorMessage}", StatusMessageType.Error);
               return false;
            }

            await _workspaceState.SelectConnectionAsync(_workspaceState.ActiveConnection.Id);

            _statusMessages.AddMessage(
               $"Tabela {missingSchema.MissingTableName} i relacije su uspješno kreirane!",
               StatusMessageType.Success);

            return true;
         }
         catch (Exception ex)
         {
            _logger.LogError(ex, "Error executing missing schema DDL script.");
            _statusMessages.AddMessage($"Neočekivana greška pri izvršavanju DDL skripte: {ex.Message}", StatusMessageType.Error);
            return false;
         }
      }

      return false;
   }

   // ==========================================
   // 5. DRAG & DROP AND SCRIPT GENERATION
   // ==========================================

   /// <summary>
   /// Resolves a database object dropped from Object Explorer into the workspace.
   /// When VQE is enabled, tables rebuild the AST and update <see cref="WorkspaceStateService"/> directly;
   /// in Raw SQL mode or for views/routines, an executable SQL script string is returned.
   /// </summary>
   /// <param name="droppedObjectFullName">Schema-qualified object name (e.g., <c>dbo.Customers</c>).</param>
   /// <returns>A generated SQL script for Raw SQL mode, views, or routines; or <c>null</c> if handled directly on the VQE canvas.</returns>
   public async Task<string?> ResolveDroppedObjectScriptAsync(string droppedObjectFullName)
   {
      var schema = _workspaceState.CurrentSchema;
      if (schema == null || string.IsNullOrWhiteSpace(droppedObjectFullName))
         return null;

      try
      {
         // 1. TABLE -> Rebuild AST via Orchestrator when VQE is enabled, or return raw SELECT TOP 100
         var table = schema.Tables?.FirstOrDefault(t =>
            t.FullName.Equals(droppedObjectFullName, StringComparison.OrdinalIgnoreCase));

         if (table != null)
         {
            if (!_workspaceState.IsVqeEnabled)
            {
               string escapedSchema = EscapeIdentifier(table.Schema);
               string escapedTable = EscapeIdentifier(table.Name);
               return $"SELECT TOP 100 * FROM [{escapedSchema}].[{escapedTable}];";
            }

            SelectedTablesForBuilder.Add(table.Name);
            var rebuiltAst = _orchestrator.RebuildAstAutomatically(SelectedTablesForBuilder, schema);
            _workspaceState.CurrentQueryDefinition = rebuiltAst;

            string generatedSql = _sqlGenerator.GenerateSql(rebuiltAst);
            _workspaceState.SetSqlQuery(generatedSql);
            return null; // Already applied to WorkspaceState without switching tab
         }

         // 2. VIEW -> Generate SELECT TOP 100
         var view = schema.Views?.FirstOrDefault(v =>
            v.FullName.Equals(droppedObjectFullName, StringComparison.OrdinalIgnoreCase));

         if (view != null)
         {
            return $"SELECT TOP 100 * FROM {droppedObjectFullName};";
         }

         // 3. PROCEDURE or FUNCTION -> Build testable or ALTER script
         var routine = schema.Routines?.FirstOrDefault(r =>
            r.FullName.Equals(droppedObjectFullName, StringComparison.OrdinalIgnoreCase));

         if (routine != null)
         {
            return routine.RoutineType.Equals("PROCEDURE", StringComparison.OrdinalIgnoreCase)
               ? await BuildRoutineTestScriptAsync(routine)
               : await BuildProgrammabilityAlterScriptAsync(routine.FullName, routine.Name, "FUNCTION");
         }
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "Error dropping database object: {Object}", droppedObjectFullName);
         _statusMessages.AddMessage($"Greška pri obradi: {ex.Message}", StatusMessageType.Error);
      }

      return null;
   }

   /// <summary>
   /// Generates a CRUD SQL template (<c>SELECT</c>, <c>INSERT</c>, <c>UPDATE</c>, or <c>DELETE</c>) for the specified table.
   /// </summary>
   public string GenerateCrudScript(TableInfo table, string queryType)
   {
      ArgumentNullException.ThrowIfNull(table);

      _workspaceState.CurrentQueryDefinition = new QueryDefinition();

      string normalizedType = queryType?.Trim().ToUpperInvariant() ?? "SELECT";
      string sql = _sqlTemplates.GenerateCrudScript(table, normalizedType);
      if (!string.IsNullOrWhiteSpace(sql))
         return sql;

      string escapedSchema = EscapeIdentifier(table.Schema);
      string escapedTable = EscapeIdentifier(table.Name);

      return normalizedType switch
      {
         "SELECT" => $"SELECT TOP 100 * FROM [{escapedSchema}].[{escapedTable}];",
         "INSERT" => $"-- Generiši INSERT skriptu za [{escapedSchema}].[{escapedTable}]\n",
         "UPDATE" => $"-- Generiši UPDATE skriptu za [{escapedSchema}].[{escapedTable}]\n",
         "DELETE" => $"-- Generiši DELETE skriptu za [{escapedSchema}].[{escapedTable}]\n",
         _ => $"SELECT * FROM [{escapedSchema}].[{escapedTable}];"
      };
   }

   /// <summary>
   /// Fetches the definition of a stored procedure and converts it into an executable test script
   /// with parameter declarations.
   /// </summary>
   public async Task<string?> BuildRoutineTestScriptAsync(RoutineInfo routine)
   {
      ArgumentNullException.ThrowIfNull(routine);

      var (schema, spName) = ParseSchemaAndName(routine.FullName, routine.Name);
      string rawDefinition = await FetchObjectDefinitionAsync(schema, spName);
      if (string.IsNullOrEmpty(rawDefinition))
         return null;

      return _spWorkflow.ConvertSpToQuery(schema, spName, rawDefinition);
   }

   /// <summary>
   /// Fetches the definition of a programmability object (stored procedure, view, or function)
   /// and prepares an <c>ALTER</c> script wrapped with editor mode metadata markers.
   /// </summary>
   public async Task<string?> BuildProgrammabilityAlterScriptAsync(
      string? fullName,
      string fallbackName,
      string objectType)
   {
      var (schema, objectName) = ParseSchemaAndName(fullName, fallbackName);
      string rawDefinition = await FetchObjectDefinitionAsync(schema, objectName);
      if (string.IsNullOrEmpty(rawDefinition))
         return null;

      return _spWorkflow.PrepareAlterScriptForEditor(schema, objectName, rawDefinition, objectType);
   }

   // ==========================================
   // 6. SAVED QUERIES WORKFLOW
   // ==========================================

   /// <summary>
   /// Opens the save query dialog and persists the current SQL text, VQE mode, active connection ID,
   /// and matching VQE diagram layout snapshot into user preferences.
   /// </summary>
   public async Task SaveCurrentQueryAsync()
   {
      if (string.IsNullOrWhiteSpace(_workspaceState.SqlQuery))
      {
         _statusMessages.AddMessage("Nema SQL upita za snimanje!", StatusMessageType.Warning);
         return;
      }

      var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Small, FullWidth = true };
      var dialog = await _dialogService.ShowAsync<SaveQueryDialog>("Snimi upit", options);
      var result = await dialog.Result;

      if (result is not { Canceled: false, Data: (string Name, string Description) })
         return;

      try
      {
         var prefs = _preferencesService.Current;

         var newQuery = new SavedQueryConfig
         {
            Id = Guid.NewGuid(),
            Name = Name,
            Description = Description,
            SqlQuery = _workspaceState.SqlQuery,
            IsVqeEnabled = _workspaceState.IsVqeEnabled,
            ConnectionId = _workspaceState.ActiveConnection?.Id,
            CreatedAt = DateTime.Now,
            LastModified = DateTime.Now
         };

         if (_workspaceState.IsVqeEnabled &&
             _workspaceState.CurrentQueryDefinition != null &&
             !string.IsNullOrWhiteSpace(_workspaceState.CurrentQueryDefinition.MainTable))
         {
            string mainTableName = _workspaceState.CurrentQueryDefinition.MainTable;

            if (prefs.DiagramLayouts != null && prefs.DiagramLayouts.TryGetValue(mainTableName, out var exactLayout))
            {
               newQuery.MainTableName = mainTableName;
               newQuery.Layout = CloneDiagramState(exactLayout);
            }
         }

         prefs.SavedQueries ??= new();
         prefs.SavedQueries[newQuery.Id] = newQuery;

         await _preferencesService.SaveAsync();

         _statusMessages.AddMessage($"Upit '{Name}' je uspješno sačuvan!", StatusMessageType.Success);
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "Error saving query {QueryName}.", Name);
         _statusMessages.AddMessage($"Greška pri snimanju upita: {ex.Message}", StatusMessageType.Error);
      }
   }

   /// <summary>
   /// Opens the saved queries manager dialog and restores the selected query's SQL text,
   /// VQE mode, diagram layout snapshot, database connection, and AST state (when VQE is enabled) into the workspace.
   /// </summary>
   /// <returns><c>true</c> if a saved query was selected and loaded; otherwise <c>false</c>.</returns>
   public async Task<bool> ManageSavedQueriesAsync()
   {
      var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Medium, FullWidth = true };
      var dialog = await _dialogService.ShowAsync<ManageQueriesDialog>("Sačuvani upiti", options);
      var result = await dialog.Result;

      if (result is not { Canceled: false, Data: SavedQueryConfig selectedQuery })
         return false;

      var prefs = _preferencesService.Current;

      _workspaceState.IsVqeEnabled = selectedQuery.IsVqeEnabled;

      prefs.DiagramLayouts ??= new();
      prefs.DiagramLayouts.Clear();
      if (selectedQuery.IsVqeEnabled &&
          !string.IsNullOrEmpty(selectedQuery.MainTableName) &&
          selectedQuery.Layout != null)
      {
         prefs.DiagramLayouts[selectedQuery.MainTableName] = CloneDiagramState(selectedQuery.Layout);
      }

      if (!selectedQuery.IsVqeEnabled)
      {
         SelectedTablesForBuilder.Clear();
         _workspaceState.CurrentQueryDefinition = new QueryDefinition();
      }

      _workspaceState.SetSqlQuery(selectedQuery.SqlQuery);

      if (selectedQuery.ConnectionId.HasValue &&
          selectedQuery.ConnectionId.Value != Guid.Empty &&
          _workspaceState.Connections != null)
      {
         bool connectionExists = _workspaceState.Connections.Any(c => c.Id == selectedQuery.ConnectionId.Value);

         if (connectionExists)
         {
            await _workspaceState.SelectConnectionAsync(selectedQuery.ConnectionId.Value);
         }
         else
         {
            _statusMessages.AddMessage(
               "Originalna konekcija za ovaj upit više ne postoji. Zadržana je trenutna.",
               StatusMessageType.Warning);
         }
      }

      if (_workspaceState.IsVqeEnabled)
      {
         await ParseSqlToAstAsync();
      }

      _statusMessages.AddMessage($"Učitan upit: {selectedQuery.Name}", StatusMessageType.Success);
      return true;
   }

   // ==========================================
   // 7. PRIVATE HELPERS
   // ==========================================

   private static (string Schema, string Name) ParseSchemaAndName(string? fullName, string fallbackName)
   {
      if (string.IsNullOrWhiteSpace(fullName))
         return ("dbo", fallbackName);

      var parts = fullName.Replace("[", "").Replace("]", "").Split('.', 2);
      return parts.Length > 1
         ? (parts[0], parts[1])
         : ("dbo", parts[0]);
   }

   private async Task<string> FetchObjectDefinitionAsync(string schema, string objectName)
   {
      string? connectionString = _workspaceState.ActiveConnection?.ConnectionString;
      if (string.IsNullOrEmpty(connectionString))
         return string.Empty;

      const string query = "SELECT OBJECT_DEFINITION(OBJECT_ID(QUOTENAME(@Schema) + '.' + QUOTENAME(@ObjectName)))";

      try
      {
         using var connection = new SqlConnection(connectionString);
         return await connection.ExecuteScalarAsync<string>(query, new { Schema = schema, ObjectName = objectName })
                ?? string.Empty;
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "Error fetching object definition for {Schema}.{ObjectName}", schema, objectName);
         return string.Empty;
      }
   }

   private static DiagramState CloneDiagramState(DiagramState source) => new()
   {
      ZoomLevel = source.ZoomLevel,
      ViewMode = source.ViewMode,
      Tables = source.Tables?.ToDictionary(
         kvp => kvp.Key,
         kvp => new TableLayoutState
         {
            X = kvp.Value.X,
            Y = kvp.Value.Y,
            Width = kvp.Value.Width,
            Height = kvp.Value.Height
         }) ?? new Dictionary<string, TableLayoutState>()
   };

   private static string EscapeIdentifier(string identifier) => identifier.Replace("]", "]]");
}