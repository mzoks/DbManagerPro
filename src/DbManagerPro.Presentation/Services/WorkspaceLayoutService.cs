using System;
using System.Globalization;
using System.Threading.Tasks;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Models;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// Manages IDE workspace panel visibility, dimensions, splitter pointer resizing,
/// properties panel selection, and LocalStorage persistence.
/// </summary>
public sealed class WorkspaceLayoutService
{
   // ==========================================
   // 1. CONSTANTS & DEPENDENCIES
   // ==========================================

   private const string LayoutStorageKey = "workspace_layout";

   private const double MinTopHeight = 150;
   private const double MaxTopHeight = 650;
   private const double MinLeftWidth = 200;
   private const double MaxLeftWidth = 800;
   private const double MinRightWidth = 150;
   private const double MaxRightWidth = 600;

   private readonly ILocalStorageService? _localStorage;
   private readonly ILogger<WorkspaceLayoutService> _logger;

   private string _activeResizer = string.Empty;
   private double _startX;
   private double _startY;
   private double _startWidth;
   private double _startHeight;

   // ==========================================
   // 2. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="WorkspaceLayoutService"/> class.
   /// </summary>
   public WorkspaceLayoutService(
      ILogger<WorkspaceLayoutService> logger,
      ILocalStorageService? localStorage = null)
   {
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
      _localStorage = localStorage;
   }

   // ==========================================
   // 3. PUBLIC PROPERTIES
   // ==========================================

   /// <summary>
   /// Gets the current panel dimensions, visibility flags, and maximized states.
   /// </summary>
   public WorkspaceLayoutState State { get; private set; } = new();

   /// <summary>
   /// Gets or sets the active detail level for rendering tables in the Visual Query Editor (VQE).
   /// </summary>
   public TableViewMode CurrentViewMode { get; set; } = TableViewMode.Full;

   /// <summary>
   /// Gets the currently inspected object displayed in the right-hand Properties panel.
   /// </summary>
   public object? SelectedPropertiesObject { get; private set; }

   /// <summary>
   /// Gets a value indicating whether the left Object Explorer sidebar is open.
   /// </summary>
   public bool IsExplorerOpen => State.IsLeftOpen;

   /// <summary>
   /// Gets a value indicating whether a splitter drag-resize operation is currently active.
   /// </summary>
   public bool IsResizing => !string.IsNullOrEmpty(_activeResizer);

   // ==========================================
   // 4. INITIALIZATION & PERSISTENCE
   // ==========================================

   /// <summary>
   /// Restores the saved workspace panel layout from browser LocalStorage if available.
   /// Resets transient maximized states so the workspace opens in standard split view.
   /// </summary>
   public async Task InitializeAsync()
   {
      if (_localStorage == null)
         return;

      try
      {
         State = await _localStorage.GetItemAsync<WorkspaceLayoutState>(LayoutStorageKey)
                 ?? new WorkspaceLayoutState();
         State.IsTopMaximized = false;
         State.IsBottomMaximized = false;
      }
      catch (Exception ex)
      {
         _logger.LogDebug(ex, "Could not load workspace layout from local storage.");
         State = new WorkspaceLayoutState();
      }
   }

   /// <summary>
   /// Persists the current workspace panel layout state to browser LocalStorage.
   /// </summary>
   public async Task SaveAsync()
   {
      if (_localStorage == null)
         return;

      try
      {
         await _localStorage.SetItemAsync(LayoutStorageKey, State);
      }
      catch (Exception ex)
      {
         _logger.LogDebug(ex, "Could not persist workspace layout state.");
      }
   }

   /// <summary>
   /// Resets panel dimensions and visibility to default values and clears any active Properties selection.
   /// </summary>
   public void Reset()
   {
      State = new WorkspaceLayoutState();
      SelectedPropertiesObject = null;
   }

   // ==========================================
   // 5. PANEL CSS CALCULATIONS
   // ==========================================

   /// <summary>
   /// Computes the inline CSS style string for the top editor/designer workspace panel.
   /// </summary>
   public string GetTopPanelStyle()
   {
      if (State.IsBottomMaximized)
         return "display: none;";

      if (State.IsTopMaximized || !State.IsBottomOpen)
         return "flex: 1; height: 100%; display: flex; flex-direction: column;";

      string height = State.TopHeight.ToString(CultureInfo.InvariantCulture);
      return $"flex: 0 0 {height}px !important; height: {height}px !important; min-height: {height}px !important; max-height: {height}px !important; display: flex; flex-direction: column;";
   }

   /// <summary>
   /// Computes the inline CSS style string for the bottom query results/messages panel.
   /// </summary>
   public string GetBottomPanelStyle()
   {
      if (State.IsBottomMaximized)
         return "flex: 1; height: 100%; display: flex; flex-direction: column;";

      if (State.IsTopMaximized)
         return "display: none;";

      return "flex: 1; display: flex; flex-direction: column;";
   }

   /// <summary>
   /// Computes the inline CSS style string for the left sidebar panel.
   /// </summary>
   public string GetLeftPanelStyle() =>
      $"width: {State.LeftWidth.ToString(CultureInfo.InvariantCulture)}px; flex-shrink: 0;";

