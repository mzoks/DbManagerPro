using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class AboutDialog : ComponentBase
{
   private const string GitHubRepoUrl = "https://github.com/mzoks/DbManagerPro";
   private const string LicenseUrl = "https://polyformproject.org/licenses/noncommercial/1.0.0";

   [CascadingParameter]
   private IMudDialogInstance MudDialog { get; set; } = default!;

   private string AppVersion { get; set; } = "1.0.0";
   private string RuntimeVersion { get; set; } = string.Empty;

   protected override void OnInitialized()
   {
      var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
      AppVersion = assembly
         .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
         .InformationalVersion
         ?? assembly.GetName().Version?.ToString(3)
         ?? "1.0.0";

      RuntimeVersion = RuntimeInformation.FrameworkDescription;
   }

   private string T(string key, string fallback)
   {
      var localized = Loc[key];
      return localized.ResourceNotFound ? fallback : localized.Value;
   }

   private void Close() => MudDialog.Close();

   private static void OpenUrl(string url)
   {
      try
      {
         Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
      }
      catch
      {
         // Ignore if no default browser is registered
      }
   }
}