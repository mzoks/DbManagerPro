using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Components.Workspace.VqeTabs;

public partial class VqeGroupingTab : ComponentBase, IDisposable
{
   // ==========================================
   // 1. PARAMETERS & INJECTED SERVICES
   // ==========================================

   [Parameter] public QueryDefinition? Query { get; set; }
   [Parameter] public EventCallback OnQueryChanged { get; set; }

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ISqlGeneratorService SqlGenerator { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ILogger<VqeGroupingTab> Logger { get; set; } = default!;

   // ==========================================
   // 2. COMPUTED STATE & LIFECYCLE
   // ==========================================

   private QueryDefinition ActiveQuery
   {
      get
      {
         var q = Query ?? WorkspaceState.CurrentQueryDefinition ?? new QueryDefinition();
         q.HavingConditions ??= new List<WhereNode>();
         return q;
      }
   }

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
         Logger.LogError(ex, "Error refreshing VqeGroupingTab on state change.");
      }
   }

   // ==========================================
   // 3. AGGREGATION & GROUP BY LOGIC
   // ==========================================

   private string GetHavingColumnDisplayValue(WhereNode condition)
   {
      var matchingCol = ActiveQuery.SelectColumns.FirstOrDefault(c => c.TableName == condition.TableName && c.ColumnName == condition.ColumnName);
      if (matchingCol != null && matchingCol.Aggregate != AggregateFunction.None)
      {
         return $"{condition.TableName}.{matchingCol.Aggregate}({condition.ColumnName})";
      }
      return $"{condition.TableName}.{condition.ColumnName}";
   }

   private async Task OnAggregateChangedAsync(ColumnNode col, AggregateFunction newValue)
   {
      col.Aggregate = newValue;
      col.IsExpression = false;
      col.CustomExpression = string.Empty;

      if (newValue != AggregateFunction.None)
      {
         col.IsGroupBy = false;
      }
      else
      {
         bool hasAnyAggregates = ActiveQuery.SelectColumns.Any(c => c.Aggregate != AggregateFunction.None);
         if (!hasAnyAggregates)
         {
            foreach (var c in ActiveQuery.SelectColumns)
            {
               c.IsGroupBy = false;
            }
         }
      }

      StateHasChanged();
      await NotifyChangeAsync();
   }

   private async Task OnGroupByChangedAsync(ColumnNode col, bool newValue)
   {
      col.IsGroupBy = newValue;
      StateHasChanged();
      await NotifyChangeAsync();
   }

   // ==========================================
   // 4. HAVING CONDITIONS LOGIC
   // ==========================================

   private async Task AddHavingConditionAsync()
   {
      var firstCol = ActiveQuery.SelectColumns.FirstOrDefault(c => c.IsVisible);
      if (firstCol == null) return;

      ActiveQuery.HavingConditions.Add(new WhereNode
      {
         LogicOperator = "AND",
         TableName = firstCol.TableName,
         ColumnName = firstCol.ColumnName,
         ConditionOperator = ">",
         Value = "0"
      });

      await NotifyChangeAsync();
   }

   private async Task RemoveHavingConditionAsync(WhereNode node)
   {
      ActiveQuery.HavingConditions.Remove(node);
      await NotifyChangeAsync();
   }

   private async Task UpdateHavingColumnAsync(WhereNode condition, string fullValue)
   {
      var parts = fullValue.Split('.', 2);
      if (parts.Length == 2)
      {
         condition.TableName = parts[0];

         string rawColName = parts[1];
         if (rawColName.Contains('(') && rawColName.Contains(')'))
         {
            int start = rawColName.IndexOf('(') + 1;
            int len = rawColName.IndexOf(')') - start;
            rawColName = rawColName.Substring(start, len);
         }
         condition.ColumnName = rawColName;

         await NotifyChangeAsync();
      }
   }

   // ==========================================
   // 5. SQL SYNC HELPER
   // ==========================================

   private async Task NotifyChangeAsync()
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