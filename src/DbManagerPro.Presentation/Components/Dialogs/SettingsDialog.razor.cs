using System.Text.Json;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace DbManagerPro.Presentation.Components.Dialogs;

public partial class SettingsDialog : ComponentBase
{
   // ==========================================
   // 1. INJECTIONS AND PARAMETERS
   // ==========================================

   [CascadingParameter]
   public IMudDialogInstance MudDialog { get; set; } = default!;

   [Inject]
   public IUserPreferencesService PreferencesService { get; set; } = default!;

   [Inject]
   public ICommandConfigService CommandConfig { get; set; } = default!;

   [Inject]
   public IStatusMessageService StatusMessages { get; set; } = default!;

   [Inject]
   public ILogger<SettingsDialog> Logger { get; set; } = default!;

   // ==========================================
   // 2. STATE VARIABLES
   // ==========================================

   private string _activeTab = "SqlFormatting";
   private ScriptDomSettings _formatting = new();
   private bool _isDarkMode;

   // Keyboard Shortcuts Editor State
   private string? _editingCommandId;
   private string _tempShortcut = string.Empty;
   private bool _hasDuplicate;
   private string _duplicateMessage = string.Empty;

   private Dictionary<string, string> _originalShortcuts = new();
   private TableGroupDefinition<CommandDefinition> _groupDefinition = new();

   // ==========================================
   // 3. LIFECYCLE METHODS
   // ==========================================

   protected override void OnInitialized()
   {
      _isDarkMode = PreferencesService.Current.IsDarkMode;

      _groupDefinition = new TableGroupDefinition<CommandDefinition>
      {
         GroupName = Loc["Category"].Value,
         Indentation = false,
         Expandable = false,
         Selector = e => e.Category
      };

      // Clone SQL formatting settings to avoid mutating global state before Save
      var currentSqlSettings = PreferencesService.Current.SqlFormatting;
      var json = JsonSerializer.Serialize(currentSqlSettings);
      _formatting = JsonSerializer.Deserialize<ScriptDomSettings>(json) ?? new ScriptDomSettings();

      // Snapshot shortcuts so Cancel reverts any in-memory edits
      _originalShortcuts = CommandConfig.Commands
          .ToDictionary(c => c.Id, c => c.CustomShortcut ?? string.Empty);
   }

   // ==========================================
   // 4. UI TAB NAVIGATION
   // ==========================================

   private void SetTab(string tab)
   {
      CancelEdit();
      _activeTab = tab;
   }

   // ==========================================
   // 5. KEYBOARD SHORTCUTS LOGIC
   // ==========================================

   private void StartEdit(CommandDefinition cmd)
   {
      _editingCommandId = cmd.Id;
      _tempShortcut = cmd.CustomShortcut;
      ValidateShortcut();
   }

   private void CancelEdit()
   {
      _editingCommandId = null;
      _tempShortcut = string.Empty;
      _hasDuplicate = false;
      _duplicateMessage = string.Empty;
   }

   private void HandleKeyDown(KeyboardEventArgs e)
   {
      if (e.Key is "Control" or "Shift" or "Alt" or "Meta")
         return;

      if (e.Key == "Escape")
      {
         CancelEdit();
         return;
      }

      if (e.Key == "Enter" && !e.CtrlKey && !e.AltKey && !e.ShiftKey)
      {
         if (!_hasDuplicate)
         {
            SaveEdit();
         }
         return;
      }

      if (e.Key is "Backspace" or "Delete")
      {
         _tempShortcut = string.Empty;
         ValidateShortcut();
         return;
      }

      var keys = new List<string>();

      if (e.CtrlKey) keys.Add("Ctrl");
      if (e.AltKey) keys.Add("Alt");
      if (e.ShiftKey) keys.Add("Shift");

      string mainKey = e.Key;
      if (mainKey == " ")
         mainKey = "Space";
      else if (mainKey.Length == 1)
         mainKey = mainKey.ToUpperInvariant();

      keys.Add(mainKey);

      _tempShortcut = string.Join("+", keys);
      ValidateShortcut();
   }

   private void ValidateShortcut()
   {
      _hasDuplicate = false;
      _duplicateMessage = string.Empty;

      if (string.IsNullOrWhiteSpace(_tempShortcut))
         return;

      var duplicate = CommandConfig.Commands.FirstOrDefault(c =>
          c.Id != _editingCommandId &&
          c.ActiveShortcut.Equals(_tempShortcut, StringComparison.OrdinalIgnoreCase));

      if (duplicate != null)
      {
         _hasDuplicate = true;
         var localizedName = Loc[duplicate.DisplayName];
         var displayName = localizedName.ResourceNotFound ? duplicate.DisplayName : localizedName.Value;
         _duplicateMessage = string.Format(Loc["ShortcutTakenBy"].Value, displayName);
      }
   }

   private void SaveEdit()
   {
      if (_editingCommandId != null && !_hasDuplicate)
      {
         CommandConfig.UpdateCustomShortcut(_editingCommandId, _tempShortcut);
      }
      CancelEdit();
   }

   private void ClearCustomShortcut(string commandId)
   {
      CommandConfig.UpdateCustomShortcut(commandId, string.Empty);
   }

   private void ResetToDefaults()
   {
      CancelEdit();
      CommandConfig.RestoreDefaults();
   }

   // ==========================================
   // 6. DIALOG ACTIONS (SAVE / CANCEL)
   // ==========================================

   private async Task SaveSettingsAsync()
   {
      try
      {
         PreferencesService.Current.IsDarkMode = _isDarkMode;
         PreferencesService.Current.SqlFormatting = _formatting;

         await PreferencesService.SaveAsync();
         await CommandConfig.SaveCommandsAsync();

         StatusMessages.AddMessage(Loc["SettingsSavedSuccessfully"].Value, StatusMessageType.Success);
         MudDialog.Close(DialogResult.Ok(true));
      }
      catch (Exception ex)
      {
         Logger.LogError(ex, "Error saving application settings.");
         StatusMessages.AddMessage($"Greška pri čuvanju postavki: {ex.Message}", StatusMessageType.Error);
      }
   }

   private void Cancel()
   {
      foreach (var kvp in _originalShortcuts)
      {
         CommandConfig.UpdateCustomShortcut(kvp.Key, kvp.Value);
      }

      MudDialog.Cancel();
   }
}