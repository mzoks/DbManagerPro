using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Helpers;
using DbManagerPro.Presentation.Models;
using DbManagerPro.Presentation.Models.Vqe;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class PropertiesPanel : ComponentBase
{
   // ==========================================
   // 1. PARAMETERS & INJECTED SERVICES
   // ==========================================

   [Parameter] public object? SelectedItem { get; set; }
   [Parameter] public EventCallback<object?> SelectedItemChanged { get; set; }
   [Parameter] public EventCallback OnClose { get; set; }
   [Parameter] public EventCallback OnDiagramChanged { get; set; }

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ISqlGeneratorService SqlGenerator { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;

   // ==========================================
   // 2. UI LOGIC
   // ==========================================

   private string GetPanelTitle()
   {
      if (SelectedItem is VisualTable) return Loc["TablePropertiesDesign"].Value;
      if (SelectedItem is ValueTuple<VisualTable, VisualColumn>) return Loc["ColumnPropertiesDesign"].Value;
      if (SelectedItem is VisualRelationship) return Loc["RelationshipPropertiesJoin"].Value;

      if (SelectedItem is TableInfo) return Loc["TableDetailsDatabase"].Value;
      if (SelectedItem is ViewInfo) return Loc["ViewDetailsDatabase"].Value;
      if (SelectedItem is RoutineInfo) return Loc["RoutineDetailsDatabase"].Value;

      if (SelectedItem is ValueTuple<TableInfo, ColumnInfo>) return Loc["ColumnDetailsDatabase"].Value;
      if (SelectedItem is ValueTuple<string, TableInfo, ForeignKeyInfo>) return Loc["ForeignKeyDetailsDatabase"].Value;
      if (SelectedItem is ValueTuple<string, TableInfo, IndexInfo>) return Loc["IndexDetailsDatabase"].Value;

      return Loc["ObjectProperties"].Value;
   }

   private async Task ClosePanelAsync()
   {
      if (OnClose.HasDelegate)
      {
         await OnClose.InvokeAsync();
      }
   }

   // ==========================================
   // 3. VQE AST MUTATIONS & SQL SYNC
   // ==========================================

   private async Task HandleTableAliasChangedAsync(VisualTable table, string newAlias)
   {
      var query = WorkspaceState.CurrentQueryDefinition;
      if (query == null) return;

      VqeQueryManager.UpdateTableAlias(
          query,
          table.Id,
          newAlias,
          new List<VisualTable> { table },
          new List<VisualRelationship>());

      await SyncAstAndNotifyAsync();
   }

   private async Task HandleRemoveTableAsync(VisualTable table)
   {
      var query = WorkspaceState.CurrentQueryDefinition;
      if (query == null) return;

      VqeQueryManager.RemoveTable(
          query,
          table.Id,
          new List<VisualTable> { table },
          new List<VisualRelationship>());

      await ClearSelectionAsync();
      await SyncAstAndNotifyAsync();
   }

   private async Task HandleColumnAliasChangedAsync(VisualTable table, VisualColumn column, string newAlias)
   {
      column.Alias = newAlias;

      var query = WorkspaceState.CurrentQueryDefinition;
      var astColumn = query?.SelectColumns?.FirstOrDefault(c =>
          (c.TableName == table.Id || c.TableName == table.Name || c.TableName == table.Alias) &&
          c.ColumnName == column.Name);

      if (astColumn != null)
      {
         astColumn.Alias = newAlias;
      }

      await SyncAstAndNotifyAsync();
   }

   private async Task HandleColumnSelectionToggledAsync(VisualTable table, VisualColumn column)
   {
      var query = WorkspaceState.CurrentQueryDefinition;
      if (query == null) return;

      VqeQueryManager.ToggleColumnSelection(query, table.Id, column);
      await SyncAstAndNotifyAsync();
   }

   private async Task HandleJoinTypeChangedAsync(VisualRelationship join, JoinType newType)
   {
      var query = WorkspaceState.CurrentQueryDefinition;
      if (query == null) return;

      if (VqeQueryManager.UpdateJoinType(query, join, newType))
      {
         await SyncAstAndNotifyAsync();
      }
   }

   private async Task HandleRemoveJoinAsync(VisualRelationship join)
   {
      var query = WorkspaceState.CurrentQueryDefinition;
      if (query == null) return;

      if (VqeQueryManager.DeleteJoin(query, join, new List<VisualRelationship> { join }))
      {
         await ClearSelectionAsync();
         await SyncAstAndNotifyAsync();
      }
   }

   private async Task ClearSelectionAsync()
   {
      SelectedItem = null;
      if (SelectedItemChanged.HasDelegate)
      {
         await SelectedItemChanged.InvokeAsync(null);
      }
   }

   private async Task SyncAstAndNotifyAsync()
   {
      try
      {
         var query = WorkspaceState.CurrentQueryDefinition;
         if (query != null && !string.IsNullOrWhiteSpace(query.MainTable))
         {
            string generatedSql = SqlGenerator.GenerateSql(query);
            WorkspaceState.SetSqlQuery(generatedSql);
         }
      }
      catch (Exception ex)
      {
         StatusMessages.AddMessage($"Greška pri generisanju SQL-a: {ex.Message}", StatusMessageType.Error);
      }

      if (OnDiagramChanged.HasDelegate)
      {
         await OnDiagramChanged.InvokeAsync();
      }
   }
}