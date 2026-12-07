using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using Microsoft.AspNetCore.Components;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class ConnectionManagerDialog : ComponentBase
{
   // ==========================================
   // 1. INJECTED SERVICES & PARAMETERS
   // ==========================================

   [Inject] public IConnectionStorageService Storage { get; set; } = default!;
   [Inject] public IDialogService DialogService { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ILogger<ConnectionManagerDialog> Logger { get; set; } = default!;

   [CascadingParameter]
   public IMudDialogInstance MudDialog { get; set; } = null!;

   // ==========================================
   // 2. PRIVATE STATE VARIABLES
   // ==========================================

   private List<DatabaseConnection>? _connections;
   private bool _hasChanges;

   // ==========================================
   // 3. LIFECYCLE METHODS
   // ==========================================

   protected override async Task OnInitializedAsync()
   {
      await LoadConnectionsAsync();
   }

   // ==========================================
   // 4. CORE BUSINESS LOGIC
   // ==========================================

   private async Task LoadConnectionsAsync()
   {
      try
      {
         var connections = await Storage.GetAllConnectionsAsync();
         _connections = connections.ToList();
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error loading saved database connections.");
         _connections = new List<DatabaseConnection>();
         StatusMessages.AddMessage($"Greška pri učitavanju konekcija: {ex.Message}", StatusMessageType.Error);
      }
   }

   private string GetServerName(string connectionString)
   {
      if (string.IsNullOrWhiteSpace(connectionString))
         return Loc["Unknown"].Value;

      try
      {
         var builder = new SqlConnectionStringBuilder(connectionString);
         return string.IsNullOrWhiteSpace(builder.DataSource)
             ? Loc["Unknown"].Value
             : builder.DataSource;
      }
      catch
      {
         return Loc["Unknown"].Value;
      }
   }

   // ==========================================
   // 5. DIALOG ACTION HANDLERS
   // ==========================================

   private void CloseDialog()
   {
      MudDialog.Close(DialogResult.Ok(_hasChanges));
   }

   private async Task OpenAddDialogAsync()
   {
      var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Medium, FullWidth = true };
      var dialog = await DialogService.ShowAsync<ConnectionDialog>(Loc["NewConnection"].Value, options);
      var result = await dialog.Result;

      if (result != null && !result.Canceled && result.Data is DatabaseConnection newConn)
      {
         try
         {
            await Storage.SaveConnectionAsync(newConn);
            _hasChanges = true;
            StatusMessages.AddMessage(Loc["ConnectionAddedSuccess"].Value, StatusMessageType.Success);
            await LoadConnectionsAsync();
         }
         catch (Exception ex)
         {
            Logger.LogError(ex, "Error saving new connection {ConnectionName}.", newConn.Name);
            StatusMessages.AddMessage($"Greška pri čuvanju konekcije: {ex.Message}", StatusMessageType.Error);
         }
      }
   }

   private async Task OpenEditDialogAsync(DatabaseConnection conn)
   {
      var editModel = new DatabaseConnection
      {
         Id = conn.Id,
         Name = conn.Name,
         Environment = conn.Environment,
         ConnectionString = conn.ConnectionString
      };

      var parameters = new DialogParameters { ["Connection"] = editModel };
      var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Medium, FullWidth = true };

      var dialog = await DialogService.ShowAsync<ConnectionDialog>(Loc["EditConnection"].Value, parameters, options);
      var result = await dialog.Result;

      if (result != null && !result.Canceled && result.Data is DatabaseConnection updatedConn)
      {
         try
         {
            await Storage.UpdateConnectionAsync(updatedConn);
            _hasChanges = true;
            StatusMessages.AddMessage(Loc["ConnectionUpdatedSuccess"].Value, StatusMessageType.Success);
            await LoadConnectionsAsync();
         }
         catch (Exception ex)
         {
            Logger.LogError(ex, "Error updating connection {ConnectionId}.", updatedConn.Id);
            StatusMessages.AddMessage($"Greška pri izmjeni konekcije: {ex.Message}", StatusMessageType.Error);
         }
      }
   }

   private async Task DeleteConnectionAsync(DatabaseConnection conn)
   {
      bool confirmed = await DialogService.ShowMessageBoxAsync(
          Loc["DeleteConfirmation"].Value,
          Loc["DeleteConnectionConfirmMsg", conn.Name].Value,
          yesText: Loc["DeleteExclamation"].Value,
          cancelText: Loc["Cancel"].Value) ?? false;

      if (!confirmed)
         return;

      try
      {
         await Storage.DeleteConnectionAsync(conn.Id);
         _hasChanges = true;
         StatusMessages.AddMessage(Loc["ConnectionDeletedWarning"].Value, StatusMessageType.Warning);
         await LoadConnectionsAsync();
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error deleting connection {ConnectionId}.", conn.Id);
         StatusMessages.AddMessage($"Greška pri brisanju konekcije: {ex.Message}", StatusMessageType.Error);
      }
   }

   // ==========================================
   // 6. UI HELPERS
   // ==========================================

   private static Color GetEnvironmentColor(DatabaseEnvironment env) => env switch
   {
      DatabaseEnvironment.Production => Color.Error,
      DatabaseEnvironment.Staging => Color.Warning,
      DatabaseEnvironment.Development => Color.Success,
      DatabaseEnvironment.Local => Color.Info,
      _ => Color.Default
   };
}