using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Components.Workspace.VqeTabs;

public partial class VqeFiltersTab : ComponentBase, IDisposable
{
   // ==========================================
   // 1. PARAMETERS & INJECTED SERVICES
   // ==========================================

   [Parameter] public QueryDefinition? Query { get; set; }
   [Parameter] public IEnumerable<string>? AvailableTables { get; set; }
   [Parameter] public EventCallback OnAddCondition { get; set; }
   [Parameter] public EventCallback<WhereNode> OnRemoveCondition { get; set; }
   [Parameter] public EventCallback OnQueryChanged { get; set; }

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public IVisualQueryOrchestratorService Orchestrator { get; set; } = default!;
   [Inject] public ISqlGeneratorService SqlGenerator { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ILogger<VqeFiltersTab> Logger { get; set; } = default!;

   // ==========================================
   // 2. COMPUTED STATE & LIFECYCLE
   // ==========================================

   private QueryDefinition ActiveQuery => Query ?? WorkspaceState.CurrentQueryDefinition ?? new QueryDefinition();

   private IEnumerable<string> ActiveAvailableTables => AvailableTables ?? Orchestrator.GetAvailableTables(ActiveQuery);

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
         Logger.LogError(ex, "Error refreshing VqeFiltersTab on state change.");
      }
   }

   // ==========================================
   // 3. FILTER ACTIONS & SQL SYNC
   // ==========================================

   private async Task HandleAddConditionAsync()
   {
      if (OnAddCondition.HasDelegate)
      {
         await OnAddCondition.InvokeAsync();
      }
      else
      {
         Orchestrator.AddWhereCondition(ActiveQuery);
      }

      await NotifyQueryChangedAsync();
   }

   private async Task HandleRemoveConditionAsync(WhereNode node)
   {
      if (OnRemoveCondition.HasDelegate)
      {
         await OnRemoveCondition.InvokeAsync(node);
      }
      else
      {
         Orchestrator.RemoveWhereCondition(ActiveQuery, node);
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
}