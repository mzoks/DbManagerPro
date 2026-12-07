using DbManagerPro.Application.Interfaces;
using DbManagerPro.Application.Services;
using DbManagerPro.Infrastructure.Providers;
using DbManagerPro.Infrastructure.Services;
using DbManagerPro.Infrastructure.Services.Refactoring;
using DbManagerPro.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace DbManagerPro.Desktop
{
   public partial class MainWindow : Window
   {
      private readonly ServiceProvider? _serviceProvider;
      private bool _isClosing;

      public MainWindow()
      {
         InitializeComponent();
         SetWindowTitle();
         Activated += MainWindow_Activated;

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         var services = new ServiceCollection();

         // ==========================================
         // 1. BLAZOR HYBRID, LOGGING & UI FRAMEWORK
         // ==========================================
         services.AddWpfBlazorWebView();
#if DEBUG
         services.AddBlazorWebViewDeveloperTools();
#endif
         services.AddLogging(builder =>
         {
#if DEBUG
            builder.SetMinimumLevel(LogLevel.Debug);
#else
            builder.SetMinimumLevel(LogLevel.Warning);
#endif
         });

         services.AddMudServices();
         services.AddLocalization();

         // ==========================================
         // 2. INFRASTRUCTURE AND DATABASE
         // ==========================================
         services.AddScoped<IConnectionStorageService, LocalJsonConnectionStorage>();
         services.AddScoped<IServerDiscoveryService, SqlServerDiscoveryService>();
         services.AddScoped<IDbExplorerService, SqlServerExplorer>();

         // ==========================================
         // 3. SQL LOGIC AND TOOLS
         // ==========================================
         services.AddScoped<ISqlGeneratorService, SqlGeneratorService>();
         services.AddScoped<ISqlParserService, SqlParserService>();
         services.AddScoped<ISqlTemplateService, SqlTemplateService>();
         services.AddScoped<IVisualQueryOrchestratorService, VisualQueryOrchestratorService>();
         services.AddTransient<ISpWorkflowService, SpWorkflowService>();

         // ==========================================
         // 4. APP STATE, WORKSPACE COORDINATORS & UI HELPERS
         // ==========================================
         services.AddSingleton<WorkspaceStateService>(); // Shared singleton between WPF MainWindow and Blazor UI
         services.AddSingleton<IUserPreferencesService, UserPreferencesService>();

         services.AddScoped<WorkspaceLayoutService>();
         services.AddScoped<WorkspaceExecutionService>();
         services.AddScoped<WorkspaceQueryFlowService>();

         services.AddScoped<ILocalStorageService, BrowserLocalStorageService>();
         services.AddScoped<ICommandService, CommandService>();
         services.AddScoped<ICommandConfigService, CommandConfigService>();
         services.AddScoped<IStatusMessageService, StatusMessageService>();
         services.AddScoped<IDataGridService, DataGridService>();
         services.AddScoped<IDataExportService, DataExportService>();
         services.AddScoped<IFileDownloadService, FileDownloadService>();

         _serviceProvider = services.BuildServiceProvider();

         // Load JSON user preferences before initializing UI culture
         var prefService = _serviceProvider.GetRequiredService<IUserPreferencesService>();
         Task.Run(() => prefService.LoadAsync()).GetAwaiter().GetResult();

         ApplyApplicationCulture(prefService.Current.Language);

         Resources.Add("services", _serviceProvider);
      }

      private void SetWindowTitle()
      {
         var assembly = Assembly.GetExecutingAssembly();
         var version = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion
            ?? assembly.GetName().Version?.ToString(3)
            ?? "1.0.0";

         var baseTitle = string.IsNullOrWhiteSpace(Title) ? "DbManager Pro" : Title.Trim();
         Title = $"{baseTitle} v{version}";
      }

      private static void ApplyApplicationCulture(string? languageCode)
      {
         CultureInfo culture;
         try
         {
            culture = new CultureInfo(string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode);
         }
         catch (CultureNotFoundException)
         {
            culture = new CultureInfo("en");
         }

         CultureInfo.DefaultThreadCurrentCulture = culture;
         CultureInfo.DefaultThreadCurrentUICulture = culture;
         Thread.CurrentThread.CurrentCulture = culture;
         Thread.CurrentThread.CurrentUICulture = culture;
      }

      private async void Window_Closing(object sender, CancelEventArgs e)
      {
         if (_isClosing)
         {
            e.Cancel = true;
            return;
         }

         e.Cancel = true;
         _isClosing = true;

         try
         {
            var workspaceState = _serviceProvider?.GetService<WorkspaceStateService>();
            if (workspaceState != null)
            {
               await workspaceState.SaveWorkspaceAsync(true, "working");
            }
         }
         catch (Exception ex)
         {
            var logger = _serviceProvider?.GetService<ILogger<MainWindow>>();
            logger?.LogError(ex, "Error saving working workspace during application shutdown.");
         }
         finally
         {
            Closing -= Window_Closing;
            Close();
         }
      }

      private void MainWindow_Activated(object? sender, EventArgs e)
      {
         InvalidateVisual();
         InvalidateVisualTree(this);
      }

      private static void InvalidateVisualTree(DependencyObject parent)
      {
         int count = VisualTreeHelper.GetChildrenCount(parent);
         for (int i = 0; i < count; i++)
         {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is UIElement element)
            {
               element.InvalidateVisual();
            }
            InvalidateVisualTree(child);
         }
      }


      protected override void OnClosed(EventArgs e)
      {
         Activated -= MainWindow_Activated;
         base.OnClosed(e);
         _serviceProvider?.Dispose();
      }
   }
}