using DbManagerPro.Domain.Entities;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class CreateTableConfirmationDialog : ComponentBase
{
   // ==========================================
   // 1. CASCADING & COMPONENT PARAMETERS
   // ==========================================

   [CascadingParameter]
   private IMudDialogInstance MudDialog { get; set; } = null!;

   [Parameter]
   public MissingSchemaProposal? Proposal { get; set; }

   // ==========================================
   // 2. DIALOG ACTION HANDLERS
   // ==========================================

   private void Submit()
   {
      MudDialog.Close(DialogResult.Ok(true));
   }

   private void Cancel()
   {
      MudDialog.Cancel();
   }
}