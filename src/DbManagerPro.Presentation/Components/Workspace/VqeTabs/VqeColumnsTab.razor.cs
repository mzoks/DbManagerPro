using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Components.Workspace.VqeTabs;

public partial class VqeColumnsTab : ComponentBase, IDisposable
{
   // ==========================================
   // 1. PARAMETERS & INJECTED SERVICES
   // ==========================================

   [Parameter] public QueryDefinition? Query { get; set; }
   [Parameter] public EventCallback<string> OnMainAliasChanged { get; set; }
   [Parameter] public EventCallback OnQueryChanged { get; set; }

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ISqlGeneratorService SqlGenerator { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ILogger<VqeColumnsTab> Logger { get; set; } = default!;

   // ==========================================
   // 2. COMPUTED STATE & LIFECYCLE
   // ==========================================

   private QueryDefinition ActiveQuery => Query ?? WorkspaceState.CurrentQueryDefinition ?? new QueryDefinition();

   protected override void OnInitialized()
   {
      WorkspaceState.OnStateChanged += HandleWorkspaceStateChanged;
   }

   public void Dispose()
   {
      WorkspaceState.OnStateChanged -= HandleWorkspaceStateChanged;
   }

   private async void HandleWorkspaceStateChanged()
   {
      try
      {
         await InvokeAsync(StateHasChanged);
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error refreshing VqeColumnsTab on state change.");
      }
   }

   // ==========================================
   // 3. MUTATION & SQL SYNC HELPERS
   // ==========================================

   private async Task UpdateMainAliasAsync(string newAlias)
   {
      ActiveQuery.MainAlias = newAlias;
      if (OnMainAliasChanged.HasDelegate)
      {
         await OnMainAliasChanged.InvokeAsync(newAlias);
      }
      await NotifyQueryChangedAsync();
   }

   private async Task NotifyQueryChangedAsync()
   {
      if (OnQueryChanged.HasDelegate)
      {
         await OnQueryChanged.InvokeAsync();
         return;
      }

      SyncAstToSql();
   }

   private void SyncAstToSql()
   {
      try
      {
         var query = ActiveQuery;
         if (string.IsNullOrWhiteSpace(query.MainTable))
            return;

         string generatedSql = SqlGenerator.GenerateSql(query);
         WorkspaceState.SetSqlQuery(generatedSql);
      }
      catch (Exception ex)
      {
         StatusMessages.AddMessage($"Greška pri generisanju SQL-a: {ex.Message}", StatusMessageType.Error);
      }
   }

   // ==========================================
   // 4. COLUMN ORDERING LOGIC
   // ==========================================

   private async Task MoveColumnUpAsync(ColumnNode col)
   {
      var index = ActiveQuery.SelectColumns.IndexOf(col);
      if (index > 0)
      {
         ActiveQuery.SelectColumns.RemoveAt(index);
         ActiveQuery.SelectColumns.Insert(index - 1, col);
         await NotifyQueryChangedAsync();
      }
   }

   private async Task MoveColumnDownAsync(ColumnNode col)
   {
      var index = ActiveQuery.SelectColumns.IndexOf(col);
      if (index >= 0 && index < ActiveQuery.SelectColumns.Count - 1)
      {
         ActiveQuery.SelectColumns.RemoveAt(index);
         ActiveQuery.SelectColumns.Insert(index + 1, col);
         await NotifyQueryChangedAsync();
      }
   }
}