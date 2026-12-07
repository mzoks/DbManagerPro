using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Contains all configuration options for the ScriptDom SQL generator based on SqlScriptGeneratorOptions.xml.
/// </summary>
public class ScriptDomSettings
{
   #region Custom

   /// <summary>Gets or sets whether the JOIN ON condition is broken onto a new line or kept on the same line.</summary>
   public bool BreakJoinOnClause { get; set; } = false;

   // Post-processing patches for "Block" formatting style

   /// <summary>Forces TOP and DISTINCT clauses onto the same line as the SELECT keyword.</summary>
   public bool PatchSelectTopInOneLine { get; set; } = true;

   /// <summary>Forces the primary table onto the same line as the FROM keyword.</summary>
   public bool PatchFromTableInOneLine { get; set; } = true;

   /// <summary>Forces manual indentation of JOIN clauses when Indented alignment is used.</summary>
   public bool PatchIndentJoinClauses { get; set; } = true;

   /// <summary>Forces CASE WHEN expressions to break across multiple lines.</summary>
   public bool PatchCaseStatementsInMultipleLines { get; set; } = true;

   #endregion

   #region Common

   /// <summary>Gets or sets the keyword casing option to use during script generation.</summary>
   public KeywordCasing KeywordCasing { get; set; } = KeywordCasing.Uppercase;

   /// <summary>Gets or sets the casing applied to object identifiers during script generation. This does not affect keywords, string literals, function names, or variables.</summary>
   public IdentifierCasing IdentifierCasing { get; set; } = IdentifierCasing.Preserve;

   /// <summary>Gets or sets how square brackets are applied to object identifiers during script generation.</summary>
   public IdentifierBracketing IdentifierBracketing { get; set; } = IdentifierBracketing.Preserve;

   /// <summary>Gets or sets the casing applied to built-in / system function names.</summary>
   public BuiltInFunctionCasing BuiltInFunctionCasing { get; set; } = BuiltInFunctionCasing.Preserve;

   /// <summary>Gets or sets the SQL Server version to generate script for.</summary>
   public SqlVersion SqlVersion { get; set; } = SqlVersion.Sql170;

   /// <summary>Gets or sets the SQL engine type (All | Engine | Azure) to generate script for.</summary>
   public SqlEngineType SqlEngineType { get; set; } = SqlEngineType.All;

   /// <summary>Gets or sets the number of spaces to use when indenting text.</summary>
   public int IndentationSize { get; set; } = 3;

   /// <summary>Gets or sets whether indentation is written using spaces or tab characters.</summary>
   public IndentationMode IndentationMode { get; set; } = IndentationMode.Spaces;

