using System.Data.Common;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class WorkspaceStatusBar : ComponentBase, IDisposable
{
   // ==========================================
   // 1. INJECTED SERVICES
   // ==========================================

   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ILogger<WorkspaceStatusBar> Logger { get; set; } = default!;

   // ==========================================
   // 2. STATE & LIFECYCLE
   // ==========================================

   private bool _isMessageHistoryOpen;
   private bool _isDisposed;

   private string FullServerName => GetServerDisplayName();
   private string ActiveDatabaseName => GetDatabaseDisplayName();

   private string ConnectionDetailsTooltip
   {
      get
      {
         var conn = WorkspaceState.ActiveConnection;
         if (conn == null)
            return string.Empty;

         var parts = new List<string>();
         if (!string.IsNullOrWhiteSpace(conn.Name))
            parts.Add(conn.Name);
         if (!string.IsNullOrWhiteSpace(FullServerName))
            parts.Add(FullServerName);
         if (!string.IsNullOrWhiteSpace(ActiveDatabaseName))
            parts.Add(ActiveDatabaseName);

         return string.Join(" • ", parts);
      }
   }

   protected override void OnInitialized()
   {
      StatusMessages.OnMessageAdded += HandleStateUpdated;
      WorkspaceState.OnStateChanged += HandleStateUpdated;
   }

   public void Dispose()
   {
      _isDisposed = true;
      StatusMessages.OnMessageAdded -= HandleStateUpdated;
      WorkspaceState.OnStateChanged -= HandleStateUpdated;
   }

   private async void HandleStateUpdated()
   {
      if (_isDisposed) return;

      try
      {
         await InvokeAsync(StateHasChanged);
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error refreshing WorkspaceStatusBar on state update.");
      }
   }

   // ==========================================
   // 3. CONNECTION INFO HELPERS
   // ==========================================

   private string GetServerDisplayName()
   {
      var conn = WorkspaceState.ActiveConnection;
      if (conn == null)
         return string.Empty;

      return ExtractConnectionValue(
         conn.ConnectionString,
         "Data Source", "Server", "Address", "Addr", "Network Address");
   }

   private string GetDatabaseDisplayName()
   {
      var conn = WorkspaceState.ActiveConnection;
      if (conn == null)
         return string.Empty;

      return ExtractConnectionValue(
         conn.ConnectionString,
         "Initial Catalog", "Database");
   }

   private static string ExtractConnectionValue(string? connectionString, params string[] keys)
   {
      if (string.IsNullOrWhiteSpace(connectionString))
         return string.Empty;

      try
      {
         var builder = new DbConnectionStringBuilder { ConnectionString = connectionString };
         foreach (var key in keys)
         {
            if (builder.TryGetValue(key, out var value) && value != null)
            {
               var str = value.ToString();
               if (!string.IsNullOrWhiteSpace(str))
                  return str;
            }
         }
      }
      catch
      {
         // Ignore malformed connection string
      }

      return string.Empty;
   }

   // ==========================================
   // 4. UI ACTIONS & STYLING HELPERS
   // ==========================================

   private void ToggleMessageHistory() => _isMessageHistoryOpen = !_isMessageHistoryOpen;

   private void CloseMessageHistory() => _isMessageHistoryOpen = false;

   private void ClearHistory()
   {
      StatusMessages.ClearHistory();
      StateHasChanged();
   }

   private static string GetStatusIcon(StatusMessageType? type) => type switch
   {
      StatusMessageType.Error => Icons.Material.Filled.Error,
      StatusMessageType.Warning => Icons.Material.Filled.Warning,
      StatusMessageType.Success => Icons.Material.Filled.CheckCircle,
      StatusMessageType.Recommendation => Icons.Material.Filled.Lightbulb,
      _ => Icons.Material.Filled.Info
   };

   private static string GetStatusBarClass(StatusMessageType? type) => type switch
   {
      StatusMessageType.Error => "mud-theme-error",
      StatusMessageType.Warning => "mud-theme-warning",
      StatusMessageType.Success => "mud-theme-success",
      StatusMessageType.Recommendation => "mud-theme-tertiary",
      _ => "mud-theme-primary"
   };

   private static string GetMessageListItemClass(StatusMessageType type) => type switch
   {
      StatusMessageType.Error => "mud-error-text",
      StatusMessageType.Warning => "mud-warning-text",
      StatusMessageType.Success => "mud-success-text",
      StatusMessageType.Recommendation => "mud-tertiary-text",
      _ => "mud-info-text"
   };
}