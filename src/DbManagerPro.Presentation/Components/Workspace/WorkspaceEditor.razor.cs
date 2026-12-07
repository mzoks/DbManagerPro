using BlazorMonaco;
using BlazorMonaco.Editor;
using DbManagerPro.Application.Constants;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class WorkspaceEditor : ComponentBase, IDisposable
{
   // ==========================================
   // 1. INJECTED SERVICES
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ISqlParserService SqlParserService { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;
   [Inject] public ISqlGeneratorService SqlGenerator { get; set; } = default!;
   [Inject] public ICommandService CommandService { get; set; } = default!;
   [Inject] public IJSRuntime JS { get; set; } = default!;
   [Inject] public ILogger<WorkspaceEditor> Logger { get; set; } = default!;

   // ==========================================
   // 2. PARAMETERS & INTERNAL STATE
   // ==========================================

   [CascadingParameter(Name = "GlobalDarkMode")]
   public bool GlobalDarkMode { get; set; }

   [Parameter]
   public string? DraggedTableName { get; set; }

   [Parameter]
   public EventCallback OnTableDropped { get; set; }

   private StandaloneCodeEditor _editor = null!;
   private bool _isEditorReady;
   private bool _isDisposed;
   private bool _lastDarkModeState;
   private DatabaseSchemaCache? _lastLoadedSchema;

   // ==========================================
   // 3. LIFECYCLE & SUBSCRIPTIONS
   // ==========================================

   protected override void OnInitialized()
   {
      WorkspaceState.OnStateChanged += HandleWorkspaceStateChanged;
      WorkspaceState.OnExternalSqlChanged += HandleExternalSqlChanged;
      CommandService.OnCommandRequested += HandleCommandRequested;
   }

   protected override async Task OnAfterRenderAsync(bool firstRender)
   {
      if (_isDisposed) return;

      if (_isEditorReady && _lastDarkModeState != GlobalDarkMode)
      {
         _lastDarkModeState = GlobalDarkMode;
         try
         {
            await _editor.UpdateOptions(new EditorUpdateOptions { Theme = GlobalDarkMode ? "vs-dark" : "vs" });
         }
         catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
         {
            // Ignore during circuit disconnect
         }
      }
   }

   public void Dispose()
   {
      _isDisposed = true;
      WorkspaceState.OnStateChanged -= HandleWorkspaceStateChanged;
      WorkspaceState.OnExternalSqlChanged -= HandleExternalSqlChanged;
      CommandService.OnCommandRequested -= HandleCommandRequested;
   }

   // ==========================================
   // 4. MONACO INITIALIZATION & INTELLISENSE
   // ==========================================

   private StandaloneEditorConstructionOptions EditorConstructionOptions(StandaloneCodeEditor editor)
   {
      _lastDarkModeState = GlobalDarkMode;

      return new StandaloneEditorConstructionOptions
      {
         Language = "sql",
         Theme = GlobalDarkMode ? "vs-dark" : "vs",
         Value = WorkspaceState.SqlQuery,
         AutomaticLayout = true,
         Minimap = new EditorMinimapOptions { Enabled = false },
         ScrollBeyondLastLine = false,
         FontSize = 14
      };
   }

   private async Task OnEditorInitAsync()
   {
      if (_isDisposed) return;

      _isEditorReady = true;

      if (!string.IsNullOrEmpty(WorkspaceState.SqlQuery))
      {
         string current = await _editor.GetValue() ?? string.Empty;
         if (current != WorkspaceState.SqlQuery)
         {
            await _editor.SetValue(WorkspaceState.SqlQuery);
         }
         await ValidateEditorSyntaxAsync(WorkspaceState.SqlQuery);
      }

      await UpdateMonacoIntelliSenseAsync();
   }

   private async Task UpdateMonacoIntelliSenseAsync()
   {
      if (_isDisposed || !_isEditorReady || WorkspaceState.CurrentSchema?.Tables == null)
         return;

      _lastLoadedSchema = WorkspaceState.CurrentSchema;
      try
      {
         await JS.InvokeVoidAsync("monacoSqlIntelliSense.register", WorkspaceState.CurrentSchema.Tables);
      }
      catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
      {
         // Ignore during circuit disconnect
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Error registering Monaco SQL IntelliSense.");
      }
   }

   // ==========================================
   // 5. STATE & COMMAND EVENT HANDLERS
   // ==========================================

   private async void HandleWorkspaceStateChanged()
   {
      if (_isDisposed) return;

      try
      {
         if (_isEditorReady && WorkspaceState.CurrentSchema != _lastLoadedSchema)
         {
            await InvokeAsync(UpdateMonacoIntelliSenseAsync);
         }

         await InvokeAsync(StateHasChanged);
      }
      catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
      {
         // Ignore during circuit disconnect
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error handling workspace state change in SQL Editor.");
      }
   }

   private async void HandleExternalSqlChanged(string newSql)
   {
      if (_isDisposed || _editor == null || !_isEditorReady)
         return;

      try
      {
         await InvokeAsync(async () =>
         {
            if (_isDisposed) return;

            string current = await _editor.GetValue() ?? string.Empty;
            if (current != newSql)
            {
               await _editor.SetValue(newSql);
            }
         });
      }
      catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
      {
         // Ignore during circuit disconnect
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error applying external SQL update to Monaco editor.");
      }
   }

   private async void HandleCommandRequested(string commandName)
   {
      if (_isDisposed) return;

      try
      {
         switch (commandName)
         {
            case AppCommands.FormatCode:
               await InvokeAsync(FormatSqlAsync);
               break;
            case AppCommands.QualifyColumns:
               await InvokeAsync(QualifySqlAsync);
               break;
            case AppCommands.NewQuery:
               await InvokeAsync(ClearEditorAsync);
               break;
         }
      }
      catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
      {
         // Ignore during circuit disconnect
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error executing editor command {Command}.", commandName);
      }
   }

   // ==========================================
   // 6. EDITOR CONTENT & SYNTAX VALIDATION
   // ==========================================

   private async Task OnEditorContentChanged()
   {
      if (_isDisposed || _editor == null || !_isEditorReady)
         return;

      try
      {
         var val = await _editor.GetValue();
         if (val != null)
         {
            // fromEditor: true prevents re-triggering SetValue via OnExternalSqlChanged
            WorkspaceState.SetSqlQuery(val, parseToAst: false, fromEditor: true);
            await ValidateEditorSyntaxAsync(val);
         }
      }
      catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
      {
         // Ignore during circuit disconnect
      }
   }

   private async Task ValidateEditorSyntaxAsync(string sql)
   {
      if (_isDisposed || _editor == null || !_isEditorReady)
         return;

      try
      {
         var errors = SqlParserService.ValidateSyntax(sql);
         var model = await _editor.GetModel();
         var markers = errors.Select(e => new MarkerData
         {
            Severity = MarkerSeverity.Error,
            Message = e.Message,
            StartLineNumber = e.Line,
            StartColumn = e.Column,
            EndLineNumber = e.Line,
            EndColumn = e.Column + 2
         }).ToList();

         await BlazorMonaco.Editor.Global.SetModelMarkers(JS, model, "sql-editor", markers);
      }
      catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
      {
         // Ignore during circuit disconnect
      }
   }

   private async Task HandleDropAsync()
   {
      if (OnTableDropped.HasDelegate)
      {
         await OnTableDropped.InvokeAsync();
      }
   }

   // ==========================================
   // 7. SQL FORMATTING & UTILITY ACTIONS
   // ==========================================

   public async Task FormatSqlAsync()
   {
      if (_isDisposed || _editor == null || !_isEditorReady)
         return;

      try
      {
         string currentSql = await _editor.GetValue() ?? string.Empty;
         if (string.IsNullOrWhiteSpace(currentSql))
            return;

         string formattedSql = SqlGenerator.FormatSqlWithScriptDom(currentSql);
         await _editor.SetValue(formattedSql);
         WorkspaceState.SetSqlQuery(formattedSql, parseToAst: false, fromEditor: true);
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Error formatting SQL script.");
         StatusMessages.AddMessage($"Greška pri formatiranju SQL-a: {ex.Message}", StatusMessageType.Warning);
      }
   }

   public async Task QualifySqlAsync()
   {
      if (_isDisposed || _editor == null || !_isEditorReady)
         return;

      try
      {
         string currentSql = await _editor.GetValue() ?? string.Empty;
         if (string.IsNullOrWhiteSpace(currentSql))
         {
            StatusMessages.AddMessage(Loc["EditorIsEmpty"].Value, StatusMessageType.Warning);
            return;
         }

         string qualifiedSql = SqlGenerator.QualifyObjectNames(currentSql, WorkspaceState.CurrentSchema);
         if (qualifiedSql != currentSql)
         {
            await _editor.SetValue(qualifiedSql);
            WorkspaceState.SetSqlQuery(qualifiedSql, parseToAst: false, fromEditor: true);
            StatusMessages.AddMessage(Loc["ColumnsQualifiedSuccessfully"].Value, StatusMessageType.Success);
         }
         else
         {
            StatusMessages.AddMessage(Loc["NoChangesQualifiedOrSyntaxError"].Value, StatusMessageType.Info);
         }
      }
      catch (Exception ex)
      {
         Logger.LogWarning(ex, "Error qualifying SQL object names.");
         StatusMessages.AddMessage($"Greška pri kvalifikovanju kolona: {ex.Message}", StatusMessageType.Warning);
      }
   }

   public async Task ClearEditorAsync()
   {
      if (!_isDisposed && _editor != null && _isEditorReady)
      {
         await _editor.SetValue(string.Empty);
      }

      WorkspaceState.SetSqlQuery(string.Empty, parseToAst: false, fromEditor: true);
   }

   private string T(string key, string fallback)
   {
      var localized = Loc[key];
      return localized.ResourceNotFound ? fallback : localized.Value;
   }
}