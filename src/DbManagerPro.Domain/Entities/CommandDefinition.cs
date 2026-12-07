using System.Text.Json.Serialization;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents a user command definition within the application.
/// Used for dynamically building menus, toolbars, and managing keyboard shortcuts.
/// </summary>
public class CommandDefinition
{
   // ==========================================
   // 1. IDENTIFICATION AND DISPLAY (UI)
   // ==========================================

   /// <summary>
   /// Unique command identifier (e.g., "ExecuteQuery").
   /// Typically bound to constants defined in the AppCommands class.
   /// </summary>
   public string Id { get; set; } = string.Empty;

   /// <summary>
   /// User-friendly command name displayed in the UI (e.g., "Execute Query").
   /// </summary>
   public string DisplayName { get; set; } = string.Empty;

   /// <summary>
   /// Command category used for grouping in menus or settings (e.g., "Editor", "File").
   /// </summary>
   public string Category { get; set; } = string.Empty;

   /// <summary>
   /// Icon identifier (e.g., "PlayArrow", "Save"), mapped to actual UI icons via IconMapper.
   /// </summary>
   public string IconName { get; set; } = string.Empty;

   // ==========================================
   // 2. KEYBOARD SHORTCUTS
   // ==========================================

   /// <summary>
   /// Default keyboard shortcut (e.g., "F5", "Ctrl+S").
   /// </summary>
   public string DefaultShortcut { get; set; } = string.Empty;

   /// <summary>
   /// User-defined keyboard shortcut that overrides the default shortcut.
   /// </summary>
   public string CustomShortcut { get; set; } = string.Empty;

   /// <summary>
   /// Returns the active keyboard shortcut (the custom shortcut if defined, otherwise the default shortcut).
   /// Excluded from JSON serialization as it is a computed property.
   /// </summary>
   [JsonIgnore]
   public string ActiveShortcut => !string.IsNullOrWhiteSpace(CustomShortcut) ? CustomShortcut : DefaultShortcut;
}