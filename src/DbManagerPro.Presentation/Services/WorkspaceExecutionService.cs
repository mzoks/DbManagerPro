using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// Handles SQL query execution, syntax validation, inline grid optimistic concurrency commits/discards,
/// and programmability object (stored procedure, view, function) ALTER script execution.
/// </summary>
public sealed class WorkspaceExecutionService
{
   // ==========================================
   // 1. DEPENDENCIES
   // ==========================================

   private readonly WorkspaceStateService _workspaceState;
   private readonly IDbExplorerService _dbExplorer;
   private readonly IDataGridService _gridService;
   private readonly ISpWorkflowService _spWorkflow;
   private readonly IStatusMessageService _statusMessages;
   private readonly ILogger<WorkspaceExecutionService> _logger;

   // ==========================================
   // 2. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="WorkspaceExecutionService"/> class.
   /// </summary>
   public WorkspaceExecutionService(
      WorkspaceStateService workspaceState,
      IDbExplorerService dbExplorer,
      IDataGridService gridService,
      ISpWorkflowService spWorkflow,
      IStatusMessageService statusMessages,
      ILogger<WorkspaceExecutionService> logger)
   {
      _workspaceState = workspaceState ?? throw new ArgumentNullException(nameof(workspaceState));
      _dbExplorer = dbExplorer ?? throw new ArgumentNullException(nameof(dbExplorer));
      _gridService = gridService ?? throw new ArgumentNullException(nameof(gridService));
      _spWorkflow = spWorkflow ?? throw new ArgumentNullException(nameof(spWorkflow));
      _statusMessages = statusMessages ?? throw new ArgumentNullException(nameof(statusMessages));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
   }

   // ==========================================
   // 3. QUERY EXECUTION & SYNTAX VALIDATION
   // ==========================================

