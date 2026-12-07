using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class SaveQueryDialog : ComponentBase
{
   // ==========================================
   // 1. CASCADING & COMPONENT PARAMETERS
   // ==========================================

   [CascadingParameter]
   private IMudDialogInstance MudDialog { get; set; } = default!;

   [Parameter]
   public string QueryName { get; set; } = string.Empty;

   [Parameter]
   public string QueryDescription { get; set; } = string.Empty;

   // ==========================================
   // 2. INTERNAL STATE & LIFECYCLE
   // ==========================================

   private string _queryName = string.Empty;
   private string _queryDescription = string.Empty;

   protected override void OnInitialized()
   {
      _queryName = QueryName;
      _queryDescription = QueryDescription;
   }

   // ==========================================
   // 3. DIALOG ACTION HANDLERS
   // ==========================================

   private void HandleKeyDown(KeyboardEventArgs e)
   {
      if (e.Key == "Enter" && !string.IsNullOrWhiteSpace(_queryName))
      {
         Submit();
      }
   }

   private void Submit()
   {
      if (string.IsNullOrWhiteSpace(_queryName))
         return;

      var result = (Name: _queryName.Trim(), Description: _queryDescription?.Trim() ?? string.Empty);
      MudDialog.Close(DialogResult.Ok(result));
   }

   private void Cancel()
   {
      MudDialog.Cancel();
   }
}