   /// <summary>Gets or sets a boolean indicating if a semicolon should be included after each statement.</summary>
   public bool IncludeSemicolons { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if a semicolon terminator is written after a BEGIN...END block.</summary>
   public bool TerminateBlockStatements { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if index definitions should have UNIQUE, INCLUDE, and WHERE on their own line.</summary>
   public bool NewLineFormattedIndexDefinition { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if check constraints should have the CHECK part on its own line.</summary>
   public bool NewlineFormattedCheckConstraint { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if a space should be included between the data type and the parameters in a data type definition.</summary>
   public bool SpaceBetweenDataTypeAndParameters { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if a space should be included between parameters in a data type.</summary>
   public bool SpaceBetweenParametersInDataType { get; set; } = true;

   /// <summary>Gets or sets the number of newlines to include after each statement of a nested statement list.</summary>
   public int NumNewlinesAfterStatement { get; set; } = 1;

   /// <summary>Gets or sets the number of newlines to include after each statement owned directly by a batch.</summary>
   public int NumNewlinesAfterBatchStatement { get; set; } = 2;

   /// <summary>Gets or sets the number of newlines to include after the GO separator that is written between two batches.</summary>
   public int NumNewlinesAfterBatches { get; set; } = 1;

   /// <summary>Gets or sets a boolean indicating whether trailing GO batch separators are generated when the parsed script ended with them.</summary>
   public bool PersistTrailingGo { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if comments from the original script should be preserved in the generated output.</summary>
   public bool PreserveComments { get; set; } = false;

   /// <summary>Gets or sets a value indicating whether commas in a multi-line comma-separated list are placed at the end of the line (trailing) or at the start of the next line (leading).</summary>
   public CommaPlacement CommaPlacement { get; set; } = CommaPlacement.Trailing;

   /// <summary>Gets or sets the number of spaces written after a leading comma when CommaPlacement is Leading. Valid values are 0 and 1. The default is 1.</summary>
   public int LeadingCommaSpaceCount { get; set; } = 1;

   #endregion

   #region CREATE TABLE

   /// <summary>Gets or sets a boolean indicating if column definition fields (column name, data type, constraints) should be aligned into alignment columns.</summary>
   public bool AlignColumnDefinitionFields { get; set; } = true;

   #endregion

   #region Clauses

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the FROM clause in a SELECT statement.</summary>
   public bool NewLineBeforeFromClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the WHERE clause in a SELECT statement.</summary>
   public bool NewLineBeforeWhereClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the GROUP BY clause in a SELECT statement.</summary>
   public bool NewLineBeforeGroupByClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the ORDER BY clause in a SELECT statement.</summary>
   public bool NewLineBeforeOrderByClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the HAVING clause in a SELECT statement.</summary>
   public bool NewLineBeforeHavingClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the WINDOW clause in a SELECT statement.</summary>
   public bool NewLineBeforeWindowClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the JOIN clause in a SELECT statement.</summary>
   public bool NewLineBeforeJoinClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline after the JOIN keyword (before the table source).</summary>
   public bool NewLineAfterJoinKeyword { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the ON keyword of a JOIN.</summary>
   public bool NewLineBeforeOnClause { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the OFFSET clause.</summary>
   public bool NewLineBeforeOffsetClause { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if there should be a newline before the OUTPUT clause.</summary>
   public bool NewLineBeforeOutputClause { get; set; } = true;

   #endregion

   #region Alignment

   /// <summary>Gets or sets how a clause body (the part after FROM, WHERE, GROUP BY, etc.) is laid out.</summary>
   public ClauseBodyAlignment ClauseBodyAlignment { get; set; } = ClauseBodyAlignment.Indented;

   /// <summary>Gets or sets whether clause bodies are padded to line up under a shared column.</summary>
   public bool AlignClauseBodies { get; set; } = false;

   #endregion

   #region SELECT

   /// <summary>Gets or sets a boolean indicating if select elements should be listed as a multi-line list.</summary>
   public bool MultilineSelectElementsList { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if WHERE predicates (expressions separated by AND and OR) should be written on multiple lines.</summary>
   public bool MultilineWherePredicatesList { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if GROUP BY elements should be listed as a multi-line list.</summary>
   public bool MultilineGroupByElementsList { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if HAVING predicates (expressions separated by AND or OR) should be written on multiple lines.</summary>
   public bool MultilineHavingPredicatesList { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if ORDER BY elements should be listed as a multi-line list.</summary>
   public bool MultilineOrderByElementsList { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if PARTITION BY elements in window specifications should be listed as a multi-line list.</summary>
   public bool MultilinePartitionByElementsList { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if the values in an IN (values) predicate should be listed as a multi-line list.</summary>
   public bool MultilineInValuesList { get; set; } = false;

   /// <summary>Gets or sets a value indicating how column aliases in SELECT projections are rendered.</summary>
   public ColumnAliasStyle ColumnAliasStyle { get; set; } = ColumnAliasStyle.AsKeyword;

   #endregion

   #region CREATE/ALTER VIEW

   /// <summary>Gets or sets a boolean indicating if the view statement body should be indented.</summary>
   public bool IndentViewBody { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if view statement columns should be listed as a multi-line list.</summary>
   public bool MultilineViewColumnsList { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if the AS keyword should be written on its own line.</summary>
   public bool AsKeywordOnOwnLine { get; set; } = true;

   #endregion

   #region UPDATE

   /// <summary>Gets or sets a boolean indicating if the SET clause for an UPDATE statement should be indented.</summary>
   public bool IndentSetClause { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if SET clause items in an UPDATE statement should be aligned.</summary>
   public bool AlignSetClauseItem { get; set; } = true;

   /// <summary>Gets or sets a boolean indicating if SET clause items should be listed on multiple lines.</summary>
   public bool MultilineSetClauseItems { get; set; } = true;

   #endregion

   #region INSERT

   /// <summary>Gets or sets a boolean indicating if the INSERT column targets list should be spread across multiple lines.</summary>
   public bool MultilineInsertTargetsList { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if the INSERT column sources list should be spread across multiple lines.</summary>
   public bool MultilineInsertSourcesList { get; set; } = true;

   #endregion

   #region CREATE/ALTER PROCEDURE, FUNCTION

   /// <summary>Gets or sets a boolean indicating if procedure and function parameters should be listed on separate lines.</summary>
   public bool MultilineProcedureParametersList { get; set; } = false;

   #endregion

   #region Parenthesis

   /// <summary>Gets or sets a boolean indicating if a newline should be placed before an open parenthesis when writing a multi-line list in parenthesis.</summary>
   public bool NewLineBeforeOpenParenthesisInMultilineList { get; set; } = false;

   /// <summary>Gets or sets a boolean indicating if a newline should be placed before a close parenthesis when writing a multi-line list in parenthesis.</summary>
   public bool NewLineBeforeCloseParenthesisInMultilineList { get; set; } = true;

   #endregion

   #region Function calls

   /// <summary>Gets or sets a boolean indicating if parameters in a nested function call tree should be written on separate lines and indented one level per call.</summary>
   public bool MultilineNestedFunctionCalls { get; set; } = false;

   #endregion

   #region External Libraries

   /// <summary>Gets or sets a boolean indicating if file paths can be used for external library content.</summary>
   public bool AllowExternalLibraryPaths { get; set; } = true;

   #endregion

   #region External Languages

   /// <summary>Gets or sets a boolean indicating if file paths can be used for external language content.</summary>
   public bool AllowExternalLanguagePaths { get; set; } = true;

   #endregion

   #region WITH clause options

   /// <summary>Gets or sets a boolean indicating if the options in a WITH (or OPTION) clause should be listed on separate lines.</summary>
   public bool MultilineWithOptionsList { get; set; } = false;

   #endregion
}