using DbManagerPro.Application.Interfaces;
using Microsoft.Data.Sql;
using System.Data;
using System.Text.Json;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Service responsible for finding available SQL Server instances on the network, 
/// as well as managing the history of successfully connected servers.
/// </summary>
public class SqlServerDiscoveryService : IServerDiscoveryService
{
   // ==========================================
   // 1. FIELDS AND SETTINGS
   // ==========================================

   private readonly string _historyFilePath;

   private readonly List<string> _defaultLocalServers = new()
    {
        ".",
        "localhost",
        @".\SQLEXPRESS",
        @"(localdb)\MSSQLLocalDB"
    };


   // ==========================================
   // 2. INITIALIZATION (Constructor)
   // ==========================================

   /// <summary>
   /// Initializes the service and prepares the path to the JSON history file 
   /// inside the user's AppData directory.
   /// </summary>
   public SqlServerDiscoveryService()
   {
      var folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DbManagerPro");

      if (!Directory.Exists(folderPath))
      {
         Directory.CreateDirectory(folderPath);
      }

      _historyFilePath = Path.Combine(folderPath, "server_history.json");
   }


   // ==========================================
   // 3. PUBLIC METHODS (API)
   // ==========================================

   /// <summary>
   /// Scans the local network for available SQL Server instances.
   /// The operation can take a while, so it is executed on a background thread.
   /// </summary>
   /// <returns>A list of unique and sorted server names found.</returns>
   public async Task<IEnumerable<string>> ScanNetworkServersAsync()
   {
      // We use HashSet with case-insensitive comparison to prevent duplicates
      var servers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

      // SqlDataSourceEnumerator.GetDataSources() is a synchronous and slow method,
      // so we wrap it in Task.Run to prevent blocking the UI thread (Blazor).
      await Task.Run(() =>
      {
         DataTable? table = SqlDataSourceEnumerator.Instance.GetDataSources();
         if (table != null)
         {
            foreach (DataRow row in table.Rows)
            {
               string serverName = row["ServerName"]?.ToString() ?? string.Empty;
               string instanceName = row["InstanceName"]?.ToString() ?? string.Empty;

               if (string.IsNullOrWhiteSpace(instanceName))
               {
                  servers.Add(serverName);
               }
               else
               {
                  servers.Add($@"{serverName}\{instanceName}");
               }
            }
         }
      });

      return servers.OrderBy(s => s);
   }

   /// <summary>
   /// Returns a combined list of default local servers and servers from the saved history.
   /// </summary>
   /// <returns>A list of unique and sorted server names.</returns>
   public async Task<IEnumerable<string>> GetSavedServersAsync()
   {
      // We start with the default servers
      var servers = new HashSet<string>(_defaultLocalServers, StringComparer.OrdinalIgnoreCase);

      if (File.Exists(_historyFilePath))
      {
         try
         {
            string json = await File.ReadAllTextAsync(_historyFilePath);
            var history = JsonSerializer.Deserialize<List<string>>(json);

            if (history != null)
            {
               foreach (var s in history)
               {
                  servers.Add(s);
               }
            }
         }
         catch
         {
            // In case of a corrupted JSON or read error, 
            // we silently continue with just the default servers.
         }
      }

      return servers.OrderBy(s => s);
   }

   /// <summary>
   /// Adds a new server to the history (if it doesn't already exist) and saves the changes to the JSON file.
   /// Default local servers are not saved to the file.
   /// </summary>
   /// <param name="serverName">The name of the server to save (e.g., '192.168.1.10\SQLEXPRESS').</param>
   public async Task SaveServerToHistoryAsync(string serverName)
   {
      if (string.IsNullOrWhiteSpace(serverName))
         return;

      var servers = new HashSet<string>(await GetSavedServersAsync(), StringComparer.OrdinalIgnoreCase);

      // HashSet.Add returns false if the element already exists, saving us I/O operations (writing to file)
      if (servers.Add(serverName))
      {
         // We only save those that are NOT part of the system default servers
         var historyToSave = servers
             .Where(s => !_defaultLocalServers.Contains(s, StringComparer.OrdinalIgnoreCase));

         // We format JSON (WriteIndented) so it's readable if the user opens it in Notepad
         var options = new JsonSerializerOptions { WriteIndented = true };
         string json = JsonSerializer.Serialize(historyToSave, options);

         await File.WriteAllTextAsync(_historyFilePath, json);
      }
   }
}