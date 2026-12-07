namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Represents a supported UI localization language.
/// </summary>
public class SupportedLanguage
{
   // ==========================================
   // 1. LANGUAGE DEFINITION
   // ==========================================

   /// <summary>
   /// ISO 639-1 / BCP 47 language code (e.g., "en", "sr-Latn", "hr").
   /// </summary>
   public string Code { get; set; } = string.Empty;

   /// <summary>
   /// Language name displayed in the user interface.
   /// </summary>
   public string DisplayName { get; set; } = string.Empty;
}