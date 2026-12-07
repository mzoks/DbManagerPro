using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines persistence operations for managing configured database connections.
/// </summary>
public interface IConnectionStorageService
{
   // ==========================================
   // 1. QUERY OPERATIONS
   // ==========================================

   /// <summary>
   /// Retrieves all saved database connections from storage.
   /// </summary>
   /// <returns>A collection of configured <see cref="DatabaseConnection"/> entries.</returns>
   Task<IEnumerable<DatabaseConnection>> GetAllConnectionsAsync();

   // ==========================================
   // 2. MUTATION OPERATIONS
   // ==========================================

   /// <summary>
   /// Persists a new database connection entry to storage.
   /// </summary>
   /// <param name="connection">The database connection configuration to save.</param>
   Task SaveConnectionAsync(DatabaseConnection connection);

   /// <summary>
   /// Updates an existing database connection configuration in storage.
   /// </summary>
   /// <param name="connection">The database connection containing updated properties.</param>
   Task UpdateConnectionAsync(DatabaseConnection connection);

   /// <summary>
   /// Removes a saved database connection from storage by its unique identifier.
   /// </summary>
   /// <param name="id">Unique identifier of the connection to delete.</param>
   Task DeleteConnectionAsync(Guid id);
}