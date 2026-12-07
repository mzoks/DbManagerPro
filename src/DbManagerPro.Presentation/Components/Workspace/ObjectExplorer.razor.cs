using DbManagerPro.Application.Constants;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class ObjectExplorer : ComponentBase, IDisposable
{
   // ==========================================
   // 1. INJECTED SERVICES
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ICommandService CommandService { get; set; } = default!;
   [Inject] public ISqlTemplateService SqlTemplates { get; set; } = default!;
   [Inject] public ILogger<ObjectExplorer> Logger { get; set; } = default!;

   // ==========================================
   // 2. PARAMETERS & EVENTS
   // ==========================================

   [Parameter] public DatabaseSchemaCache? Schema { get; set; }
   [Parameter] public bool? IsLoading { get; set; }

   [Parameter] public EventCallback<(TableInfo Table, string QueryType)> OnGenerateQuery { get; set; }
   [Parameter] public EventCallback<string> OnTableDragged { get; set; }
   [Parameter] public EventCallback OnNewTableRequested { get; set; }
   [Parameter] public EventCallback OnRefreshRequested { get; set; }
   [Parameter] public EventCallback<TableInfo> OnDesignTableRequested { get; set; }
   [Parameter] public EventCallback<RoutineInfo> OnEditRoutineRequested { get; set; }
   [Parameter] public EventCallback<ViewInfo> OnEditViewRequested { get; set; }
   [Parameter] public EventCallback<RoutineInfo> OnEditFunctionRequested { get; set; }
   [Parameter] public EventCallback<object> OnObjectSelected { get; set; }

   // ==========================================
   // 3. COMPUTED STATE & CONTEXT MENU FIELDS
   // ==========================================

   private DatabaseSchemaCache? EffectiveSchema => Schema ?? WorkspaceState.CurrentSchema;
   private bool EffectiveIsLoading => IsLoading ?? WorkspaceState.IsLoading;

   private string _searchText = string.Empty;
   private bool IsSearching => !string.IsNullOrWhiteSpace(_searchText);

   private double _menuX;
   private double _menuY;

   private bool _isMenuOpen;
   private TableInfo? _selectedTable;

   private bool _isRootMenuOpen;
   private double _rootMenuX;
   private double _rootMenuY;

   private bool _isRoutineMenuOpen;
   private RoutineInfo? _selectedRoutine;

   private bool _isViewMenuOpen;
   private ViewInfo? _selectedView;

   private bool _isFunctionMenuOpen;
   private RoutineInfo? _selectedFunction;

   // ==========================================
   // 4. LIFECYCLE
   // ==========================================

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
         Logger.LogError(ex, "Error refreshing ObjectExplorer on state change.");
      }
   }

   // ==========================================
   // 5. SEARCH FILTERING
   // ==========================================

   private bool MatchesFilter(string? objectFullName)
   {
      if (!IsSearching)
         return true;

      if (string.IsNullOrWhiteSpace(objectFullName))
         return false;

      string cleaned = CleanName(objectFullName);
      string term = _searchText.Trim();

      return cleaned.Contains(term, StringComparison.OrdinalIgnoreCase);
   }

   private void HandleSearchKeyDown(KeyboardEventArgs e)
   {
      if (e.Key == "Escape" && !string.IsNullOrEmpty(_searchText))
      {
         _searchText = string.Empty;
      }
   }

   // ==========================================
   // 6. CONTEXT MENU OPEN/CLOSE HANDLERS
   // ==========================================

   private void OpenTableMenu(MouseEventArgs e, TableInfo table)
   {
      _selectedTable = table;
      _menuX = e.ClientX;
      _menuY = e.ClientY;
      _isMenuOpen = true;
   }

   private void OnMenuOpenChanged(bool isOpen)
   {
      _isMenuOpen = isOpen;
      if (!isOpen) _selectedTable = null;
   }

   private void OpenRootTableMenu(MouseEventArgs e)
   {
      _rootMenuX = e.ClientX;
      _rootMenuY = e.ClientY;
      _isRootMenuOpen = true;
   }

   private void OnRootMenuOpenChanged(bool isOpen) => _isRootMenuOpen = isOpen;

   private void OpenRoutineMenu(MouseEventArgs e, RoutineInfo routine)
   {
      _selectedRoutine = routine;
      _menuX = e.ClientX;
      _menuY = e.ClientY;
      _isRoutineMenuOpen = true;
   }

   private void OnRoutineMenuOpenChanged(bool isOpen)
   {
      _isRoutineMenuOpen = isOpen;
      if (!isOpen) _selectedRoutine = null;
   }

   private void OpenViewMenu(MouseEventArgs e, ViewInfo view)
   {
      _selectedView = view;
      _menuX = e.ClientX;
      _menuY = e.ClientY;
      _isViewMenuOpen = true;
   }

   private void OnViewMenuOpenChanged(bool isOpen)
   {
      _isViewMenuOpen = isOpen;
      if (!isOpen) _selectedView = null;
   }

   private void OpenFunctionMenu(MouseEventArgs e, RoutineInfo func)
   {
      _selectedFunction = func;
      _menuX = e.ClientX;
      _menuY = e.ClientY;
      _isFunctionMenuOpen = true;
   }

   private void OnFunctionMenuOpenChanged(bool isOpen)
   {
      _isFunctionMenuOpen = isOpen;
      if (!isOpen) _selectedFunction = null;
   }

   // ==========================================
   // 7. ACTION HANDLERS
   // ==========================================

   private async Task SelectObjectAsync(object obj)
   {
      if (OnObjectSelected.HasDelegate)
      {
         await OnObjectSelected.InvokeAsync(obj);
      }
   }

   private async Task HandleGenerateQueryAsync(TableInfo? table, string queryType)
   {
      if (table == null) return;
      _isMenuOpen = false;

      if (OnGenerateQuery.HasDelegate)
      {
         await OnGenerateQuery.InvokeAsync((table, queryType));
         return;
      }

      string sql = SqlTemplates.GenerateCrudScript(table, queryType);
      WorkspaceState.SetSqlQuery(sql);
   }

   private async Task HandleDesignTableAsync(TableInfo? table)
   {
      if (table == null) return;
      _isMenuOpen = false;

      if (OnDesignTableRequested.HasDelegate)
      {
         await OnDesignTableRequested.InvokeAsync(table);
      }
   }

   private async Task HandleNewTableAsync()
   {
      _isRootMenuOpen = false;

      if (OnNewTableRequested.HasDelegate)
      {
         await OnNewTableRequested.InvokeAsync();
      }
      else
      {
         CommandService.RequestCommand(AppCommands.OpenTableDesigner);
      }
   }

   private async Task HandleRefreshAsync()
   {
      _isRootMenuOpen = false;

      if (OnRefreshRequested.HasDelegate)
      {
         await OnRefreshRequested.InvokeAsync();
      }
      else
      {
         CommandService.RequestCommand(AppCommands.RefreshExplorer);
      }
   }

   private async Task HandleEditRoutineAsync(RoutineInfo? routine)
   {
      if (routine == null) return;
      _isRoutineMenuOpen = false;

      if (OnEditRoutineRequested.HasDelegate)
      {
         await OnEditRoutineRequested.InvokeAsync(routine);
      }
   }

   private async Task HandleEditViewAsync(ViewInfo? view)
   {
      if (view == null) return;
      _isViewMenuOpen = false;

      if (OnEditViewRequested.HasDelegate)
      {
         await OnEditViewRequested.InvokeAsync(view);
      }
   }

   private async Task HandleEditFunctionAsync(RoutineInfo? func)
   {
      if (func == null) return;
      _isFunctionMenuOpen = false;

      if (OnEditFunctionRequested.HasDelegate)
      {
         await OnEditFunctionRequested.InvokeAsync(func);
      }
   }

   private async Task HandleDragStartAsync(string tableName)
   {
      if (OnTableDragged.HasDelegate)
      {
         await OnTableDragged.InvokeAsync(tableName);
      }
   }

   // ==========================================
   // 8. FORMATTING HELPERS
   // ==========================================

   private static string CleanName(string fullName)
   {
      if (string.IsNullOrWhiteSpace(fullName)) return string.Empty;
      return fullName.Replace("[", "").Replace("]", "");
   }

   private static string FormatColumnDetails(ColumnInfo col)
   {
      string dataType = col.DataType ?? "unknown";
      string details = dataType;

      if (dataType.Contains("char", StringComparison.OrdinalIgnoreCase) ||
          dataType.Contains("binary", StringComparison.OrdinalIgnoreCase))
      {
         details += col.MaxLength == -1 ? "(MAX)" : $"({col.MaxLength})";
      }
      else if (dataType.Equals("decimal", StringComparison.OrdinalIgnoreCase) ||
               dataType.Equals("numeric", StringComparison.OrdinalIgnoreCase))
      {
         details += $"({col.Precision},{col.Scale})";
      }

      details += col.IsNullable ? ", null" : ", not null";
      if (col.IsIdentity) details += ", identity";

      return details;
   }

   private string T(string key, string fallback)
   {
      var localized = Loc[key];
      return localized.ResourceNotFound ? fallback : localized.Value;
   }
}