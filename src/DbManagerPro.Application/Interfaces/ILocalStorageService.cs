using System.Threading.Tasks;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines client-side browser storage operations for persisting and retrieving
/// serialized state across user sessions.
/// </summary>
public interface ILocalStorageService
{
   // ==========================================
   // 1. STORAGE OPERATIONS
   // ==========================================

   /// <summary>
   /// Serializes the specified item and stores it under the given key.
   /// </summary>
   /// <typeparam name="T">Type of the object to store.</typeparam>
   /// <param name="key">Unique storage key.</param>
   /// <param name="item">Object instance to persist.</param>
   Task SetItemAsync<T>(string key, T item);

   /// <summary>
   /// Retrieves and deserializes the stored item associated with the specified key.
   /// </summary>
   /// <typeparam name="T">Expected target type of the stored item.</typeparam>
   /// <param name="key">Unique storage key.</param>
   /// <returns>The deserialized object if found and valid; otherwise <c>default</c>.</returns>
   Task<T?> GetItemAsync<T>(string key);
}