using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using System.Text.Json;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Infrastructure service for storing database settings (connection strings).
/// Data is saved in the current OS user's AppData folder as a JSON file.
/// </summary>
public class LocalJsonConnectionStorage : IConnectionStorageService
{
   // ==========================================
   // 1. STATE AND CONFIGURATION
   // ==========================================

   private readonly string _filePath;

   // Optimization: Cache serialization options to avoid recreating them on every call
   private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };


   // ==========================================
   // 2. INITIALIZATION (Constructor)
   // ==========================================

   public LocalJsonConnectionStorage()
   {
      // We store the configuration in: C:\Users\[User]\AppData\Roaming\DbManagerPro\connections.json
      var folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DbManagerPro");

      if (!Directory.Exists(folderPath))
      {
         Directory.CreateDirectory(folderPath);
      }

      _filePath = Path.Combine(folderPath, "connections.json");
   }


   // ==========================================
   // 3. I/O OPERATIONS (Read and Write)
   // ==========================================

   public async Task<IEnumerable<DatabaseConnection>> GetAllConnectionsAsync()
   {
      if (!File.Exists(_filePath))
      {
         return new List<DatabaseConnection>();
      }

      var json = await File.ReadAllTextAsync(_filePath);
      return JsonSerializer.Deserialize<List<DatabaseConnection>>(json) ?? new List<DatabaseConnection>();
   }

   public async Task SaveConnectionAsync(DatabaseConnection connection)
   {
      var connections = (await GetAllConnectionsAsync()).ToList();

      // If the connection already exists ("Insert or Update" logic/Upsert)
      var existing = connections.FirstOrDefault(c => c.Id == connection.Id);
      if (existing != null)
      {
         connections.Remove(existing);
      }

      connections.Add(connection);

      var json = JsonSerializer.Serialize(connections, _jsonOptions);
      await File.WriteAllTextAsync(_filePath, json);
   }

   public async Task UpdateConnectionAsync(DatabaseConnection connection)
   {
      var connections = (await GetAllConnectionsAsync()).ToList();
      var index = connections.FindIndex(c => c.Id == connection.Id);

      if (index >= 0)
      {
         connections[index] = connection;

         var json = JsonSerializer.Serialize(connections, _jsonOptions);
         await File.WriteAllTextAsync(_filePath, json);
      }
   }

   public async Task DeleteConnectionAsync(Guid id)
   {
      var connections = (await GetAllConnectionsAsync()).ToList();
      var itemToRemove = connections.FirstOrDefault(c => c.Id == id);

      if (itemToRemove != null)
      {
         connections.Remove(itemToRemove);

         var json = JsonSerializer.Serialize(connections, _jsonOptions);
         await File.WriteAllTextAsync(_filePath, json);
      }
   }
}