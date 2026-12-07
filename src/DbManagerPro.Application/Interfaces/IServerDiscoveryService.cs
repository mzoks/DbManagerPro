using System.Collections.Generic;
using System.Threading.Tasks;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines operations for discovering SQL Server instances on the local network
/// and managing a history of previously used server names.
/// </summary>
public interface IServerDiscoveryService
{
   // ==========================================
   // 1. NETWORK DISCOVERY
   // ==========================================

   /// <summary>
   /// Scans the local network for available SQL Server instances.
   /// </summary>
   /// <returns>A collection of discovered SQL Server instance names.</returns>
   Task<IEnumerable<string>> ScanNetworkServersAsync();

   // ==========================================
   // 2. SERVER HISTORY MANAGEMENT
   // ==========================================

   /// <summary>
   /// Retrieves previously saved or known SQL Server names from local history.
   /// </summary>
   /// <returns>A collection of saved server names for quick selection.</returns>
   Task<IEnumerable<string>> GetSavedServersAsync();

   /// <summary>
   /// Persists a server name to the local history so it remains available in connection dropdown lists.
   /// </summary>
   /// <param name="serverName">The SQL Server host or instance name to save.</param>
   Task SaveServerToHistoryAsync(string serverName);
}