using System;
using System.Windows;
using System.Windows.Threading;

namespace DbManagerPro.Desktop
{
   public partial class App : System.Windows.Application
   {
      protected override void OnStartup(StartupEventArgs e)
      {
         DispatcherUnhandledException += OnDispatcherUnhandledException;
         base.OnStartup(e);
      }

      private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
      {
         // Poznati bug u Microsoft.Web.WebView2.Wpf kada Windows ugasi monitor ili zaključa ekran
         // nakon dužeg mirovanja (OnDisplaySettingsChanged -> RecoverAfterDisplayChange -> CreateD3D9Device)
         if (e.Exception is ArgumentException argEx &&
             argEx.HResult == unchecked((int)0x80070057) &&
             argEx.StackTrace != null &&
             (argEx.StackTrace.Contains("GraphicsItemD3DImage.RecoverAfterDisplayChange", StringComparison.Ordinal) ||
              argEx.StackTrace.Contains("Direct3DHelper.CreateD3D9Device", StringComparison.Ordinal)))
         {
            e.Handled = true;
         }
      }
   }
}
