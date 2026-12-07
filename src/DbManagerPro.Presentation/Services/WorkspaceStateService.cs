using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Entities.QueryBuilder;
using DbManagerPro.Domain.Exceptions;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// Central state container for the workspace, managing active database connections,
/// schema cache, current SQL query text, AST query definition, execution results,
/// pending inline grid edits, and UI loading states.
/// </summary>
public class WorkspaceStateService
{
   // ==========================================
   // 1. DEPENDENCIES
   // ==========================================

   private readonly IDbExplorerService _dbExplorer;
   private readonly IConnectionStorageService _storage;
   private readonly IUserPreferencesService _preferencesService;
   private readonly ISqlParserService _sqlParserService;

   private bool _isVqeEnabled = true;

   // ==========================================
   // 2. EVENTS
   // ==========================================

   /// <summary>
   /// Raised whenever workspace state changes so subscribed UI components can re-render.
   /// </summary>
   public event Action? OnStateChanged;

   /// <summary>
   /// Raised when the SQL query is updated programmatically outside the text editor
   /// (e.g., from the visual query designer or workspace load), allowing the editor to sync its content.
   /// </summary>
   public event Action<string>? OnExternalSqlChanged;

   // ==========================================
   // 3. STATE PROPERTIES
   // ==========================================

   // --- Basic State (Connections & Schema) ---

   /// <summary>
   /// Gets the list of configured database connections available in the workspace.
   /// </summary>
   public List<DatabaseConnection> Connections { get; private set; } = new();

   /// <summary>
   /// Gets the currently selected database connection, or <c>null</c> if none is active.
   /// </summary>
   public DatabaseConnection? ActiveConnection { get; private set; }

   /// <summary>
   /// Gets the cached metadata schema (tables, views, columns, keys) for the active connection.
   /// </summary>
   public DatabaseSchemaCache? CurrentSchema { get; private set; }

   // --- Editor / Designer State ---

   /// <summary>
   /// Gets or sets a value indicating whether the bidirectional Visual Query Editor (VQE) is enabled.
   /// When <c>false</c>, the workspace operates in Raw SQL mode without AST parsing or overwriting query text.
   /// </summary>
   public bool IsVqeEnabled
   {
      get => _isVqeEnabled;
      set
      {
         if (_isVqeEnabled != value)
         {
            _isVqeEnabled = value;
            NotifyStateChanged();
         }
      }
   }

   /// <summary>
   /// Gets the current SQL text in the workspace editor.
   /// </summary>
   public string SqlQuery { get; private set; } = string.Empty;

   /// <summary>
   /// Gets or sets the parsed Abstract Syntax Tree (AST) representation of the active query.
   /// </summary>
   public QueryDefinition CurrentQueryDefinition { get; set; } = new();

   // --- Execution State (Grid & Results) ---

   /// <summary>
   /// Gets the result set from the most recently executed query.
   /// </summary>
   public QueryExecutionResult? CurrentQueryResult { get; private set; }

   /// <summary>
   /// Gets the list of uncommitted cell modifications made in the inline results grid.
   /// </summary>
   public List<CellChangeRecord> PendingChanges { get; private set; } = new();

   /// <summary>
   /// Gets the human-readable status message describing the latest execution or grid operation.
   /// </summary>
   public string ExecutionStatus { get; private set; } = string.Empty;

   /// <summary>
   /// Gets the execution duration of the last query in milliseconds.
   /// </summary>
   public long ExecutionTimeMs { get; private set; } = 0;

   // --- UI State ---

   /// <summary>
   /// Gets a value indicating whether a background schema or workspace load operation is in progress.
   /// </summary>
   public bool IsLoading { get; private set; }

   // ==========================================
   // 4. CONSTRUCTOR
   // ==========================================

   /// <summary>
   /// Initializes a new instance of the <see cref="WorkspaceStateService"/> class.
   /// </summary>
   public WorkspaceStateService(
      IDbExplorerService dbExplorer,
      IConnectionStorageService storage,
      IUserPreferencesService preferencesService,
      ISqlParserService sqlParserService)
   {
      _dbExplorer = dbExplorer ?? throw new ArgumentNullException(nameof(dbExplorer));
      _storage = storage ?? throw new ArgumentNullException(nameof(storage));
      _preferencesService = preferencesService ?? throw new ArgumentNullException(nameof(preferencesService));
      _sqlParserService = sqlParserService ?? throw new ArgumentNullException(nameof(sqlParserService));
   }

   // ==========================================
   // 5. INITIALIZATION & WORKSPACE PERSISTENCE
   // ==========================================

   /// <summary>
   /// Loads user preferences, retrieves saved connections, and restores the last auto-saved workspace.
   /// </summary>
   public async Task InitializeAsync()
   {
      await _preferencesService.LoadAsync();
      var connections = await _storage.GetAllConnectionsAsync();
      Connections = connections?.ToList() ?? new List<DatabaseConnection>();
      await LoadWorkspaceAsync(true);
   }

   /// <summary>
   /// Sets the active database connection, loads its full metadata schema, and optionally auto-saves the workspace.
   /// </summary>
   /// <param name="connectionId">Unique identifier of the target connection.</param>
   /// <param name="skipAutoSave">If <c>true</c>, skips persisting the workspace configuration after connecting.</param>
   public async Task SelectConnectionAsync(Guid connectionId, bool skipAutoSave = false)
   {
      var targetConnection = Connections.FirstOrDefault(c => c.Id == connectionId);
      if (targetConnection == null) return;

      ActiveConnection = targetConnection;
      CurrentSchema = null;
      IsLoading = true;
      NotifyStateChanged();

      try
      {
         CurrentSchema = await _dbExplorer.GetFullSchemaAsync(ActiveConnection.ConnectionString);

         if (!skipAutoSave)
            await SaveWorkspaceAsync(true, "working");
      }
      finally
      {
         IsLoading = false;
         NotifyStateChanged();
      }
   }

