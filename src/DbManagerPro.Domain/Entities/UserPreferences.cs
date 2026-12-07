using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Root container holding all user preferences, theme settings,
/// SQL formatting options, and visual workspace/diagram layout states.
/// </summary>
public class UserPreferences
{
   // ==========================================
   // 1. APPEARANCE AND LOCALIZATION
   // ==========================================

   /// <summary>
   /// Indicates whether the dark UI theme is enabled.
   /// </summary>
   public bool IsDarkMode { get; set; } = false;

   /// <summary>
   /// Currently selected UI language code (e.g., "en", "sr-Latn").
   /// </summary>
   public string Language { get; set; } = "en";

   /// <summary>
   /// Dynamic list of supported UI languages persisted in JSON configuration.
   /// </summary>
   public List<SupportedLanguage> SupportedLanguages { get; set; } = new()
   {
      new SupportedLanguage { Code = "en", DisplayName = "English" },
      new SupportedLanguage { Code = "sr-Latn", DisplayName = "Srpski (Latinica)" },
      new SupportedLanguage { Code = "sr-Cyrl", DisplayName = "Српски (Ћирилица)" },
      new SupportedLanguage { Code = "hr", DisplayName = "Hrvatski" }
   };

   // ==========================================
   // 2. QUERY EXECUTION AND FORMATTING
   // ==========================================

   /// <summary>
   /// Default maximum number of rows returned when not explicitly specified (TOP clause).
   /// </summary>
   public int DefaultTopRows { get; set; } = 100;

   /// <summary>
   /// ScriptDom generator configuration for SQL query formatting.
   /// </summary>
   public ScriptDomSettings SqlFormatting { get; set; } = new();

   // ==========================================
   // 3. WORKSPACE AND DIAGRAM STATE
   // ==========================================

   /// <summary>
   /// Saved configuration for the automatic workspace mode.
   /// </summary>
   public WorkspaceConfig? AutoWorkspace { get; set; }

   /// <summary>
   /// Saved configuration for the manual workspace mode.
   /// </summary>
   public WorkspaceConfig? ManualWorkspace { get; set; }

   /// <summary>
   /// Persisted diagram layouts (zoom level and table/container positions) keyed by schema or context identifier.
   /// </summary>
   public Dictionary<string, DiagramState> DiagramLayouts { get; set; } = new();

   /// <summary>
   /// User-saved queries available for reloading, keyed by their unique Guid identifier.
   /// </summary>
   public Dictionary<Guid, SavedQueryConfig> SavedQueries { get; set; } = new();
}

// ==========================================
// DIAGRAM CANVAS HELPER MODELS
// ==========================================

/// <summary>
/// Describes the visual state of a single diagram canvas, including zoom level and element positions.
/// </summary>
public class DiagramState
{
   /// <summary>
   /// Current zoom level of the canvas (defaults to 1.0 / 100%).
   /// </summary>
   public double ZoomLevel { get; set; } = 1.0;

   /// <summary>
   /// Table display mode (full columns, keys only, or headers only) specific to this diagram.
   /// </summary>
   public TableViewMode ViewMode { get; set; } = TableViewMode.Full;

   /// <summary>
   /// Dictionary of layout states (coordinates and dimensions) for tables and subquery containers on this canvas.
   /// </summary>
   public Dictionary<string, TableLayoutState> Tables { get; set; } = new();
}

/// <summary>
/// Helper class for serializing the coordinates and dimensions of individual elements on the canvas.
/// </summary>
public class TableLayoutState
{
   public double X { get; set; }
   public double Y { get; set; }
   public double Width { get; set; }
   public double Height { get; set; }
}