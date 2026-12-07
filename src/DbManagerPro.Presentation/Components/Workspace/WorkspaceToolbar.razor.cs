using DbManagerPro.Application.Constants;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class WorkspaceToolbar : ComponentBase, IDisposable
{
   // ==========================================
   // 1. INJECTED SERVICES
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ICommandService CommandService { get; set; } = default!;
   [Inject] public ICommandConfigService CommandConfig { get; set; } = default!;
   [Inject] public ILogger<WorkspaceToolbar> Logger { get; set; } = default!;

   // ==========================================
   // 2. CASCADING & COMPONENT PARAMETERS
   // ==========================================

   [CascadingParameter(Name = "GlobalDarkMode")] public bool GlobalDarkMode { get; set; }
   [CascadingParameter(Name = "ToggleTheme")] public Func<Task>? ToggleTheme { get; set; }

   [Parameter] public bool? HasResults { get; set; }
   [Parameter] public bool HasUnsavedChanges { get; set; }
   [Parameter] public TableViewMode ViewMode { get; set; }
   [Parameter] public int ActiveTabIndex { get; set; }
   [Parameter] public double CurrentZoomLevel { get; set; } = 1.0;
   [Parameter] public bool IsVqeEnabled { get; set; } = true;
   [Parameter] public EventCallback<bool> OnVqeToggled { get; set; }

   // ==========================================
   // 3. EVENT CALLBACKS
   // ==========================================

   [Parameter] public EventCallback<int> OnTabChanged { get; set; }
   [Parameter] public EventCallback<TableViewMode> OnViewModeChanged { get; set; }
   [Parameter] public EventCallback<Guid> OnConnectionSelected { get; set; }

   [Parameter] public EventCallback OnZoomIn { get; set; }
   [Parameter] public EventCallback OnZoomOut { get; set; }
   [Parameter] public EventCallback OnResetZoom { get; set; }
   [Parameter] public EventCallback OnAutoArrange { get; set; }

   [Parameter] public EventCallback OnOpenSettings { get; set; }
   [Parameter] public EventCallback OnSaveQueryClicked { get; set; }
   [Parameter] public EventCallback OnManageQueriesClicked { get; set; }

   // ==========================================
   // 4. COMPUTED STATE FROM WORKSPACE STATE
   // ==========================================

   private List<DatabaseConnection> Connections => WorkspaceState.Connections ?? new();
   private Guid SelectedConnectionId => WorkspaceState.ActiveConnection?.Id ?? Guid.Empty;
   private string SqlQuery => WorkspaceState.SqlQuery ?? string.Empty;
   private bool EffectiveHasResults => HasResults ?? (WorkspaceState.CurrentQueryResult is { Rows.Count: > 0 });

   // ==========================================
   // 5. LIFECYCLE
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
         Logger.LogError(ex, "Error refreshing WorkspaceToolbar on state change.");
      }
   }

   // ==========================================
   // 6. ACTIONS & TOOLTIP HELPERS
   // ==========================================

   private async Task HandleOpenSettingsAsync()
   {
      if (OnOpenSettings.HasDelegate)
      {
         await OnOpenSettings.InvokeAsync();
      }
      else
      {
         CommandService.RequestCommand(AppCommands.OpenSettings);
      }
   }

   private string T(string key, string fallback)
   {
      var localized = Loc[key];
      return localized.ResourceNotFound ? fallback : localized.Value;
   }

   private string GetTooltip(string commandId, string baseText)
   {
      if (CommandConfig?.Commands == null)
         return baseText;

      var cmd = CommandConfig.Commands.FirstOrDefault(c => c.Id == commandId);
      if (cmd != null && !string.IsNullOrEmpty(cmd.ActiveShortcut))
      {
         return $"{baseText} ({FormatShortcut(cmd.ActiveShortcut)})";
      }

      return baseText;
   }

   private static string FormatShortcut(string rawShortcut)
   {
      if (string.IsNullOrEmpty(rawShortcut))
         return string.Empty;

      var parts = rawShortcut.Split('+');
      for (int i = 0; i < parts.Length; i++)
      {
         if (parts[i].Length > 0)
         {
            parts[i] = char.ToUpper(parts[i][0]) + parts[i].Substring(1).ToLower();
         }
      }
      return string.Join("+", parts);
   }
}