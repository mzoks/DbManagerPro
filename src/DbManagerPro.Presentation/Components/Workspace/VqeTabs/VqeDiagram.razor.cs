using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Helpers;
using DbManagerPro.Presentation.Models;
using DbManagerPro.Presentation.Models.Vqe;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MudBlazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace DbManagerPro.Presentation.Components.Workspace.VqeTabs;

/// <summary>
/// Visual Query Editor (VQE) diagram component.
/// Renders tables, SVG relationship lines, drag-and-drop operations, and synchronizes with the AST and SQL editor.
/// </summary>
public partial class VqeDiagram : ComponentBase, IDisposable
{
   // ==========================================
   // 1. PARAMETERS & INJECTED SERVICES
   // ==========================================

   [Parameter] public string? DraggedTableName { get; set; }
   [Parameter] public QueryDefinition? Query { get; set; }
   [Parameter] public bool IsRootDiagram { get; set; } = true;

   [Parameter] public Func<string, Task<List<(string Name, string DataType, bool IsPrimaryKey, bool IsForeignKey)>>>? FetchColumnsAsync { get; set; }

   [Parameter] public EventCallback<(string TableName, double X, double Y)> OnTableDroppedAt { get; set; }
   [Parameter] public EventCallback OnTableDropped { get; set; }
   [Parameter] public EventCallback OnDiagramChanged { get; set; }
   [Parameter] public EventCallback<object> OnObjectSelected { get; set; }
   [Parameter] public EventCallback<TableViewMode> OnViewModeLoaded { get; set; }

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ISqlGeneratorService SqlGenerator { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public IJSRuntime JS { get; set; } = default!;
   [Inject] public IUserPreferencesService PreferencesService { get; set; } = default!;
   [Inject] public ILogger<VqeDiagram> Logger { get; set; } = default!;
   [Inject] public IVisualQueryOrchestratorService Orchestrator { get; set; } = default!;

   // ==========================================
   // 2. LOCAL STATE & COMPUTED QUERY
   // ==========================================

   private QueryDefinition ActiveQuery => IsRootDiagram
       ? (Query ?? WorkspaceState.CurrentQueryDefinition ?? new QueryDefinition())
       : (Query ?? new QueryDefinition());

   private ElementReference canvasElement;
   private readonly VqeDragDropManager _dragManager = new();
   private readonly Dictionary<string, VisualContainerState> _containerStates = new();

   private readonly List<VisualTable> _visualTables = new();
   private readonly List<VisualRelationship> _visualRelationships = new();

   public List<VisualTable> VisualTables => _visualTables;
   public List<VisualRelationship> VisualRelationships => _visualRelationships;

   private string _lastLoadedMainTable = string.Empty;
   private bool _suppressRender = false;
   private QueryDefinition? _previousQuery;

   private double _zoomLevel = 1.0;
   public double CurrentZoomLevel => _zoomLevel;
   private bool _isFullscreen = false;

   // ==========================================
   // 3. LIFECYCLE
   // ==========================================

   protected override void OnInitialized()
   {
      if (IsRootDiagram)
      {
         WorkspaceState.OnStateChanged += HandleWorkspaceStateChanged;
      }
   }

   public void Dispose()
   {
      if (IsRootDiagram)
      {
         WorkspaceState.OnStateChanged -= HandleWorkspaceStateChanged;
      }
   }

   private async void HandleWorkspaceStateChanged()
   {
      try
      {
         await InvokeAsync(async () =>
         {
            await SyncFromActiveQueryAsync();
            StateHasChanged();
         });
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error updating VqeDiagram on WorkspaceState change.");
      }
   }

   protected override bool ShouldRender()
   {
      if (_suppressRender)
      {
         _suppressRender = false;
         return false;
      }
      return true;
   }

   protected override async Task OnParametersSetAsync()
   {
      await base.OnParametersSetAsync();
      await SyncFromActiveQueryAsync();
   }

   private async Task SyncFromActiveQueryAsync()
   {
      var currentQuery = ActiveQuery;
      string currentMainTable = currentQuery?.MainTable ?? string.Empty;

      if (string.IsNullOrEmpty(currentMainTable))
      {
         _lastLoadedMainTable = string.Empty;
         _previousQuery = currentQuery;
         _visualTables.Clear();
         _visualRelationships.Clear();
         return;
      }

      int expectedTableCount = 1 + (currentQuery?.Joins?.Count ?? 0);
      bool hasMissingColumns = WorkspaceState.CurrentSchema?.Tables?.Any() == true &&
                               _visualTables.Any(t => !t.IsSubquery && (t.Columns == null || t.Columns.Count == 0));

      // 1. Rebuild diagram when main table changes, table count differs, or schema columns arrived late
      if (_lastLoadedMainTable != currentMainTable || _visualTables.Count != expectedTableCount || hasMissingColumns)
      {
         _lastLoadedMainTable = currentMainTable;
         _previousQuery = currentQuery;
         await BuildVisualDiagramAsync();
      }
      // 2. Silent sync when the same query AST was updated (e.g., from SQL Editor)
      else if (currentQuery != null && currentQuery != _previousQuery)
      {
         _previousQuery = currentQuery;
         SyncVisualStateWithQuery();
      }
   }

   /// <summary>
   /// Forces a UI refresh of the diagram.
   /// </summary>
   public void Refresh()
   {
      StateHasChanged();
   }

   // ==========================================
   // 4. DIAGRAM BUILDING & SYNCHRONIZATION
   // ==========================================

   private void SyncVisualStateWithQuery()
   {
      VqeQueryManager.SyncVisualState(ActiveQuery, _visualTables);
   }

   private async Task BuildVisualDiagramAsync()
   {
      _visualTables.Clear();
      _visualRelationships.Clear();

      var query = ActiveQuery;
      if (query == null || string.IsNullOrWhiteSpace(query.MainTable))
         return;

      var prefs = PreferencesService.Current;
      var diagramKey = query.MainTable;

      prefs.DiagramLayouts ??= new();
      var diagramState = prefs.DiagramLayouts.ContainsKey(diagramKey) ? prefs.DiagramLayouts[diagramKey] : new DiagramState();
      var savedLayouts = diagramState.Tables;

      if (IsRootDiagram)
      {
         _zoomLevel = diagramState.ZoomLevel > 0 ? diagramState.ZoomLevel : 1.0;
         _currentViewMode = diagramState.ViewMode;

         if (OnViewModeLoaded.HasDelegate)
         {
            _ = OnViewModeLoaded.InvokeAsync(_currentViewMode);
         }
      }

      int currentX = 50;

      // 1. Add Main Table (which may also be a subquery)
      bool mainIsSubquery = !string.IsNullOrEmpty(query.MainAlias) && query.Subqueries != null && query.Subqueries.ContainsKey(query.MainAlias);
      var mainTableId = query.MainAlias ?? query.MainTable;

      double mX = currentX, mY = 100, mW = 250, mH = 250;
      if (savedLayouts.TryGetValue(mainTableId, out var savedMain))
      {
         mX = savedMain.X; mY = savedMain.Y; mW = savedMain.Width; mH = savedMain.Height;
      }

      var mainTable = new VisualTable
      {
         Id = mainTableId,
         Name = query.MainTable,
         Alias = query.MainAlias ?? "",
         IsSubquery = mainIsSubquery,
         Position = new VisualPoint { X = mX, Y = mY },
         Size = new VisualItemSize { Width = mW, Height = mH }
      };
      _visualTables.Add(mainTable);

      // 2. Parse JOIN tables and relationships
      if (query.Joins != null)
      {
         foreach (var join in query.Joins)
         {
            currentX += 350;
            string targetId = string.IsNullOrWhiteSpace(join.TargetAlias) ? join.TargetTable : join.TargetAlias;
            bool joinIsSubquery = join.IsSubquery && !string.IsNullOrEmpty(join.TargetAlias) && query.Subqueries != null && query.Subqueries.ContainsKey(join.TargetAlias);

            double jX = currentX, jY = 100, jW = 250, jH = 250;
            if (savedLayouts.TryGetValue(targetId, out var savedJoin))
            {
               jX = savedJoin.X; jY = savedJoin.Y; jW = savedJoin.Width; jH = savedJoin.Height;
            }

            _visualTables.Add(new VisualTable
            {
               Id = targetId,
               Name = joinIsSubquery ? "Subquery" : join.TargetTable,
               Alias = join.TargetAlias ?? "",
               IsSubquery = joinIsSubquery,
               Position = new VisualPoint { X = jX, Y = jY },
               Size = new VisualItemSize { Width = jW, Height = jH }
            });

            if (join.JoinType != JoinType.Cross && join.LeftColumn != null && join.RightColumn != null)
            {
               _visualRelationships.Add(new VisualRelationship
               {
                  SourceTableId = join.LeftColumn.TableName,
                  TargetTableId = targetId,
                  SourceColumnName = join.LeftColumn.ColumnName,
                  TargetColumnName = join.RightColumn.ColumnName,
                  JoinType = join.JoinType
               });
            }
         }
      }

      // 3. Initialize coordinates for subquery containers
      _containerStates.Clear();
      if (query.Subqueries != null)
      {
         int sqIndex = 0;
         foreach (var kvp in query.Subqueries)
         {
            if (savedLayouts.TryGetValue($"__CONTAINER__{kvp.Key}", out var savedCont))
            {
               _containerStates[kvp.Key] = new VisualContainerState
               {
                  X = savedCont.X,
                  Y = savedCont.Y,
                  Width = savedCont.Width > 0 ? savedCont.Width : 450,
                  Height = savedCont.Height > 0 ? savedCont.Height : 350
               };
            }
            else
            {
               _containerStates[kvp.Key] = new VisualContainerState { X = 100 + (sqIndex * 500), Y = 100, Width = 450, Height = 350 };
            }
            sqIndex++;
         }
      }

      // 4. Load columns (from DB schema cache or subquery definition)
      bool hasAnyAggregates = query.SelectColumns.Any(c => c.Aggregate != AggregateFunction.None);
      bool hasExplicitGrouping = query.SelectColumns.Any(c => c.IsGroupBy);

      foreach (var table in _visualTables)
      {
         table.HasGrouping = query.SelectColumns.Any(c => c.TableName == table.Id && (c.IsGroupBy || (!hasExplicitGrouping && hasAnyAggregates && c.Aggregate == AggregateFunction.None)));
         table.HasHaving = query.HavingConditions != null && query.HavingConditions.Any(h => h.TableName == table.Id);

         if (table.IsSubquery && query.Subqueries != null && query.Subqueries.TryGetValue(table.Id, out var subDef))
         {
            table.Columns = subDef.SelectColumns
                .Where(c => c.IsVisible)
                .Select(c => new VisualColumn
                {
                   Name = !string.IsNullOrEmpty(c.Alias) ? c.Alias : c.ColumnName,
                   DataType = "Subquery Export",
                   IsSelected = query.SelectColumns.Any(sc => sc.TableName == table.Id && sc.ColumnName == (!string.IsNullOrEmpty(c.Alias) ? c.Alias : c.ColumnName)),
                   IsAggregate = c.Aggregate != AggregateFunction.None,
                   IsGroupBy = c.IsGroupBy,
                   HasHaving = query.HavingConditions != null && query.HavingConditions.Any(h => h.TableName == table.Id && h.ColumnName.Contains((!string.IsNullOrEmpty(c.Alias) ? c.Alias : c.ColumnName)))
                }).ToList();
         }
         else
         {
            var columnsData = FetchColumnsAsync != null
                ? await FetchColumnsAsync(table.Name)
                : GetColumnsFromSchema(table.Name);

            table.Columns = columnsData.Select(colData =>
            {
               var selectNode = query.SelectColumns.FirstOrDefault(sc => sc.TableName == table.Id && sc.ColumnName == colData.Name);
               bool hasHaving = query.HavingConditions != null && query.HavingConditions.Any(h => h.TableName == table.Id && h.ColumnName.Contains(colData.Name));

               return new VisualColumn
               {
                  Name = colData.Name,
                  DataType = colData.DataType,
                  Alias = selectNode?.Alias ?? string.Empty,
                  IsSelected = selectNode != null && selectNode.IsVisible,
                  IsPrimaryKey = colData.IsPrimaryKey,
                  IsForeignKey = colData.IsForeignKey,
                  IsAggregate = selectNode != null && selectNode.Aggregate != AggregateFunction.None,
                  IsGroupBy = selectNode != null && selectNode.IsGroupBy,
                  HasHaving = hasHaving
               };
            }).ToList();
         }
      }
   }

   private List<(string Name, string DataType, bool IsPrimaryKey, bool IsForeignKey)> GetColumnsFromSchema(string tableName)
   {
      if (WorkspaceState.CurrentSchema?.Tables == null || string.IsNullOrWhiteSpace(tableName))
         return new();

      string cleanName = tableName.Replace("[", "").Replace("]", "").Trim();
      string shortName = cleanName.Contains('.') ? cleanName.Split('.').Last() : cleanName;

      var tableInfo = WorkspaceState.CurrentSchema.Tables.FirstOrDefault(t =>
          string.Equals(t.FullName, cleanName, StringComparison.OrdinalIgnoreCase) ||
          string.Equals(t.Name, cleanName, StringComparison.OrdinalIgnoreCase) ||
          string.Equals(t.Name, shortName, StringComparison.OrdinalIgnoreCase));

      if (tableInfo?.Columns == null)
         return new();

      return tableInfo.Columns.Select(c => (
          Name: c.Name,
          DataType: c.DataType ?? "unknown",
          IsPrimaryKey: c.IsPrimaryKey,
          IsForeignKey: c.IsForeignKey
      )).ToList();
   }

   // ==========================================
   // 5. DRAG & DROP & RESIZE LOGIC
   // ==========================================

   private class DropCoords { public double X { get; set; } public double Y { get; set; } }

   private async Task HandleExternalDrop(DragEventArgs e)
   {
      if (string.IsNullOrEmpty(DraggedTableName)) return;

      try
      {
         var coords = await JS.InvokeAsync<DropCoords>("vqeUtils.getDropCoordinates", canvasElement, e.ClientX, e.ClientY, 0, 0, _zoomLevel);

         if (OnTableDroppedAt.HasDelegate)
         {
            await OnTableDroppedAt.InvokeAsync((DraggedTableName, coords.X, coords.Y));
            return;
         }

         await HandleBuiltInDropAtAsync(DraggedTableName, coords.X, coords.Y);
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error handling table drop on VQE diagram.");
      }
   }

   private async Task HandleBuiltInDropAtAsync(string droppedTableFullName, double dropX, double dropY)
   {
      var schema = WorkspaceState.CurrentSchema;
      if (schema == null) return;

      var tblInfo = schema.Tables.FirstOrDefault(t => t.FullName == droppedTableFullName || t.Name == droppedTableFullName);
      if (tblInfo == null) return;

      var selectedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      if (!string.IsNullOrEmpty(ActiveQuery.MainTable))
         selectedTables.Add(ActiveQuery.MainTable);

      foreach (var join in ActiveQuery.Joins)
         selectedTables.Add(join.TargetTable);

      selectedTables.Add(tblInfo.Name);

      var updatedAst = Orchestrator.RebuildAstAutomatically(selectedTables, schema);
      WorkspaceState.CurrentQueryDefinition = updatedAst;

      // Persist drop coordinates
      var prefs = PreferencesService.Current;
      if (prefs != null && !string.IsNullOrEmpty(updatedAst.MainTable))
      {
         prefs.DiagramLayouts ??= new Dictionary<string, DiagramState>();
         var diagramKey = updatedAst.MainTable;

         if (!prefs.DiagramLayouts.ContainsKey(diagramKey))
            prefs.DiagramLayouts[diagramKey] = new DiagramState();

         string tableId = tblInfo.Name;
         var addedJoin = updatedAst.Joins.LastOrDefault(j => j.TargetTable == tblInfo.FullName || j.TargetTable == tblInfo.Name);

         if (addedJoin != null && !string.IsNullOrEmpty(addedJoin.TargetAlias))
            tableId = addedJoin.TargetAlias;
         else if ((updatedAst.MainTable == tblInfo.FullName || updatedAst.MainTable == tblInfo.Name) && !string.IsNullOrEmpty(updatedAst.MainAlias))
            tableId = updatedAst.MainAlias;

         prefs.DiagramLayouts[diagramKey].Tables[tableId] = new TableLayoutState
         {
            X = dropX,
            Y = dropY,
            Width = 250,
            Height = 250
         };

         await PreferencesService.SaveAsync();
      }

      if (OnTableDropped.HasDelegate)
         await OnTableDropped.InvokeAsync();

      await BuildVisualDiagramAsync();
      await NotifyDiagramChangedAsync();
   }

   private async Task HandlePointerDown(PointerEventArgs e, VisualTable table)
   {
      _dragManager.StartDragTable(e, table);
      StateHasChanged();
      await OnTableClicked(table);
   }

   private void HandleResizeStart(PointerEventArgs e, VisualTable table)
   {
      _dragManager.StartResizeTable(e, table);
      StateHasChanged();
   }

   private void HandleContainerDown(PointerEventArgs e, string key)
   {
      _dragManager.StartDragContainer(e, key, _containerStates[key]);
      StateHasChanged();
   }

   private void HandleContainerResizeStart(PointerEventArgs e, string key)
   {
      _dragManager.StartResizeContainer(e, key, _containerStates[key]);
      StateHasChanged();
   }

   private void HandlePointerMove(PointerEventArgs e)
   {
      if (!_dragManager.IsDraggingState)
      {
         _suppressRender = true;
         return;
      }
      _dragManager.HandlePointerMove(e, _zoomLevel, _containerStates);
      StateHasChanged();
   }

   private async Task HandlePointerUp(PointerEventArgs e)
   {
      if (_dragManager.IsDraggingState)
      {
         _dragManager.Reset();
         try
         {
            await SaveLayoutsAsync();
            await NotifyDiagramChangedAsync();
         }
         catch { }
      }
   }

   // ==========================================
   // 6. SELECTIONS & OBJECT INTERACTIONS
   // ==========================================

   private async Task SelectObjectAsync(object obj)
   {
      if (OnObjectSelected.HasDelegate)
      {
         await OnObjectSelected.InvokeAsync(obj);
      }
   }

   private async Task OnJoinClicked(VisualRelationship rel) => await SelectObjectAsync(rel);

   private async Task OnTableClicked(VisualTable table) => await SelectObjectAsync(table);

   private async Task OnColumnClicked(VisualTable table, VisualColumn column) => await SelectObjectAsync((table, column));

   private async Task ToggleColumnSelection(string tableName, VisualColumn column)
   {
      VqeQueryManager.ToggleColumnSelection(ActiveQuery, tableName, column);
      await NotifyDiagramChangedAsync();
   }

   // ==========================================
   // 7. CONTEXT MENUS
   // ==========================================

   private bool _showCustomMenu = false;
   private double _menuX = 0, _menuY = 0;
   private string _menuTableId = "", _menuColumnName = "";

   private void ShowContextMenu(MouseEventArgs e, string tableId, string columnName)
   {
      _menuTableId = tableId;
      _menuColumnName = columnName;
      _menuX = e.ClientX;
      _menuY = e.ClientY;
      _showCustomMenu = true;
   }

   private void HideContextMenu() => _showCustomMenu = false;

   private async Task ApplyAggregation(AggregateFunction agg)
   {
      _showCustomMenu = false;
      VqeQueryManager.SetColumnAggregation(ActiveQuery, _menuTableId, _menuColumnName, agg);
      SyncVisualStateWithQuery();

      await NotifyDiagramChangedAsync();
      StateHasChanged();
   }

   // --- TABLE CONTEXT MENU ---
   private bool _showTableContextMenu = false;
   private double _tableMenuX = 0, _tableMenuY = 0;
   private string _contextMenuTableId = "";

   private void ShowTableContextMenu(MouseEventArgs e, string tableId)
   {
      _contextMenuTableId = tableId;
      _tableMenuX = e.ClientX;
      _tableMenuY = e.ClientY;
      _showTableContextMenu = true;
   }

   private void HideTableContextMenu() => _showTableContextMenu = false;

   private async Task HandleSelectAllColumns()
   {
      HideTableContextMenu();
      var table = _visualTables.FirstOrDefault(t => t.Id == _contextMenuTableId);
      if (table != null)
      {
         VqeQueryManager.SetAllColumnsSelection(ActiveQuery, _contextMenuTableId, table.Columns, true);
         SyncVisualStateWithQuery();
         await NotifyDiagramChangedAsync();
      }
   }

   private async Task HandleDeselectAllColumns()
   {
      HideTableContextMenu();
      var table = _visualTables.FirstOrDefault(t => t.Id == _contextMenuTableId);
      if (table != null)
      {
         VqeQueryManager.SetAllColumnsSelection(ActiveQuery, _contextMenuTableId, table.Columns, false);
         SyncVisualStateWithQuery();
         await NotifyDiagramChangedAsync();
      }
   }

   private async Task HandleRemoveTable()
   {
      HideTableContextMenu();
      VqeQueryManager.RemoveTable(ActiveQuery, _contextMenuTableId, _visualTables, _visualRelationships);
      SyncVisualStateWithQuery();
      await NotifyDiagramChangedAsync();
   }

   // --- JOIN CONTEXT MENU ---
   private bool _showJoinContextMenu = false;
   private double _joinMenuX = 0, _joinMenuY = 0;
   private VisualRelationship? _contextMenuJoin;

   private void ShowJoinContextMenu(MouseEventArgs e, VisualRelationship rel)
   {
      _contextMenuJoin = rel;
      _joinMenuX = e.ClientX;
      _joinMenuY = e.ClientY;
      _showJoinContextMenu = true;
   }

   private void HideJoinContextMenu() => _showJoinContextMenu = false;

   private async Task HandleContextMenuUpdateJoin(JoinType newType)
   {
      HideJoinContextMenu();
      if (_contextMenuJoin != null && VqeQueryManager.UpdateJoinType(ActiveQuery, _contextMenuJoin, newType))
      {
         await NotifyDiagramChangedAsync();
      }
   }

   private async Task HandleContextMenuDeleteJoin()
   {
      HideJoinContextMenu();
      if (_contextMenuJoin != null && VqeQueryManager.DeleteJoin(ActiveQuery, _contextMenuJoin, _visualRelationships))
      {
         await NotifyDiagramChangedAsync();
      }
   }

   // ==========================================
   // 8. SET OPERATIONS (UNION) & SQL SYNC
   // ==========================================

   private async Task AddUnionAsync()
   {
      var query = ActiveQuery;
      if (query == null) return;

      query.SetOperations ??= new List<SetOperationNode>();
      query.SetOperations.Add(new SetOperationNode { OperationType = SetOperationType.UnionAll });
      await NotifyDiagramChangedAsync();
   }

   private async Task RemoveUnionAsync(SetOperationNode op)
   {
      if (ActiveQuery?.SetOperations != null)
      {
         ActiveQuery.SetOperations.Remove(op);
         await NotifyDiagramChangedAsync();
      }
   }

   private Task HandleChildDiagramChangedAsync() => NotifyDiagramChangedAsync();

   private async Task NotifyDiagramChangedAsync()
   {
      if (OnDiagramChanged.HasDelegate)
      {
         await OnDiagramChanged.InvokeAsync();
      }
      else if (IsRootDiagram)
      {
         SyncAstToSql();
      }

      StateHasChanged();
   }

   private void SyncAstToSql()
   {
      try
      {
         var query = ActiveQuery;
         if (query == null || string.IsNullOrWhiteSpace(query.MainTable))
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
   // 9. SVG ROUTING & RENDERING
   // ==========================================

   public string GetOrthogonalPath(VisualRelationship rel, int index)
   {
      return VqeSvgRouter.GetOrthogonalPath(rel, index, _visualTables);
   }

   public string GetMarkerForColumn(string tableId, string columnName)
   {
      var table = _visualTables.FirstOrDefault(t => t.Id == tableId);
      var col = table?.Columns.FirstOrDefault(c => c.Name == columnName);

      if (col == null) return "url(#default-marker)";
      if (col.IsPrimaryKey) return "url(#pk-marker)";
      if (col.IsForeignKey) return "url(#fk-marker)";

      return "url(#default-marker)";
   }

   private string GetJoinColor(JoinType type) => type switch { JoinType.Left => "blue", JoinType.Right => "purple", JoinType.Inner => "green", _ => "gray" };

   private string GetJoinDashArray(JoinType type) => type == JoinType.Left || type == JoinType.Right ? "5,5" : "none";

   // ==========================================
   // 10. ZOOM & LAYOUT UTILITIES
   // ==========================================

   public void ZoomIn() => _zoomLevel = Math.Min(2.0, _zoomLevel + 0.1);
   public void ZoomOut() => _zoomLevel = Math.Max(0.4, _zoomLevel - 0.1);
   public void ResetZoom() => _zoomLevel = 1.0;
   public void ToggleFullscreen() => _isFullscreen = !_isFullscreen;

   private TableViewMode _currentViewMode = TableViewMode.Full;
   private Variant GetViewModeVariant(TableViewMode mode) => _currentViewMode == mode ? Variant.Filled : Variant.Outlined;

   public async Task SetViewModeAsync(TableViewMode mode)
   {
      if (_currentViewMode == mode) return;

      _currentViewMode = mode;
      StateHasChanged();

      await Task.Delay(150);
      StateHasChanged();

      await SaveLayoutsAsync();
   }

   private IEnumerable<VisualColumn> GetVisibleColumns(VisualTable table)
   {
      if (_currentViewMode == TableViewMode.Full) return table.Columns;
      if (_currentViewMode == TableViewMode.KeysOnly) return table.Columns.Where(c => c.IsPrimaryKey || c.IsForeignKey || c.IsSelected);
      return Enumerable.Empty<VisualColumn>();
   }

   public async Task AutoArrangeDomainsAndTables()
   {
      try
      {
         var prefs = PreferencesService.Current;
         var query = ActiveQuery;
         if (query != null && !string.IsNullOrEmpty(query.MainTable) && prefs.DiagramLayouts.ContainsKey(query.MainTable))
         {
            prefs.DiagramLayouts.Remove(query.MainTable);
            await PreferencesService.SaveAsync();
         }
      }
      catch { }

      _visualTables.Clear();
      await BuildVisualDiagramAsync();
   }

   public async Task SaveLayoutsAsync()
   {
      var query = ActiveQuery;
      if (!IsRootDiagram || query == null || string.IsNullOrWhiteSpace(query.MainTable)) return;

      try
      {
         var prefs = PreferencesService.Current;
         var key = query.MainTable;

         prefs.DiagramLayouts ??= new();

         var keysToRemove = prefs.DiagramLayouts.Keys.Where(k => k != key).ToList();
         foreach (var k in keysToRemove)
         {
            prefs.DiagramLayouts.Remove(k);
         }

         if (!prefs.DiagramLayouts.ContainsKey(key))
            prefs.DiagramLayouts[key] = new DiagramState();

         var state = prefs.DiagramLayouts[key];
         state.ZoomLevel = _zoomLevel;
         state.ViewMode = _currentViewMode;

         foreach (var t in _visualTables)
         {
            state.Tables[t.Id] = new TableLayoutState { X = t.Position.X, Y = t.Position.Y, Width = t.Size.Width, Height = t.Size.Height };
         }

         if (_containerStates != null)
         {
            foreach (var kvp in _containerStates)
            {
               state.Tables[$"__CONTAINER__{kvp.Key}"] = new TableLayoutState { X = kvp.Value.X, Y = kvp.Value.Y, Width = kvp.Value.Width, Height = kvp.Value.Height };
            }
         }

         await PreferencesService.SaveAsync();
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Error saving diagram layout.");
      }
   }
}