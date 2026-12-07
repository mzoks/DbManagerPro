using DbManagerPro.Application.Constants;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class ResultsGrid : ComponentBase, IDisposable
{
   // ==========================================
   // 1. DEPENDENCY INJECTION
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public ICommandService CommandService { get; set; } = default!;
   [Inject] public ILogger<ResultsGrid> Logger { get; set; } = default!;

   // ==========================================
   // 2. STATE VARIABLES & COMPUTED PROPERTIES
   // ==========================================

   private QueryExecutionResult? Result => WorkspaceState.CurrentQueryResult;
   private List<CellChangeRecord> PendingChanges => WorkspaceState.PendingChanges;

   private QueryExecutionResult? _lastResultReference;
   private bool _isFullscreen = false;

   // Inline Editing State
   private ElementReference _editInputRef;
   private bool _shouldFocusInput;
   private int? _editRowIndex;
   private string? _editColumnName;
   private string? _editValue;
   private object? _originalValue;

   // Column Resizing State
   private readonly Dictionary<string, double> _columnWidths = new();
   private string? _resizingColumn;
   private double _resizeStartX;
   private double _resizeStartWidth;

   private const double DefaultColumnWidth = 150.0;
   private const double MinColumnWidth = 40.0;

   // ==========================================
   // 3. LIFECYCLE & SUBSCRIPTIONS
   // ==========================================

   protected override void OnInitialized()
   {
      WorkspaceState.OnStateChanged += HandleWorkspaceStateChanged;
      CommandService.OnCommandRequested += HandleCommandRequested;
      SyncColumnWidths();
   }

   public void Dispose()
   {
      WorkspaceState.OnStateChanged -= HandleWorkspaceStateChanged;
      CommandService.OnCommandRequested -= HandleCommandRequested;
   }

   private async void HandleWorkspaceStateChanged()
   {
      try
      {
         if (!ReferenceEquals(_lastResultReference, Result))
         {
            _lastResultReference = Result;
            CancelEdit();
            SyncColumnWidths();
         }

         await InvokeAsync(StateHasChanged);
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error updating ResultsGrid on state change.");
      }
   }

   private async void HandleCommandRequested(string commandName)
   {
      try
      {
         if (commandName == AppCommands.DiscardChanges)
         {
            await InvokeAsync(() =>
            {
               DiscardChanges();
               StateHasChanged();
            });
         }
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error executing grid command {Command}.", commandName);
      }
   }

   private void SyncColumnWidths()
   {
      if (Result?.Columns == null) return;

      foreach (var col in Result.Columns)
      {
         if (!_columnWidths.ContainsKey(col.ColumnName))
         {
            _columnWidths[col.ColumnName] = DefaultColumnWidth;
         }
      }
   }

   protected override async Task OnAfterRenderAsync(bool firstRender)
   {
      if (_shouldFocusInput)
      {
         _shouldFocusInput = false;
         try
         {
            await _editInputRef.FocusAsync();
         }
         catch
         {
            // Ignore if input was already closed
         }
      }
   }


   // ==========================================
   // 4. COLUMN RESIZING LOGIC
   // ==========================================

   private double GetColumnWidth(string columnName)
   {
      return _columnWidths.TryGetValue(columnName, out double width) ? width : DefaultColumnWidth;
   }

   private void StartResize(PointerEventArgs e, string columnName)
   {
      if (e.Button != 0) return; // Left click only

      _resizingColumn = columnName;
      _resizeStartX = e.ClientX;
      _resizeStartWidth = GetColumnWidth(columnName);
   }

   private void HandlePointerMove(PointerEventArgs e)
   {
      if (_resizingColumn != null)
      {
         double newWidth = Math.Max(MinColumnWidth, _resizeStartWidth + (e.ClientX - _resizeStartX));
         _columnWidths[_resizingColumn] = newWidth;
      }
   }

   private void HandlePointerUp(PointerEventArgs e)
   {
      _resizingColumn = null;
   }

   // ==========================================
   // 5. INLINE EDITING & UI ACTIONS
   // ==========================================

   private void ToggleFullscreen() => _isFullscreen = !_isFullscreen;

   private void BeginEdit(int rowIndex, ResultColumnMetadata col, IDictionary<string, object?> row, bool isEditable)
   {
      if (!isEditable) return;

      _editRowIndex = rowIndex;
      _editColumnName = col.ColumnName;

      _originalValue = row.TryGetValue(col.ColumnName, out var val) ? val : null;
      _editValue = _originalValue?.ToString() ?? string.Empty;
      _shouldFocusInput = true;
   }

   private void CommitEdit(int rowIndex, ResultColumnMetadata col, IDictionary<string, object?> row)
   {
      if (_editRowIndex == null) return;

      if (_editValue == (_originalValue?.ToString() ?? string.Empty))
      {
         CancelEdit();
         return;
      }

      // Update local memory dictionary
      row[col.ColumnName] = _editValue;

      var change = new CellChangeRecord
      {
         RowIndex = rowIndex,
         ColumnName = col.ColumnName,
         BaseSchemaName = col.BaseSchemaName ?? string.Empty,
         BaseTableName = col.BaseTableName ?? string.Empty,
         BaseColumnName = col.BaseColumnName ?? string.Empty,
         OldValue = _originalValue,
         NewValue = _editValue
      };

      RecordCellChange(change);
      CancelEdit();
   }

   private void RecordCellChange(CellChangeRecord change)
   {
      var existing = WorkspaceState.PendingChanges
          .FirstOrDefault(c => c.RowIndex == change.RowIndex && c.ColumnName == change.ColumnName);

      if (existing != null)
      {
         // If reverted back to the original DB value, remove the pending change
         if ((change.NewValue?.ToString() ?? string.Empty) == (existing.OldValue?.ToString() ?? string.Empty))
         {
            WorkspaceState.PendingChanges.Remove(existing);
            WorkspaceState.RefreshState();
         }
         else
         {
            existing.NewValue = change.NewValue;
            WorkspaceState.RefreshState();
         }
      }
      else
      {
         WorkspaceState.AddPendingChange(change);
      }
   }

   private void DiscardChanges()
   {
      if (Result == null || !PendingChanges.Any())
         return;

      foreach (var change in PendingChanges)
      {
         var row = Result.Rows[change.RowIndex];
         row[change.ColumnName] = change.OldValue;
      }

      WorkspaceState.ClearPendingChanges();
      WorkspaceState.SetExecutionStatus("Sve nespašene izmjene su odbačene.");
   }

   private void HandleKeyDown(KeyboardEventArgs e, int rowIndex, ResultColumnMetadata col, IDictionary<string, object?> row)
   {
      if (e.Key == "Enter")
      {
         CommitEdit(rowIndex, col, row);
      }
      else if (e.Key == "Escape")
      {
         CancelEdit();
      }
   }

   private void CancelEdit()
   {
      _editRowIndex = null;
      _editColumnName = null;
      _editValue = null;
   }
}