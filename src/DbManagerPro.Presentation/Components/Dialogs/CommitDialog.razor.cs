using System.Text;
using Dapper;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class CommitDialog : ComponentBase
{
   // ==========================================
   // 1. INJECTED SERVICES & PARAMETERS
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public IDbExplorerService DbExplorer { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;

   [CascadingParameter]
   public IMudDialogInstance MudDialog { get; set; } = null!;

   [Parameter]
   public Dictionary<string, object?> EditedCells { get; set; } = new();

   [Parameter]
   public List<dynamic> QueryResults { get; set; } = new();

   [Parameter]
   public List<TableInfo> Tables { get; set; } = new();

   [Parameter]
   public string ConnectionString { get; set; } = string.Empty;

   // ==========================================
   // 2. COMPUTED EFFECTIVE SOURCES
   // ==========================================

   private List<TableInfo> EffectiveTables =>
       Tables is { Count: > 0 } ? Tables : (WorkspaceState.CurrentSchema?.Tables ?? new());

   private string EffectiveConnectionString =>
       !string.IsNullOrWhiteSpace(ConnectionString)
           ? ConnectionString
           : (WorkspaceState.ActiveConnection?.ConnectionString ?? string.Empty);

   private int TotalEditedCount =>
       EditedCells is { Count: > 0 } ? EditedCells.Count : WorkspaceState.PendingChanges.Count;

   // ==========================================
   // 3. PRIVATE STATE VARIABLES
   // ==========================================

   private string _selectedTable = string.Empty;
   private string _generatedSql = string.Empty;
   private string _warningMessage = string.Empty;

   private bool _isLoadingPreview;
   private bool _isCommitting;

   private DynamicParameters _dapperParams = new();

   // ==========================================
   // 4. LIFECYCLE & UI EVENT HANDLERS
   // ==========================================

   protected override void OnInitialized()
   {
      // Auto-select target table if all pending changes belong to a single known base table
      if (string.IsNullOrWhiteSpace(_selectedTable) && WorkspaceState.PendingChanges.Any())
      {
         var distinctTables = WorkspaceState.PendingChanges
             .Where(c => !string.IsNullOrWhiteSpace(c.BaseTableName))
             .Select(c => string.IsNullOrWhiteSpace(c.BaseSchemaName)
                 ? c.BaseTableName
                 : $"{c.BaseSchemaName}.{c.BaseTableName}")
             .Distinct(StringComparer.OrdinalIgnoreCase)
             .ToList();

         if (distinctTables.Count == 1)
         {
            var matched = EffectiveTables.FirstOrDefault(t =>
                t.FullName.Replace("[", "").Replace("]", "")
                 .Equals(distinctTables[0].Replace("[", "").Replace("]", ""), StringComparison.OrdinalIgnoreCase));

            if (matched != null)
            {
               _selectedTable = matched.FullName;
               GenerateUpdateScript();
            }
         }
      }
   }

   private void OnTableSelected(string tableFullName)
   {
      _selectedTable = tableFullName;

      if (string.IsNullOrWhiteSpace(_selectedTable))
      {
         _generatedSql = string.Empty;
         _warningMessage = string.Empty;
         return;
      }

      GenerateUpdateScript();
   }

   private void Cancel() => MudDialog.Cancel();

   private async Task CommitAsync()
   {
      if (string.IsNullOrWhiteSpace(_generatedSql))
         return;

      if (string.IsNullOrWhiteSpace(EffectiveConnectionString))
      {
         _warningMessage = "Nema aktivne konekcije sa bazom podataka.";
         return;
      }

      _isCommitting = true;

      try
      {
         int affectedRows = await DbExplorer.ExecuteNonQueryAsync(EffectiveConnectionString, _generatedSql, _dapperParams);

         if (EditedCells.Count == 0 && WorkspaceState.PendingChanges.Any())
         {
            WorkspaceState.ClearPendingChanges();
         }

         StatusMessages.AddMessage(Loc["RowsUpdatedSuccess", affectedRows].Value, StatusMessageType.Success);
         MudDialog.Close(DialogResult.Ok(true));
      }
      catch (Exception ex)
      {
         StatusMessages.AddMessage(Loc["DatabaseError", ex.Message].Value, StatusMessageType.Error);
      }
      finally
      {
         _isCommitting = false;
      }
   }

   // ==========================================
   // 5. CORE BUSINESS LOGIC
   // ==========================================

   private void GenerateUpdateScript()
   {
      _isLoadingPreview = true;
      _generatedSql = string.Empty;
      _warningMessage = string.Empty;
      _dapperParams = new DynamicParameters();

      try
      {
         var tableInfo = EffectiveTables.FirstOrDefault(t => t.FullName == _selectedTable);
         if (tableInfo == null)
            return;

         var pkColumns = (tableInfo.Columns ?? new List<ColumnInfo>())
             .Where(c => c.IsPrimaryKey)
             .ToList();

         if (!pkColumns.Any())
         {
            _warningMessage = Loc["NoPrimaryKeyWarning"].Value;
            return;
         }

         var normalizedEdits = GetNormalizedEdits();
         if (!normalizedEdits.Any())
            return;

         var editsByRow = normalizedEdits.GroupBy(x => x.RowId);
         var sb = new StringBuilder();
         int paramIndex = 0;

         foreach (var rowEdits in editsByRow)
         {
            int rowId = rowEdits.Key;
            var rowData = GetRowDictionary(rowId);
            if (rowData == null)
               continue;

            sb.AppendLine($"UPDATE [{tableInfo.Schema}].[{tableInfo.Name}] SET ");

            var editList = rowEdits.ToList();
            for (int i = 0; i < editList.Count; i++)
            {
               var edit = editList[i];
               var paramName = $"@p{paramIndex++}";

               _dapperParams.Add(paramName, edit.NewValue);

               sb.Append($"    [{edit.ColName}] = {paramName}");
               sb.AppendLine(i < editList.Count - 1 ? "," : "");
            }

            sb.Append("WHERE ");

            for (int i = 0; i < pkColumns.Count; i++)
            {
               var pk = pkColumns[i];

               if (!rowData.TryGetValue(pk.Name, out var pkValue))
               {
                  _warningMessage = Loc["MissingPkInSelectError", pk.Name].Value;
                  _generatedSql = string.Empty;
                  return;
               }

               var pkParamName = $"@p{paramIndex++}";
               _dapperParams.Add(pkParamName, pkValue);

               sb.Append($"[{pk.Name}] = {pkParamName}");
               if (i < pkColumns.Count - 1)
                  sb.Append(" AND ");
            }

            sb.AppendLine(";\n");
         }

         _generatedSql = sb.ToString();
      }
      catch (Exception ex)
      {
         _warningMessage = Loc["ScriptGenerationError", ex.Message].Value;
      }
      finally
      {
         _isLoadingPreview = false;
      }
   }

   private List<(int RowId, string ColName, object? NewValue)> GetNormalizedEdits()
   {
      if (EditedCells is { Count: > 0 })
      {
         var list = new List<(int RowId, string ColName, object? NewValue)>();
         foreach (var kvp in EditedCells)
         {
            var parts = kvp.Key.Split('_', 3);
            if (parts.Length == 3 && int.TryParse(parts[1], out int rowId))
            {
               list.Add((rowId, parts[2], kvp.Value));
            }
         }
         return list;
      }

      if (WorkspaceState.PendingChanges is { Count: > 0 })
      {
         return WorkspaceState.PendingChanges
             .Select(c => (c.RowIndex, c.ColumnName, c.NewValue))
             .ToList();
      }

      return new();
   }

   private IDictionary<string, object?>? GetRowDictionary(int rowId)
   {
      object? rowObj = null;

      if (QueryResults is { Count: > 0 } && rowId >= 0 && rowId < QueryResults.Count)
      {
         rowObj = QueryResults[rowId];
      }
      else if (WorkspaceState.CurrentQueryResult?.Rows is { Count: > 0 } rows && rowId >= 0 && rowId < rows.Count)
      {
         rowObj = rows[rowId];
      }

      if (rowObj is IDictionary<string, object?> nullableDict)
         return nullableDict;

      if (rowObj is IDictionary<string, object> nonNullableDict)
         return nonNullableDict.ToDictionary(k => k.Key, v => (object?)v.Value);

      return null;
   }
}