using System;
using System.Text.Json;
using System.Threading.Tasks;
using DbManagerPro.Application.Interfaces;
using Microsoft.JSInterop;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// Browser-backed implementation of <see cref="ILocalStorageService"/> using Blazor <see cref="IJSRuntime"/>
/// to persist and retrieve JSON-serialized state in <c>window.localStorage</c>.
/// </summary>
public class BrowserLocalStorageService : ILocalStorageService
{
   // ==========================================
   // 1. FIELDS & SERIALIZER CONFIGURATION
   // ==========================================

   private static readonly JsonSerializerOptions SerializerOptions = new()
   {
      PropertyNameCaseInsensitive = true
   };

   private readonly IJSRuntime _js;

   // ==========================================
   // 2. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="BrowserLocalStorageService"/> class.
   /// </summary>
   /// <param name="js">The Blazor JavaScript interop runtime.</param>
   public BrowserLocalStorageService(IJSRuntime js)
   {
      _js = js ?? throw new ArgumentNullException(nameof(js));
   }

   // ==========================================
   // 3. PUBLIC STORAGE OPERATIONS
   // ==========================================

   /// <summary>
   /// Serializes the specified item to JSON and stores it in browser <c>localStorage</c> under the given key.
   /// </summary>
   /// <typeparam name="T">Type of the object to serialize.</typeparam>
   /// <param name="key">Unique storage key.</param>
   /// <param name="item">Object instance to persist.</param>
   public async Task SetItemAsync<T>(string key, T item)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(key);

      string json = JsonSerializer.Serialize(item, SerializerOptions);
      await _js.InvokeVoidAsync("localStorage.setItem", key, json);
   }

   /// <summary>
   /// Retrieves and deserializes an item from browser <c>localStorage</c> for the given key.
   /// Returns <c>default</c> if the key does not exist or if the stored JSON cannot be deserialized.
   /// </summary>
   /// <typeparam name="T">Expected target type.</typeparam>
   /// <param name="key">Unique storage key.</param>
   /// <returns>The deserialized object, or <c>default</c> if not found or invalid.</returns>
   public async Task<T?> GetItemAsync<T>(string key)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(key);

      string? json = await _js.InvokeAsync<string?>("localStorage.getItem", key);

      if (string.IsNullOrWhiteSpace(json))
         return default;

      try
      {
         return JsonSerializer.Deserialize<T>(json, SerializerOptions);
      }
      catch (JsonException)
      {
         // Return default if stored JSON is corrupted or incompatible with the current model schema
         return default;
      }
   }
}