   /// <summary>
   /// Computes the inline CSS style string for the right sidebar panel.
   /// </summary>
   public string GetRightPanelStyle() =>
      $"width: {State.RightWidth.ToString(CultureInfo.InvariantCulture)}px; flex-shrink: 0;";

   // ==========================================
   // 6. PANEL TOGGLES & SPLITTER GRIPS
   // ==========================================

   /// <summary>
   /// Toggles the visibility of the left Object Explorer sidebar and persists the updated layout.
   /// </summary>
   public async Task ToggleExplorerAsync()
   {
      State.IsLeftOpen = !State.IsLeftOpen;
      await SaveAsync();
   }

   /// <summary>
   /// Toggles the visibility of the specified workspace panel (<c>left</c>, <c>right</c>, <c>top</c>, or <c>bottom</c>)
   /// and persists the updated layout.
   /// </summary>
   public async Task TogglePanelAsync(string panel)
   {
      if (string.IsNullOrWhiteSpace(panel))
         return;

      switch (panel.Trim().ToLowerInvariant())
      {
         case "left":
            State.IsLeftOpen = !State.IsLeftOpen;
            break;
         case "right":
            State.IsRightOpen = !State.IsRightOpen;
            break;
         case "top":
            State.IsTopOpen = !State.IsTopOpen;
            break;
         case "bottom":
            State.IsBottomOpen = !State.IsBottomOpen;
            break;
         default:
            return;
      }

      await SaveAsync();
   }

   /// <summary>
   /// Toggles between normal split view and maximized top panel when double-clicking the horizontal splitter.
   /// </summary>
   public void HandleDividerDoubleClick()
   {
      if (State.IsTopMaximized || State.IsBottomMaximized)
      {
         State.IsTopMaximized = false;
         State.IsBottomMaximized = false;
      }
      else
      {
         State.IsTopMaximized = true;
      }
   }

   /// <summary>
   /// Restores split view if the top panel is maximized; otherwise maximizes the bottom panel.
   /// </summary>
   public void HandleGripUpClick()
   {
      if (State.IsTopMaximized)
      {
         State.IsTopMaximized = false;
      }
      else
      {
         State.IsBottomMaximized = true;
         State.IsTopMaximized = false;
      }
   }

   /// <summary>
   /// Restores split view if the bottom panel is maximized; otherwise maximizes the top panel.
   /// </summary>
   public void HandleGripDownClick()
   {
      if (State.IsBottomMaximized)
      {
         State.IsBottomMaximized = false;
      }
      else
      {
         State.IsTopMaximized = true;
         State.IsBottomMaximized = false;
      }
   }

   // ==========================================
   // 7. POINTER RESIZING
   // ==========================================

   /// <summary>
   /// Initiates a pointer-driven resize operation for the specified panel (<c>left</c>, <c>right</c>, or <c>top</c>).
   /// </summary>
   public void StartResize(PointerEventArgs e, string panel)
   {
      if (e == null || e.Button != 0 || string.IsNullOrWhiteSpace(panel))
         return;

      _activeResizer = panel.Trim().ToLowerInvariant();
      _startX = e.ClientX;
      _startY = e.ClientY;
      _startWidth = _activeResizer == "left" ? State.LeftWidth : State.RightWidth;
      _startHeight = State.TopHeight;
   }

   /// <summary>
   /// Updates the active panel's width or height as the pointer moves, clamped within safe UI bounds.
   /// </summary>
   public void HandlePointerMove(PointerEventArgs e)
   {
      if (string.IsNullOrEmpty(_activeResizer) || (e.ClientX == 0 && e.ClientY == 0))
         return;

      if (_activeResizer == "top")
      {
         State.TopHeight = Math.Round(Math.Clamp(_startHeight + (e.ClientY - _startY), MinTopHeight, MaxTopHeight), 0);
      }
      else if (_activeResizer == "left")
      {
         State.LeftWidth = Math.Round(Math.Clamp(_startWidth + (e.ClientX - _startX), MinLeftWidth, MaxLeftWidth), 0);
      }
      else if (_activeResizer == "right")
      {
         State.RightWidth = Math.Round(Math.Clamp(_startWidth - (e.ClientX - _startX), MinRightWidth, MaxRightWidth), 0);
      }
   }

   /// <summary>
   /// Completes the active pointer resize operation and persists the updated dimensions.
   /// </summary>
   /// <returns><c>true</c> if an active resize operation was finalized; otherwise <c>false</c>.</returns>
   public async Task<bool> EndResizeAsync()
   {
      if (string.IsNullOrEmpty(_activeResizer))
         return false;

      _activeResizer = string.Empty;
      await SaveAsync();
      return true;
   }

   // ==========================================
   // 8. PROPERTIES PANEL
   // ==========================================

   /// <summary>
   /// Sets the active object in the Properties inspector and automatically opens the right panel if closed.
   /// </summary>
   public async Task SelectPropertiesObjectAsync(object? obj)
   {
      SelectedPropertiesObject = obj;

      if (obj != null && !State.IsRightOpen)
      {
         State.IsRightOpen = true;
         await SaveAsync();
      }
   }

   /// <summary>
   /// Clears the inspected object, collapses the right Properties panel, and persists the layout.
   /// </summary>
   public async Task ClosePropertiesPanelAsync()
   {
      SelectedPropertiesObject = null;
      State.IsRightOpen = false;
      await SaveAsync();
   }
}