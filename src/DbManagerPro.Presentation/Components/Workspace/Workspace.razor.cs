using System.Diagnostics;
using DbManagerPro.Application.Constants;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Domain.Exceptions;
using DbManagerPro.Presentation.Components.Dialogs;
using DbManagerPro.Presentation.Components.Workspace.VqeTabs;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class Workspace : ComponentBase, IAsyncDisposable
{
   private const string GitHubRepoUrl = "https://github.com/mzoks/DbManagerPro";

   // ==========================================
   // 1. DEPENDENCY INJECTION & CASCADING PARAMS
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public WorkspaceLayoutService LayoutService { get; set; } = default!;
   [Inject] public WorkspaceExecutionService ExecutionService { get; set; } = default!;
   [Inject] public WorkspaceQueryFlowService QueryFlowService { get; set; } = default!;

   [Inject] public IDialogService DialogService { get; set; } = default!;
   [Inject] public IFileDownloadService FileDownloader { get; set; } = default!;
   [Inject] public IJSRuntime JS { get; set; } = default!;
   [Inject] public IUserPreferencesService PreferencesService { get; set; } = default!;
   [Inject] public ICommandService CommandService { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ICommandConfigService CommandConfig { get; set; } = default!;
   [Inject] public ILogger<Workspace> Logger { get; set; } = default!;

   [CascadingParameter(Name = "GlobalDarkMode")]
   public bool GlobalDarkMode { get; set; }

   [CascadingParameter(Name = "ToggleTheme")]
   protected Func<Task>? ToggleTheme { get; set; }

   // ==========================================
   // 2. COMPONENT UI STATE
   // ==========================================

   private DotNetObjectReference<Workspace>? _objRef;
   private VqeDiagram? _vqeDiagram;

   private int _activeTabIndex;
   private int _previousTabIndex;
   private string? _draggedTableName;

   private bool _showTableDesigner;
   private TableInfo? _tableToEdit;

   private bool HasUnsavedChanges => WorkspaceState.PendingChanges.Any();
   private double CurrentZoomLevel => 1.0;
   private int TableDesignerTabIndex => WorkspaceState.IsVqeEnabled ? 5 : 1;

   // ==========================================
   // 3. LIFECYCLE
   // ==========================================

   protected override async Task OnInitializedAsync()
   {
      CommandService.OnCommandRequested += HandleCommandRequested;

      await CommandConfig.LoadCommandsAsync();
      await WorkspaceState.InitializeAsync();

      if (WorkspaceState.IsVqeEnabled && !string.IsNullOrWhiteSpace(WorkspaceState.SqlQuery))
      {
         await QueryFlowService.ParseSqlToAstAsync();
      }
   }

   protected override async Task OnAfterRenderAsync(bool firstRender)
   {
      if (firstRender)
      {
         _objRef = DotNetObjectReference.Create(this);
         await RegisterShortcutsInJsAsync();
         await LayoutService.InitializeAsync();
         StateHasChanged();
      }
   }

   private async Task RegisterShortcutsInJsAsync()
   {
      if (_objRef == null)
         return;

      var activeShortcuts = CommandConfig.Commands
          .Select(c => c.ActiveShortcut)
          .Where(s => !string.IsNullOrEmpty(s))
          .ToArray();

      await JS.InvokeVoidAsync("appShortcuts.init", _objRef, activeShortcuts);
   }

   // ==========================================
   // 4. COMMAND ROUTING
   // ==========================================

   private async void HandleCommandRequested(string commandName)
   {
      try
      {
         switch (commandName)
         {
            // Execution & Grid Commits
            case AppCommands.ExecuteQuery:
               await ExecutionService.ExecuteQueryAsync(
                  WorkspaceState.IsVqeEnabled
                     ? () => QueryFlowService.ParseSqlToAstAsync()
                     : () => Task.CompletedTask);
               break;
            case AppCommands.ApplyChanges:
               await ExecutionService.CommitChangesAsync();
               break;
            case AppCommands.DiscardChanges:
               ExecutionService.DiscardChanges();
               break;
            case AppCommands.CheckSyntax:
               await ExecutionService.CheckSyntaxAsync();
               break;

            // Workspace & Files
            case AppCommands.NewQuery:
            case AppCommands.ClearWorkspace:
               ClearWorkspace();
               break;
            case AppCommands.SaveScript:
               await SaveScriptAsync();
               break;
            case AppCommands.ParseAst:
               if (WorkspaceState.IsVqeEnabled)
               {
                  await QueryFlowService.ParseSqlToAstAsync();
               }
               break;
            case AppCommands.RefreshWorkspace:
               await HandleRefreshWorkspaceAsync();
               break;
            case AppCommands.ToggleVqe:
               await HandleVqeToggledAsync(!WorkspaceState.IsVqeEnabled);
               break;

            // Export
            case AppCommands.ExportExcel:
               StatusMessages.AddMessage(Loc["ExcelExportInDevelopment"].Value, StatusMessageType.Info);
               break;

            // Dialogs
            case AppCommands.OpenConnectionsDialog:
               await OpenConnectionsDialogAsync();
               break;
            case AppCommands.OpenSettings:
               await OpenSettingsAsync();
               break;

            // Help & About
            case AppCommands.OpenUserManual:
               OpenExternalUrl($"{GitHubRepoUrl}/blob/main/USER_MANUAL.md");
               break;
            case AppCommands.ReportIssue:
               OpenExternalUrl($"{GitHubRepoUrl}/issues");
               break;
            case AppCommands.OpenAboutDialog:
               await OpenAboutDialogAsync();
               break;

            // DDL & Object Designers
            case AppCommands.OpenTableDesigner:
               OpenTableDesigner();
               break;
            case AppCommands.OpenViewDesigner:
               StatusMessages.AddMessage(Loc["ViewDesignerInDevelopment"].Value, StatusMessageType.Info);
               break;
            case AppCommands.OpenProcedureDesigner:
               StatusMessages.AddMessage(Loc["ProcedureDesignerInDevelopment"].Value, StatusMessageType.Info);
               break;
         }
      }
      catch (AppException ex)
      {
         Logger.LogWarning(ex, "App warning during command {Command}: {Code}", commandName, ex.Code);
         StatusMessages.AddMessage(Loc[ex.Code.ToString(), ex.Parameters].Value, StatusMessageType.Warning);
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Critical error executing command {Command}", commandName);
         StatusMessages.AddMessage($"{Loc[ErrorCode.UnknownError.ToString()].Value}: {ex.Message}", StatusMessageType.Error);
      }

      await InvokeAsync(StateHasChanged);
   }

   [JSInvokable]
   public void ExecuteShortcut(string shortcut)
   {
      var cmd = CommandConfig.Commands.FirstOrDefault(c => c.ActiveShortcut == shortcut);
      if (cmd != null)
      {
         CommandService.RequestCommand(cmd.Id);
      }
   }

   // ==========================================
   // 5. DIALOGS & SAVED QUERIES
   // ==========================================

   private async Task OpenConnectionsDialogAsync()
   {
      var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Medium, FullWidth = true };
      var dialog = await DialogService.ShowAsync<ConnectionManagerDialog>("", options);
      await dialog.Result;

      await WorkspaceState.InitializeAsync();
   }

   private async Task OpenSettingsAsync()
   {
      var options = new DialogOptions
      {
         CloseOnEscapeKey = true,
         CloseButton = false,
         MaxWidth = MaxWidth.Medium,
         FullWidth = true,
         NoHeader = true
      };

      var dialog = await DialogService.ShowAsync<SettingsDialog>("", options);
      var result = await dialog.Result;

      if (result is { Canceled: false })
      {
         await RegisterShortcutsInJsAsync();

         if (PreferencesService.Current.IsDarkMode != GlobalDarkMode && ToggleTheme != null)
         {
            await ToggleTheme.Invoke();
         }

         StateHasChanged();
      }
   }

   private async Task OpenAboutDialogAsync()
   {
      var options = new DialogOptions
      {
         CloseOnEscapeKey = true,
         CloseButton = true,
         MaxWidth = MaxWidth.Small,
         FullWidth = true
      };

      var dialog = await DialogService.ShowAsync<AboutDialog>("", options);
      await dialog.Result;
   }

   private void OpenExternalUrl(string url)
   {
      try
      {
         Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Could not open external URL: {Url}", url);
         StatusMessages.AddMessage($"Could not open link: {url}", StatusMessageType.Warning);
      }
   }

   private Task HandleSaveQueryAsync() => QueryFlowService.SaveCurrentQueryAsync();

   private async Task HandleManageQueriesAsync()
   {
      if (await QueryFlowService.ManageSavedQueriesAsync())
      {
         _activeTabIndex = 0;
         _previousTabIndex = 0;
         StateHasChanged();
      }
   }

   // ==========================================
   // 6. VQE MODE, TABS, LAYOUT & DIAGRAM CONTROLS
   // ==========================================

   private async Task HandleVqeToggledAsync(bool enabled)
   {
      if (WorkspaceState.IsVqeEnabled == enabled)
         return;

      if (!enabled)
      {
         WorkspaceState.IsVqeEnabled = false;

         if (_showTableDesigner && _activeTabIndex == 5)
         {
            _activeTabIndex = 1;
            _previousTabIndex = 1;
         }
         else if (_activeTabIndex > 0)
         {
            _activeTabIndex = 0;
            _previousTabIndex = 0;
         }

         StatusMessages.AddMessage(
            T("VqeDisabledStatus", "Visual Query Editor disabled (Raw SQL mode)."),
            StatusMessageType.Info);
         StateHasChanged();
         return;
      }

      WorkspaceState.IsVqeEnabled = true;

      if (_showTableDesigner && _activeTabIndex == 1)
      {
         _activeTabIndex = 5;
         _previousTabIndex = 5;
      }

      if (!string.IsNullOrWhiteSpace(WorkspaceState.SqlQuery))
      {
         bool parsed = await QueryFlowService.ParseSqlToAstAsync();
         if (!parsed)
         {
            WorkspaceState.IsVqeEnabled = false;

            int fallbackTab = _showTableDesigner && _activeTabIndex == 5 ? 1 : 0;
            _activeTabIndex = fallbackTab;
            _previousTabIndex = fallbackTab;

            StatusMessages.AddMessage(
               T("VqeParseFailedReverted", "Current SQL cannot be represented visually. Staying in Raw SQL mode."),
               StatusMessageType.Warning);
            StateHasChanged();
            return;
         }
      }

      StatusMessages.AddMessage(
         T("VqeEnabledStatus", "Visual Query Editor enabled."),
         StatusMessageType.Info);
      StateHasChanged();
   }

   private async Task OnTabChanged(int newIndex)
   {
      if (_activeTabIndex == newIndex)
         return;

      try
      {
         if (_previousTabIndex == 0 && newIndex > 0 && newIndex <= 4 && WorkspaceState.IsVqeEnabled && !string.IsNullOrWhiteSpace(WorkspaceState.SqlQuery))
         {
            await QueryFlowService.ParseSqlToAstAsync();
         }

         _previousTabIndex = newIndex;
         _activeTabIndex = newIndex;
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error while syncing editor and visual designer tabs.");
      }
   }

   private async Task HandlePointerUp(PointerEventArgs e)
   {
      await LayoutService.EndResizeAsync();

      if (!string.IsNullOrEmpty(_draggedTableName))
      {
         _draggedTableName = null;
      }
   }

   private Task HandleViewModeChanged(TableViewMode newMode)
   {
      LayoutService.CurrentViewMode = newMode;
      return Task.CompletedTask;
   }

   private void HandleViewModeLoaded(TableViewMode loadedMode)
   {
      LayoutService.CurrentViewMode = loadedMode;
      StateHasChanged();
   }

   private async Task HandleObjectSelectedAsync(object? obj)
   {
      await LayoutService.SelectPropertiesObjectAsync(obj);
      StateHasChanged();
   }

   private async Task ClosePropertiesPanelAsync()
   {
      await LayoutService.ClosePropertiesPanelAsync();
      StateHasChanged();
   }

   private Task HandleConnectionChange(Guid connectionId) =>
       WorkspaceState.SelectConnectionAsync(connectionId);

   private void ClearWorkspace()
   {
      QueryFlowService.SelectedTablesForBuilder.Clear();
      WorkspaceState.CurrentQueryDefinition = new QueryDefinition();
      WorkspaceState.SetSqlQuery(string.Empty);

      LayoutService.Reset();
      _activeTabIndex = 0;
      _previousTabIndex = 0;
      StateHasChanged();
   }

   private async Task HandleRefreshWorkspaceAsync()
   {
      if (WorkspaceState.ActiveConnection == null)
      {
         StatusMessages.AddMessage("Nema aktivne konekcije za osvježavanje.", StatusMessageType.Warning);
         return;
      }

      if (HasUnsavedChanges)
      {
         bool confirmed = await DialogService.ShowMessageBoxAsync(
             "Nespašene izmjene",
             "Imate nespašene izmjene u tabeli. Osvježavanjem ćete ih izgubiti. Da li želite da nastavite?",
             yesText: "Da, osvježi",
             cancelText: "Odustani") ?? false;

         if (!confirmed)
            return;
      }

      if (!string.IsNullOrWhiteSpace(WorkspaceState.SqlQuery))
      {
         await ExecutionService.ExecuteQueryAsync(
            WorkspaceState.IsVqeEnabled
               ? () => QueryFlowService.ParseSqlToAstAsync()
               : () => Task.CompletedTask);
      }
      else if (WorkspaceState.IsVqeEnabled)
      {
         await QueryFlowService.ParseSqlToAstAsync();
      }

      StatusMessages.AddMessage("Radni prostor je uspješno osvježen.", StatusMessageType.Info);
      StateHasChanged();
   }

   private async Task SaveScriptAsync()
   {
      if (!string.IsNullOrWhiteSpace(WorkspaceState.SqlQuery))
      {
         await FileDownloader.DownloadStringAsFileAsync("Query.sql", WorkspaceState.SqlQuery);
      }
   }

   // VQE Diagram Zoom Methods
   private void HandleZoomIn() => _vqeDiagram?.ZoomIn();
   private void HandleZoomOut() => _vqeDiagram?.ZoomOut();
   private void HandleResetZoom() => _vqeDiagram?.ResetZoom();
   private void HandleAutoArrange() => _vqeDiagram?.AutoArrangeDomainsAndTables();

   // ==========================================
   // 7. DRAG & DROP, TABLE DESIGNER & ROUTINES
   // ==========================================

   private void HandleTableDragged(string tableName)
   {
      _draggedTableName = tableName;
      StateHasChanged();
   }

   private async Task OnTableDroppedAsync()
   {
      if (string.IsNullOrEmpty(_draggedTableName))
         return;

      string droppedObject = _draggedTableName;
      _draggedTableName = null;
      StateHasChanged();

      string? scriptToLoad = await QueryFlowService.ResolveDroppedObjectScriptAsync(droppedObject);
      if (!string.IsNullOrEmpty(scriptToLoad))
      {
         await LoadScriptIntoEditorAsync(scriptToLoad);
      }
   }

   private async Task HandleGenerateQueryAsync((TableInfo Table, string QueryType) args)
   {
      string sql = QueryFlowService.GenerateCrudScript(args.Table, args.QueryType);
      await LoadScriptIntoEditorAsync(sql);
   }

   private void OpenTableDesigner()
   {
      _tableToEdit = null;
      _showTableDesigner = true;
      _previousTabIndex = _activeTabIndex;
      _activeTabIndex = TableDesignerTabIndex;
      StateHasChanged();
   }

   private void EditTableDesign(TableInfo table)
   {
      _tableToEdit = table;
      _showTableDesigner = true;
      _previousTabIndex = _activeTabIndex;
      _activeTabIndex = TableDesignerTabIndex;
      StateHasChanged();
   }

   private void CloseTableDesigner()
   {
      _showTableDesigner = false;
      _tableToEdit = null;
      _activeTabIndex = 0;
      _previousTabIndex = 0;
      StateHasChanged();
   }

   private async Task HandleDesignerScriptGeneratedAsync(string sqlScript)
   {
      _showTableDesigner = false;
      _tableToEdit = null;
      await LoadScriptIntoEditorAsync(sqlScript);
      StatusMessages.AddMessage(Loc["TableSqlScriptGenerated"].Value, StatusMessageType.Info);
   }

   protected async Task HandleEditRoutineAsync(RoutineInfo routine)
   {
      string? script = await QueryFlowService.BuildRoutineTestScriptAsync(routine);
      if (!string.IsNullOrEmpty(script))
      {
         await LoadScriptIntoEditorAsync(script);
      }
   }

   protected async Task HandleEditViewAsync(ViewInfo view)
   {
      string? script = await QueryFlowService.BuildProgrammabilityAlterScriptAsync(view.FullName, view.Name, "VIEW");
      if (!string.IsNullOrEmpty(script))
      {
         await LoadScriptIntoEditorAsync(script);
      }
   }

   protected async Task HandleEditFunctionAsync(RoutineInfo func)
   {
      string? script = await QueryFlowService.BuildProgrammabilityAlterScriptAsync(func.FullName, func.Name, "FUNCTION");
      if (!string.IsNullOrEmpty(script))
      {
         await LoadScriptIntoEditorAsync(script);
      }
   }

   private async Task LoadScriptIntoEditorAsync(string sqlScript)
   {
      await OnTabChanged(0);
      WorkspaceState.SetSqlQuery(sqlScript);
      StateHasChanged();
   }

   private string T(string key, string fallback)
   {
      var localized = Loc[key];
      return localized.ResourceNotFound ? fallback : localized.Value;
   }

   // ==========================================
   // 8. DISPOSE
   // ==========================================

   public async ValueTask DisposeAsync()
   {
      _objRef?.Dispose();
      CommandService.OnCommandRequested -= HandleCommandRequested;

      await LayoutService.SaveAsync();

      try
      {
         await WorkspaceState.SaveWorkspaceAsync(true, "working");
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Could not save working workspace during dispose.");
      }
   }
}