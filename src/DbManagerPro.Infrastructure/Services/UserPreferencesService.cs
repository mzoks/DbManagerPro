using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using System.Text.Json;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Infrastructure service for reading, saving, and binding user preferences.
/// Data is saved in the local OS user's AppData folder as a JSON file.
/// </summary>
public class UserPreferencesService : IUserPreferencesService
{
   // ==========================================
   // 1. FIELDS AND STATE
   // ==========================================

   private readonly string _filePath;

   // Optimization: Cache serialization options to avoid recreating them on every call
   private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

   /// <summary>
   /// Cached instance of settings in memory (immediately available to the SQL generator and UI).
   /// </summary>
   public UserPreferences Current { get; private set; } = new();

   /// <summary>
   /// Event that notifies Blazor components to re-render the screen when settings change.
   /// </summary>
   public event Action? OnPreferencesChanged;


   // ==========================================
   // 2. INITIALIZATION (Constructor)
   // ==========================================

   public UserPreferencesService()
   {
      // We store the configuration in: C:\Users\[User]\AppData\Roaming\DbManagerPro\user_preferences.json
      var folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DbManagerPro");

      if (!Directory.Exists(folderPath))
      {
         Directory.CreateDirectory(folderPath);
      }

      _filePath = Path.Combine(folderPath, "user_preferences.json");
   }


   // ==========================================
   // 3. I/O OPERATIONS (Read and Write)
   // ==========================================

   /// <summary>
   /// Loads settings from the JSON file. If the file does not exist or is corrupted, returns default values.
   /// </summary>
   public async Task LoadAsync()
   {
      if (!File.Exists(_filePath))
      {
         Current = new UserPreferences(); // Returns default values
         return;
      }

      try
      {
         var json = await File.ReadAllTextAsync(_filePath);
         Current = JsonSerializer.Deserialize<UserPreferences>(json) ?? new UserPreferences();
      }
      catch
      {
         // If the file exists but is corrupted, fallback to the default configuration
         Current = new UserPreferences();
      }
   }

   /// <summary>
   /// Saves current settings to disk and notifies all subscribers about the change.
   /// </summary>
   public async Task SaveAsync()
   {
      var json = JsonSerializer.Serialize(Current, _jsonOptions);

      await File.WriteAllTextAsync(_filePath, json);

      // Notify UI components to refresh the display
      OnPreferencesChanged?.Invoke();
   }
}