using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using Microsoft.AspNetCore.Components;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class ConnectionDialog : ComponentBase
{
   // ==========================================
   // 1. INJECTED SERVICES & PARAMETERS
   // ==========================================

   [Inject] public IDbExplorerService DbExplorer { get; set; } = default!;
   [Inject] public IServerDiscoveryService DiscoveryService { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ILogger<ConnectionDialog> Logger { get; set; } = default!;

   [CascadingParameter]
   public IMudDialogInstance MudDialog { get; set; } = null!;

   [Parameter]
   public DatabaseConnection Connection { get; set; } = new();

   // ==========================================
   // 2. PRIVATE STATE VARIABLES
   // ==========================================

   private int _activeTabIndex;
   private bool _isTesting;
   private bool _isScanning;
   private bool _isLoadingDatabases;

   private List<string> _availableServers = new();
   private List<string> _availableDatabases = new();

   // Visual Builder specific state variables
   private string _serverName = string.Empty;
   private string _databaseName = string.Empty;
   private bool _useWindowsAuth = true;
   private string _username = string.Empty;
   private string _password = string.Empty;
   private bool _trustServerCertificate = true;
   private bool _multipleActiveResultSets;

   // ==========================================
   // 3. LIFECYCLE & TAB SYNCHRONIZATION
   // ==========================================

   protected override async Task OnInitializedAsync()
   {
      var savedServers = await DiscoveryService.GetSavedServersAsync();
      _availableServers = savedServers.ToList();

      if (!string.IsNullOrWhiteSpace(Connection.ConnectionString))
      {
         ParseConnectionString(showNotification: false);
      }
   }

   private void OnTabChanged(int newIndex)
   {
      if (_activeTabIndex == 0 && newIndex == 1 && !string.IsNullOrWhiteSpace(_serverName))
      {
         GenerateConnectionString();
      }

      _activeTabIndex = newIndex;
   }

   // ==========================================
   // 4. SERVER DISCOVERY METHODS
   // ==========================================

   private Task<IEnumerable<string>> SearchServersAsync(string value, CancellationToken token)
   {
      if (string.IsNullOrWhiteSpace(value))
      {
         return Task.FromResult(_availableServers.AsEnumerable());
      }

      var filtered = _availableServers.Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase));
      return Task.FromResult(filtered);
   }

   private async Task LoadLocalServersAsync()
   {
      var locals = await DiscoveryService.GetSavedServersAsync();

      foreach (var srv in locals)
      {
         if (!_availableServers.Contains(srv))
         {
            _availableServers.Add(srv);
         }
      }

      StatusMessages.AddMessage(Loc["LocalServersLoaded"].Value, StatusMessageType.Info);
   }

   private async Task ScanNetworkServersAsync()
   {
      _isScanning = true;

      try
      {
         StatusMessages.AddMessage(Loc["NetworkScanStarted"].Value, StatusMessageType.Info);
         var networkServers = await DiscoveryService.ScanNetworkServersAsync();

         foreach (var srv in networkServers)
         {
            if (!_availableServers.Contains(srv))
            {
               _availableServers.Add(srv);
            }
         }

         StatusMessages.AddMessage(Loc["NetworkServersFound", networkServers.Count()].Value, StatusMessageType.Success);
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Network server scan failed.");
         StatusMessages.AddMessage(Loc["ConnectionFailed"].Value, StatusMessageType.Error);
      }
      finally
      {
         _isScanning = false;
      }
   }

   // ==========================================
   // 5. DATABASE DISCOVERY METHODS
   // ==========================================

   private async Task LoadDatabasesAsync()
   {
      if (string.IsNullOrWhiteSpace(_serverName))
      {
         StatusMessages.AddMessage(Loc["SelectServerFirst"].Value, StatusMessageType.Warning);
         return;
      }

      _isLoadingDatabases = true;

      try
      {
         var builder = new SqlConnectionStringBuilder
         {
            DataSource = _serverName.Trim(),
            IntegratedSecurity = _useWindowsAuth,
            TrustServerCertificate = _trustServerCertificate
         };

         if (!_useWindowsAuth)
         {
            builder.UserID = _username;
            builder.Password = _password;
         }

         var databases = await DbExplorer.GetDatabaseNamesAsync(builder.ConnectionString);
         _availableDatabases = databases.ToList();

         if (!string.IsNullOrWhiteSpace(_databaseName) && !_availableDatabases.Contains(_databaseName))
         {
            _availableDatabases.Insert(0, _databaseName);
         }

         StatusMessages.AddMessage(Loc["DatabasesLoaded", _availableDatabases.Count].Value, StatusMessageType.Success);
      }
      catch (Exception ex)
      {
         StatusMessages.AddMessage(Loc["LoadDatabasesError", ex.Message].Value, StatusMessageType.Error);
      }
      finally
      {
         _isLoadingDatabases = false;
      }
   }

   // ==========================================
   // 6. CONNECTION STRING CONVERSION
   // ==========================================

   private void GenerateConnectionString()
   {
      var builder = new SqlConnectionStringBuilder
      {
         DataSource = _serverName.Trim(),
         IntegratedSecurity = _useWindowsAuth,
         TrustServerCertificate = _trustServerCertificate,
         MultipleActiveResultSets = _multipleActiveResultSets
      };

      if (!string.IsNullOrWhiteSpace(_databaseName))
      {
         builder.InitialCatalog = _databaseName.Trim();
      }

      if (!_useWindowsAuth)
      {
         builder.UserID = _username;
         builder.Password = _password;
      }

      Connection.ConnectionString = builder.ConnectionString;
   }

   private void ParseConnectionString(bool showNotification = true)
   {
      try
      {
         var builder = new SqlConnectionStringBuilder(Connection.ConnectionString);

         _serverName = builder.DataSource;
         _databaseName = builder.InitialCatalog;
         _useWindowsAuth = builder.IntegratedSecurity;
         _username = builder.UserID;
         _password = builder.Password;
         _trustServerCertificate = builder.TrustServerCertificate;
         _multipleActiveResultSets = builder.MultipleActiveResultSets;

         if (!string.IsNullOrWhiteSpace(_databaseName) && !_availableDatabases.Contains(_databaseName))
         {
            _availableDatabases.Add(_databaseName);
         }

         if (showNotification)
         {
            StatusMessages.AddMessage(Loc["ParseSuccess"].Value, StatusMessageType.Success);
         }
      }
      catch
      {
         if (showNotification)
         {
            StatusMessages.AddMessage(Loc["ParseError"].Value, StatusMessageType.Error);
         }
      }
   }

   private string? ResolveServerNameForHistory()
   {
      if (!string.IsNullOrWhiteSpace(_serverName))
         return _serverName.Trim();

      try
      {
         var builder = new SqlConnectionStringBuilder(Connection.ConnectionString);
         return string.IsNullOrWhiteSpace(builder.DataSource) ? null : builder.DataSource.Trim();
      }
      catch
      {
         return null;
      }
   }

   // ==========================================
   // 7. DIALOG ACTION HANDLERS
   // ==========================================

   private void Cancel() => MudDialog.Cancel();

   private async Task SubmitAsync()
   {
      if (_activeTabIndex == 0)
      {
         if (string.IsNullOrWhiteSpace(Connection.Name) || string.IsNullOrWhiteSpace(_serverName))
         {
            StatusMessages.AddMessage(Loc["NameAndServerRequired"].Value, StatusMessageType.Warning);
            return;
         }

         GenerateConnectionString();
      }
      else if (string.IsNullOrWhiteSpace(Connection.Name) || string.IsNullOrWhiteSpace(Connection.ConnectionString))
      {
         StatusMessages.AddMessage(Loc["NameAndServerRequired"].Value, StatusMessageType.Warning);
         return;
      }

      string? serverToSave = ResolveServerNameForHistory();
      if (!string.IsNullOrWhiteSpace(serverToSave))
      {
         await DiscoveryService.SaveServerToHistoryAsync(serverToSave);
      }

      MudDialog.Close(DialogResult.Ok(Connection));
   }

   private async Task TestConnectionAsync()
   {
      if (_activeTabIndex == 0)
      {
         if (string.IsNullOrWhiteSpace(_serverName))
         {
            StatusMessages.AddMessage(Loc["InsufficientDataForTest"].Value, StatusMessageType.Warning);
            return;
         }

         GenerateConnectionString();
      }
      else if (string.IsNullOrWhiteSpace(Connection.ConnectionString))
      {
         StatusMessages.AddMessage(Loc["InsufficientDataForTest"].Value, StatusMessageType.Warning);
         return;
      }

      _isTesting = true;

      try
      {
         bool isSuccess = await DbExplorer.TestConnectionAsync(Connection.ConnectionString);

         if (isSuccess)
         {
            StatusMessages.AddMessage(Loc["ConnectionSuccessful"].Value, StatusMessageType.Success);
         }
         else
         {
            StatusMessages.AddMessage(Loc["ConnectionFailed"].Value, StatusMessageType.Error);
         }
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Connection test threw an exception.");
         StatusMessages.AddMessage(Loc["ConnectionFailed"].Value, StatusMessageType.Error);
      }
      finally
      {
         _isTesting = false;
      }
   }
}