   /// <summary>
   /// Executes the active SQL query against the current database connection, maps primary keys
   /// for inline editing, filters hidden designer columns, and persists the workspace state.
   /// </summary>
   /// <param name="beforeExecuteAsync">Optional asynchronous callback invoked prior to reading the SQL text (e.g., syncing VQE designer changes).</param>
   public async Task ExecuteQueryAsync(Func<Task>? beforeExecuteAsync = null)
   {
      if (beforeExecuteAsync != null)
      {
         await beforeExecuteAsync();
      }

      string queryToExecute = _workspaceState.SqlQuery;

      if (_workspaceState.ActiveConnection == null || string.IsNullOrWhiteSpace(queryToExecute))
         return;

      _workspaceState.SetExecutionStatus("Executing...");

      try
      {
         var execResult = await _dbExplorer.ExecuteUserQueryAsync(
            _workspaceState.ActiveConnection.ConnectionString,
            queryToExecute);

         long elapsedMs = (long)execResult.ExecutionTime.TotalMilliseconds;
         string status;

         if (!string.IsNullOrEmpty(execResult.ErrorMessage))
         {
            _statusMessages.AddMessage($"SQL Greška: {execResult.ErrorMessage}", StatusMessageType.Error);
            status = "Error during execution.";
         }
         else
         {
            if (_workspaceState.CurrentSchema != null)
            {
               _gridService.MapPrimaryKeysToResultColumns(execResult.Columns, _workspaceState.CurrentSchema);
            }

            FilterHiddenDesignerColumns(execResult);

            status = "Completed successfully.";
            _statusMessages.AddMessage($"Izvršeno. Redova: {execResult.Rows.Count}", StatusMessageType.Success);
         }

         _workspaceState.SetExecutionResult(execResult, status, elapsedMs);
         await _workspaceState.SaveWorkspaceAsync(true, "radni");
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "Unexpected error while executing SQL query.");
         _statusMessages.AddMessage($"Neočekivana greška: {ex.Message}", StatusMessageType.Error);

         _workspaceState.SetExecutionResult(
            new QueryExecutionResult { ErrorMessage = ex.Message },
            "Application Error.",
            0);
      }
   }

   /// <summary>
   /// Validates the syntax of the current SQL query without executing it against database data.
   /// </summary>
   public async Task CheckSyntaxAsync()
   {
      string queryToExecute = _workspaceState.SqlQuery;

      if (_workspaceState.ActiveConnection == null || string.IsNullOrWhiteSpace(queryToExecute))
         return;

      try
      {
         string errorMessage = await _dbExplorer.CheckQuerySyntaxAsync(
            _workspaceState.ActiveConnection.ConnectionString,
            queryToExecute);

         if (string.IsNullOrEmpty(errorMessage))
         {
            _statusMessages.AddMessage("Sintaksa je potpuno ispravna!", StatusMessageType.Success);
         }
         else
         {
            _statusMessages.AddMessage($"Sintaksna greška: {errorMessage}", StatusMessageType.Error);
         }
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "Unexpected error while checking SQL query syntax.");
         _statusMessages.AddMessage($"Neočekivana greška pri provjeri sintakse: {ex.Message}", StatusMessageType.Error);
      }
   }

   // ==========================================
   // 4. INLINE EDITING & OBJECT COMMITS
   // ==========================================

   /// <summary>
   /// Reverts all uncommitted inline edits in the results grid back to their original values.
   /// </summary>
   public void DiscardChanges()
   {
      if (_workspaceState.CurrentQueryResult == null || !_workspaceState.PendingChanges.Any())
         return;

      var rows = _workspaceState.CurrentQueryResult.Rows;

      for (int i = _workspaceState.PendingChanges.Count - 1; i >= 0; i--)
      {
         var change = _workspaceState.PendingChanges[i];
         if (change.RowIndex >= 0 &&
             change.RowIndex < rows.Count &&
             rows[change.RowIndex] is IDictionary<string, object?> rowData)
         {
            rowData[change.ColumnName] = change.OldValue;
         }
      }

      _workspaceState.ClearPendingChanges();
      _workspaceState.SetExecutionStatus("Sve nespašene izmjene su odbačene.");
      _statusMessages.AddMessage("Sve nespašene izmjene su odbačene.", StatusMessageType.Info);
   }

   /// <summary>
   /// Commits active changes either by executing an ALTER script for programmability objects
   /// (stored procedures, views, functions) or by persisting inline grid edits to the database.
   /// </summary>
   public async Task CommitChangesAsync()
   {
      string currentSql = _workspaceState.SqlQuery;

      if (currentSql.Contains("@DbManagerPro: SP_EDIT_MODE"))
      {
         await CommitProgrammabilityScriptAsync(
            () => _spWorkflow.ConvertQueryToSp(currentSql),
            "Procedura je uspješno izmijenjena i sačuvana u bazi!",
            "Greška pri snimanju procedure");
         return;
      }

      if (currentSql.Contains("@DbManagerPro: VIEW_EDIT_MODE") ||
          currentSql.Contains("@DbManagerPro: FUNCTION_EDIT_MODE"))
      {
         await CommitProgrammabilityScriptAsync(
            () => _spWorkflow.CleanEditorScriptForSave(currentSql),
            "Objekat je uspješno izmijenjen i sačuvan u bazi!",
            "Greška pri snimanju objekta");
         return;
      }

      await CommitInlineGridChangesAsync();
   }

   // ==========================================
   // 5. PRIVATE HELPERS
   // ==========================================

   /// <summary>
   /// Removes columns from the result set that were marked as hidden (<c>IsVisible == false</c>)
   /// in the visual query designer (e.g., primary keys fetched solely for inline updates).
   /// </summary>
   private void FilterHiddenDesignerColumns(QueryExecutionResult execResult)
   {
      var queryDef = _workspaceState.CurrentQueryDefinition;
      if (queryDef?.SelectColumns == null || !queryDef.SelectColumns.Any(c => !c.IsVisible))
         return;

      var visibleColumns = queryDef.SelectColumns
         .Where(c => c.IsVisible)
         .Select(c => !string.IsNullOrWhiteSpace(c.Alias) ? c.Alias : c.ColumnName)
         .ToList();

      var columnsToRemove = execResult.Columns
         .Where(c => !visibleColumns.Contains(c.ColumnName, StringComparer.OrdinalIgnoreCase))
         .ToList();

      // Guard: Never remove all columns from the result set
      if (columnsToRemove.Count < execResult.Columns.Count)
      {
         foreach (var col in columnsToRemove)
         {
            execResult.Columns.Remove(col);
         }
      }
   }

   /// <summary>
   /// Executes a generated DDL script to alter a stored procedure, view, or user-defined function.
   /// </summary>
   private async Task CommitProgrammabilityScriptAsync(
      Func<string> scriptFactory,
      string successMessage,
      string errorPrefix)
   {
      try
      {
         string alterScript = scriptFactory();
         string? connString = _workspaceState.ActiveConnection?.ConnectionString;

         if (!string.IsNullOrEmpty(connString))
         {
            using var conn = new SqlConnection(connString);
            await conn.ExecuteAsync(alterScript);
            _workspaceState.SetExecutionStatus(successMessage);
            _statusMessages.AddMessage(successMessage, StatusMessageType.Success);
         }
      }
      catch (Exception ex)
      {
         _logger.LogError(ex, "{ErrorPrefix}", errorPrefix);
         _workspaceState.SetExecutionStatus($"{errorPrefix}: {ex.Message}");
         _statusMessages.AddMessage($"{errorPrefix}: {ex.Message}", StatusMessageType.Error);
      }
   }

   /// <summary>
   /// Groups pending grid cell edits by row and target base table, then executes parameterized
   /// UPDATE statements with optimistic concurrency checks against original cell values.
   /// </summary>
   private async Task CommitInlineGridChangesAsync()
   {
      if (!_workspaceState.PendingChanges.Any())
         return;

      var connection = _workspaceState.ActiveConnection;
      var rows = _workspaceState.CurrentQueryResult?.Rows;
      if (connection == null || rows == null)
         return;

      int successCount = 0;
      int errorCount = 0;
      string? lastWarning = null;
      var committedRecords = new List<CellChangeRecord>();

      var groupedByRowAndTable = _workspaceState.PendingChanges
         .GroupBy(c => new
         {
            c.RowIndex,
            Schema = string.IsNullOrWhiteSpace(c.BaseSchemaName) ? "dbo" : c.BaseSchemaName,
            Table = c.BaseTableName ?? string.Empty
         });

      foreach (var group in groupedByRowAndTable)
      {
         var records = group.ToList();

         if (string.IsNullOrWhiteSpace(group.Key.Table) ||
             group.Key.RowIndex < 0 ||
             group.Key.RowIndex >= rows.Count)
         {
            errorCount += records.Count;
            continue;
         }

         var tableInfo = _workspaceState.CurrentSchema?.Tables?.FirstOrDefault(t =>
            t.Schema.Equals(group.Key.Schema, StringComparison.OrdinalIgnoreCase) &&
            t.Name.Equals(group.Key.Table, StringComparison.OrdinalIgnoreCase));

         var pkColumns = tableInfo?.Columns?.Where(c => c.IsPrimaryKey).ToList();
         if (pkColumns == null || pkColumns.Count == 0)
         {
            errorCount += records.Count;
            lastWarning = $"Tabela [{group.Key.Schema}].[{group.Key.Table}] nema primarni ključ — automatsko snimanje je preskočeno radi sigurnosti podataka.";
            continue;
         }

         if (rows[group.Key.RowIndex] is not IDictionary<string, object?> rowData)
         {
            errorCount += records.Count;
            continue;
         }

         var mergedEdits = records
            .GroupBy(r => r.BaseColumnName, StringComparer.OrdinalIgnoreCase)
            .Select(g => new
            {
               BaseColumnName = g.First().BaseColumnName,
               OldValue = g.First().OldValue,
               NewValue = g.Last().NewValue
            })
            .ToList();

         var parameters = new DynamicParameters();
         int paramIndex = 0;

         var setClauses = new List<string>();
         var concurrencyClauses = new List<string>();

         foreach (var edit in mergedEdits)
         {
            string newParam = $"@p{paramIndex++}";
            string oldParam = $"@p{paramIndex++}";
            string escapedCol = EscapeIdentifier(edit.BaseColumnName);

            parameters.Add(newParam, edit.NewValue);
            parameters.Add(oldParam, edit.OldValue);

            setClauses.Add($"[{escapedCol}] = {newParam}");
            concurrencyClauses.Add($"([{escapedCol}] = {oldParam} OR ([{escapedCol}] IS NULL AND {oldParam} IS NULL))");
         }

         var pkClauses = new List<string>();
         bool missingPkValue = false;

         foreach (var pk in pkColumns)
         {
            var editedPk = mergedEdits.FirstOrDefault(e =>
               e.BaseColumnName.Equals(pk.Name, StringComparison.OrdinalIgnoreCase));

            // Find the exact result column key (e.g., "Id_6" for joined tables with duplicate column names)
            var resultPkCol = _workspaceState.CurrentQueryResult?.Columns.FirstOrDefault(c =>
               (string.IsNullOrWhiteSpace(c.BaseSchemaName) || c.BaseSchemaName.Equals(group.Key.Schema, StringComparison.OrdinalIgnoreCase)) &&
               c.BaseTableName.Equals(group.Key.Table, StringComparison.OrdinalIgnoreCase) &&
               c.BaseColumnName.Equals(pk.Name, StringComparison.OrdinalIgnoreCase));

            string rowKey = resultPkCol?.ColumnName ?? pk.Name;

            object? pkValue;
            if (editedPk != null)
            {
               pkValue = editedPk.OldValue;
            }
            else if (!rowData.TryGetValue(rowKey, out pkValue))
            {
               missingPkValue = true;
               lastWarning = $"Primarni ključ [{pk.Name}] nije prisutan u rezultatu upita.";
               break;
            }

            string pkParam = $"@p{paramIndex++}";
            string escapedPk = EscapeIdentifier(pk.Name);

            parameters.Add(pkParam, pkValue);
            pkClauses.Add($"[{escapedPk}] = {pkParam}");
         }

         if (missingPkValue)
         {
            errorCount += records.Count;
            continue;
         }

         string escapedSchema = EscapeIdentifier(group.Key.Schema);
         string escapedTable = EscapeIdentifier(group.Key.Table);

         string updateSql = $@"
            UPDATE [{escapedSchema}].[{escapedTable}]
            SET {string.Join(", ", setClauses)}
            WHERE {string.Join(" AND ", pkClauses)}
              AND {string.Join(" AND ", concurrencyClauses)};";

         try
         {
            int rowsAffected = await _dbExplorer.ExecuteNonQueryAsync(
               connection.ConnectionString,
               updateSql,
               parameters);

            if (rowsAffected > 0)
            {
               successCount += records.Count;
               committedRecords.AddRange(records);
            }
            else
            {
               errorCount += records.Count;
            }
         }
         catch (Exception ex)
         {
            _logger.LogError(ex, "Error committing inline grid changes for {Schema}.{Table}.", group.Key.Schema, group.Key.Table);
            errorCount += records.Count;
         }
      }

      foreach (var committed in committedRecords)
      {
         _workspaceState.PendingChanges.Remove(committed);
      }

      if (errorCount == 0)
      {
         string msg = $"Uspješno sačuvano {successCount} izmjena u bazu!";
         _workspaceState.SetExecutionStatus(msg);
         _statusMessages.AddMessage(msg, StatusMessageType.Success);
      }
      else
      {
         string msg = lastWarning ??
            $"Sačuvano {successCount} izmjena. Nije uspjelo {errorCount} (moguće da su podaci u međuvremenu promijenjeni).";
         _workspaceState.SetExecutionStatus(msg);
         _statusMessages.AddMessage(msg, StatusMessageType.Warning);
      }

      if (successCount > 0)
      {
         await ExecuteQueryAsync();
      }
   }

   /// <summary>
   /// Escapes closing brackets inside SQL Server bracketed identifiers.
   /// </summary>
   private static string EscapeIdentifier(string identifier) => identifier.Replace("]", "]]");
}