   /// <summary>
   /// Restores either the auto-saved or manually saved workspace configuration (SQL query, VQE mode, and connection).
   /// </summary>
   /// <param name="isAutoLoad">If <c>true</c>, loads <c>AutoWorkspace</c>; otherwise loads <c>ManualWorkspace</c>.</param>
   public async Task LoadWorkspaceAsync(bool isAutoLoad)
   {
      IsLoading = true;
      NotifyStateChanged();

      try
      {
         var prefs = _preferencesService.Current;
         var savedWorkspace = isAutoLoad ? prefs.AutoWorkspace : prefs.ManualWorkspace;

         if (savedWorkspace != null)
         {
            _isVqeEnabled = savedWorkspace.IsVqeEnabled;
            SetSqlQuery(savedWorkspace.LastUsedQuery ?? string.Empty, parseToAst: _isVqeEnabled, skipNotify: true);

            if (savedWorkspace.LastUsedConnectionId.HasValue)
            {
               await SelectConnectionAsync(savedWorkspace.LastUsedConnectionId.Value, skipAutoSave: true);
            }
         }
      }
      finally
      {
         IsLoading = false;
         NotifyStateChanged();
      }
   }

   /// <summary>
   /// Persists the current connection, VQE mode, and SQL query into user preferences as either an auto-saved or named manual workspace.
   /// </summary>
   /// <param name="isAutoSave">If <c>true</c>, saves to <c>AutoWorkspace</c>; otherwise saves to <c>ManualWorkspace</c>.</param>
   /// <param name="workspaceName">Display label for the saved workspace snapshot.</param>
   public async Task SaveWorkspaceAsync(bool isAutoSave, string workspaceName)
   {
      var config = new WorkspaceConfig
      {
         WorkspaceName = workspaceName,
         LastUsedConnectionId = ActiveConnection?.Id,
         LastUsedQuery = SqlQuery,
         IsVqeEnabled = IsVqeEnabled,
         LastSaved = DateTime.Now
      };

      if (isAutoSave)
         _preferencesService.Current.AutoWorkspace = config;
      else
         _preferencesService.Current.ManualWorkspace = config;

      await _preferencesService.SaveAsync();
   }

   // ==========================================
   // 6. STATE MANAGEMENT METHODS (MUTATORS)
   // ==========================================

   /// <summary>
   /// Updates the active SQL query text, optionally parses it into <see cref="CurrentQueryDefinition"/>
   /// when VQE mode is enabled, and notifies external listeners and UI components.
   /// </summary>
   /// <param name="newQuery">The updated SQL query string.</param>
   /// <param name="parseToAst">If <c>true</c> and <see cref="IsVqeEnabled"/> is <c>true</c>, parses <paramref name="newQuery"/> into the AST model.</param>
   /// <param name="skipNotify">If <c>true</c>, suppresses raising <see cref="OnStateChanged"/>.</param>
   /// <param name="fromEditor">If <c>true</c>, indicates the change originated from the text editor and suppresses <see cref="OnExternalSqlChanged"/>.</param>
   public void SetSqlQuery(string newQuery, bool parseToAst = false, bool skipNotify = false, bool fromEditor = false)
   {
      SqlQuery = newQuery ?? string.Empty;

      if (parseToAst && _isVqeEnabled)
      {
         try
         {
            CurrentQueryDefinition = string.IsNullOrWhiteSpace(SqlQuery)
               ? new QueryDefinition()
               : _sqlParserService.ParseToAst(SqlQuery);
         }
         catch (AppException)
         {
            // Fallback to an empty query definition if syntax parsing fails during startup/load
            // to prevent application crash due to syntax errors in saved queries.
            CurrentQueryDefinition = new QueryDefinition();
         }
      }

      if (!fromEditor)
      {
         OnExternalSqlChanged?.Invoke(SqlQuery);
      }

      if (!skipNotify)
         NotifyStateChanged();
   }

   /// <summary>
   /// Stores the latest query execution result, resets pending inline grid edits, and notifies the UI.
   /// </summary>
   public void SetExecutionResult(QueryExecutionResult result, string status, long timeMs)
   {
      CurrentQueryResult = result;
      ExecutionStatus = status;
      ExecutionTimeMs = timeMs;
      PendingChanges.Clear(); // Always clear stale edits on a new query execution
      NotifyStateChanged();
   }

   /// <summary>
   /// Updates the workspace status message and notifies subscribed UI components.
   /// </summary>
   public void SetExecutionStatus(string status)
   {
      ExecutionStatus = status;
      NotifyStateChanged();
   }

   /// <summary>
   /// Records a pending inline cell edit and notifies subscribed UI components.
   /// </summary>
   public void AddPendingChange(CellChangeRecord change)
   {
      ArgumentNullException.ThrowIfNull(change);

      PendingChanges.Add(change);
      NotifyStateChanged();
   }

   /// <summary>
   /// Clears all tracked pending inline cell edits and notifies subscribed UI components.
   /// </summary>
   public void ClearPendingChanges()
   {
      PendingChanges.Clear();
      NotifyStateChanged();
   }

   /// <summary>
   /// Allows UI components (e.g., Column Designer) to manually trigger a state refresh
   /// after in-place mutations on nested objects (such as <c>QueryDefinition.SelectColumns</c>).
   /// </summary>
   public void RefreshState()
   {
      NotifyStateChanged();
   }

   // ==========================================
   // 7. PRIVATE HELPERS
   // ==========================================

   private void NotifyStateChanged() => OnStateChanged?.Invoke();
}