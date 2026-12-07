using System.Threading.Tasks;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines client-side file download operations for streaming generated text content
/// (such as SQL scripts, CSV, or JSON exports) to the user's browser.
/// </summary>
public interface IFileDownloadService
{
   // ==========================================
   // 1. DOWNLOAD OPERATIONS
   // ==========================================

   /// <summary>
   /// Encodes the specified string content and initiates a browser file download.
   /// </summary>
   /// <param name="filename">Target file name including extension (e.g., <c>export.csv</c>).</param>
   /// <param name="content">Text content to write into the downloaded file.</param>
   Task DownloadStringAsFileAsync(string filename, string content);
}