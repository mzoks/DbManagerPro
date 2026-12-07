using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using DbManagerPro.Application.Interfaces;
using Microsoft.JSInterop;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// Browser-backed implementation of <see cref="IFileDownloadService"/> that streams string content
/// to the client as a downloadable file using Blazor JavaScript interop.
/// </summary>
public class FileDownloadService : IFileDownloadService
{
   // ==========================================
   // 1. FIELDS
   // ==========================================

   private readonly IJSRuntime _jsRuntime;

   // ==========================================
   // 2. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="FileDownloadService"/> class.
   /// </summary>
   /// <param name="jsRuntime">The Blazor JavaScript interop runtime.</param>
   public FileDownloadService(IJSRuntime jsRuntime)
   {
      _jsRuntime = jsRuntime ?? throw new ArgumentNullException(nameof(jsRuntime));
   }

   // ==========================================
   // 3. PUBLIC DOWNLOAD OPERATIONS
   // ==========================================

   /// <summary>
   /// Encodes the specified text content as UTF-8 and triggers a browser file download.
   /// </summary>
   /// <param name="filename">Target name of the downloaded file (including extension).</param>
   /// <param name="content">Text content to write into the downloaded file.</param>
   public async Task DownloadStringAsFileAsync(string filename, string content)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(filename);

      byte[] bytes = Encoding.UTF8.GetBytes(content ?? string.Empty);
      using var stream = new MemoryStream(bytes);
      using var streamRef = new DotNetStreamReference(stream);

      await _jsRuntime.InvokeVoidAsync("downloadFileFromStream", filename, streamRef);
   }
}