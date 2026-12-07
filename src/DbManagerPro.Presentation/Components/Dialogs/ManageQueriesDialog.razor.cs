using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class ManageQueriesDialog : ComponentBase
{
   // ==========================================
   // 1. CASCADING & INJECTED DEPENDENCIES
   // ==========================================

   [CascadingParameter]
   protected IMudDialogInstance MudDialog { get; set; } = default!;

   [Inject]
   protected IUserPreferencesService PreferencesService { get; set; } = default!;

   [Inject]
   protected IDialogService DialogService { get; set; } = default!;

   [Inject]
   protected IStatusMessageService StatusMessages { get; set; } = default!;

   [Inject]
   protected ILogger<ManageQueriesDialog> Logger { get; set; } = default!;

   // ==========================================
   // 2. STATE VARIABLES
   // ==========================================

   protected List<SavedQueryConfig> Queries { get; set; } = new();
   private string _searchString = string.Empty;

   // ==========================================
   // 3. LIFECYCLE METHODS
   // ==========================================

   protected override void OnInitialized()
   {
      LoadQueries();
   }

   // ==========================================
   // 4. CORE BUSINESS LOGIC & FILTERING
   // ==========================================

   private void LoadQueries()
   {
      var savedQueries = PreferencesService.Current.SavedQueries;

      Queries = savedQueries != null
          ? savedQueries.Values.OrderByDescending(q => q.LastModified).ToList()
          : new List<SavedQueryConfig>();
   }

   protected bool FilterQueries(SavedQueryConfig query)
   {
      if (string.IsNullOrWhiteSpace(_searchString))
         return true;

      return (!string.IsNullOrWhiteSpace(query.Name) &&
              query.Name.Contains(_searchString, StringComparison.OrdinalIgnoreCase))
          || (!string.IsNullOrWhiteSpace(query.Description) &&
              query.Description.Contains(_searchString, StringComparison.OrdinalIgnoreCase));
   }

   // ==========================================
   // 5. DIALOG ACTION HANDLERS
   // ==========================================

   protected void SelectQuery(SavedQueryConfig query)
   {
      MudDialog.Close(DialogResult.Ok(query));
   }

   protected async Task DeleteQueryAsync(SavedQueryConfig query)
   {
      bool confirmed = await DialogService.ShowMessageBoxAsync(
          Loc["DeleteConfirmation"].Value,
          Loc["DeleteQueryConfirmMsg", query.Name].Value,
          yesText: Loc["Delete"].Value,
          cancelText: Loc["Cancel"].Value) ?? false;

      if (!confirmed)
         return;

      try
      {
         var savedQueries = PreferencesService.Current.SavedQueries;
         if (savedQueries != null && savedQueries.Remove(query.Id))
         {
            await PreferencesService.SaveAsync();
            StatusMessages.AddMessage(Loc["QueryDeletedSuccess"].Value, StatusMessageType.Success);
            LoadQueries();
         }
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error deleting saved query {QueryId}.", query.Id);
         StatusMessages.AddMessage($"Greška pri brisanju upita: {ex.Message}", StatusMessageType.Error);
      }
   }

   protected void Close()
   {
      MudDialog.Cancel();
   }
}