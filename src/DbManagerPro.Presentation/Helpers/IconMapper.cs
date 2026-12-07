using MudBlazor;

namespace DbManagerPro.Presentation.Helpers
{
   public static class IconMapper
   {
      public static string GetIcon(string iconName)
      {
         return iconName switch
         {
            "PlayArrow" => Icons.Material.Filled.PlayArrow,
            "PublishedWithChanges" => Icons.Material.Filled.PublishedWithChanges,
            "Spellcheck" => Icons.Material.Filled.Spellcheck,
            "InsertDriveFile" => Icons.Material.Filled.InsertDriveFile,
            "Save" => Icons.Material.Filled.Save,
            "FormatPaint" => Icons.Material.Filled.FormatPaint,
            "AutoFixHigh" => Icons.Material.Filled.AutoFixHigh,

            // Fallback ikonica ako se pojavi neko nepoznato ime
            _ => Icons.Material.Filled.Build
         };
      }
   }
}