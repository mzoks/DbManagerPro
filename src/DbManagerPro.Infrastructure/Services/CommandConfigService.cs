using DbManagerPro.Application.Constants;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using System.Text.Json;

namespace DbManagerPro.Infrastructure.Services;

/// <summary>
/// Service responsible for managing user commands and keyboard shortcuts.
/// Saves settings in a local JSON file and supports restoring to factory defaults.
/// </summary>
public class CommandConfigService : ICommandConfigService
{
   // ==========================================
   // 1. STATE AND CONFIGURATION
   // ==========================================

   private readonly string _configFilePath = Path.Combine(AppContext.BaseDirectory, "commands_config.json");
   private List<CommandDefinition> _commands;

   public IReadOnlyList<CommandDefinition> Commands => _commands.AsReadOnly();


   // ==========================================
   // 2. INITIALIZATION
   // ==========================================

   public CommandConfigService()
   {
      // As soon as the service is created, it immediately gets the default commands!
      _commands = GetDefaultCommands();
   }


   // ==========================================
   // 3. IN-MEMORY COMMAND MANAGEMENT
   // ==========================================

   /// <summary>
   /// Restores all shortcuts to factory defaults (removes user modifications from memory).
   /// </summary>
   public void RestoreDefaults()
   {
      _commands = GetDefaultCommands();
   }

   /// <summary>
   /// Updates the user-defined shortcut for a specific command.
   /// </summary>
   public void UpdateCustomShortcut(string commandId, string newShortcut)
   {
      var cmd = _commands.Find(c => c.Id == commandId);
      if (cmd != null)
      {
         cmd.CustomShortcut = newShortcut;
      }
   }


   // ==========================================
   // 4. FILE OPERATIONS (Load and Save)
   // ==========================================

   public async Task LoadCommandsAsync()
   {
      if (File.Exists(_configFilePath))
      {
         try
         {
            string json = await File.ReadAllTextAsync(_configFilePath);
            var loaded = JsonSerializer.Deserialize<List<CommandDefinition>>(json);
            if (loaded != null)
            {
               _commands = loaded;

               // Append any new factory default commands added in newer versions
               var missingDefaults = GetDefaultCommands()
                  .Where(d => _commands.All(c => c.Id != d.Id))
                  .ToList();

               if (missingDefaults.Count > 0)
               {
                  _commands.AddRange(missingDefaults);
                  await SaveCommandsAsync();
               }

               return;
            }
         }
         catch (Exception)
         {
            // In case of a corrupted file, fallback to defaults
         }
      }

      // If the file does not exist or is corrupted, initialize defaults and create the file immediately
      _commands = GetDefaultCommands();
      await SaveCommandsAsync();
   }

   public async Task SaveCommandsAsync()
   {
      var options = new JsonSerializerOptions { WriteIndented = true };
      string json = JsonSerializer.Serialize(_commands, options);
      await File.WriteAllTextAsync(_configFilePath, json);
   }


   // ==========================================
   // 5. FACTORY DEFAULTS
   // ==========================================

   /// <summary>
   /// Central repository of default commands and shortcuts.
   /// If the JSON does not exist, the application will start with these settings.
   /// NOTE: DisplayName and Category now store Resource Keys, so the UI can localize them dynamically!
   /// </summary>
   private List<CommandDefinition> GetDefaultCommands()
   {
      return new List<CommandDefinition>
      {
         // --- 1. EXECUTION & CONNECTIONS ---
         new() { Id = AppCommands.ExecuteQuery, DisplayName = "Cmd_ExecuteQuery", Category = "CmdCat_Execution", DefaultShortcut = "F5", IconName = "PlayArrow" },
         new() { Id = AppCommands.ApplyChanges, DisplayName = "Cmd_ApplyChanges", Category = "CmdCat_Execution", DefaultShortcut = "Ctrl+Enter", IconName = "PublishedWithChanges" },
         new() { Id = AppCommands.CheckSyntax, DisplayName = "Cmd_CheckSyntax", Category = "CmdCat_Execution", DefaultShortcut = "Ctrl+Shift+B", IconName = "Spellcheck" },
         new() { Id = AppCommands.DiscardChanges, DisplayName = "Cmd_DiscardChanges", Category = "CmdCat_Execution", DefaultShortcut = "Escape", IconName = "Close" },
         new() { Id = AppCommands.RefreshExplorer, DisplayName = "Cmd_RefreshExplorer", Category = "CmdCat_Execution", DefaultShortcut = "", IconName = "Refresh" },
         new() { Id = AppCommands.OpenConnectionsDialog, DisplayName = "Cmd_OpenConnectionsDialog", Category = "CmdCat_Execution", DefaultShortcut = "", IconName = "AddLink" },

         // --- 2. EDITOR TOOLS ---
         new() { Id = AppCommands.FormatCode, DisplayName = "Cmd_FormatCode", Category = "CmdCat_Editor", DefaultShortcut = "Ctrl+K, Ctrl+D", IconName = "FormatPaint" },
         new() { Id = AppCommands.QualifyColumns, DisplayName = "Cmd_QualifyColumns", Category = "CmdCat_Editor", DefaultShortcut = "Ctrl+Q", IconName = "AutoFixHigh" },
         new() { Id = AppCommands.OpenSettings, DisplayName = "Cmd_OpenSettings", Category = "CmdCat_Editor", DefaultShortcut = "", IconName = "Settings" },

         // --- 3. FILE OPERATIONS & WORKSPACE ---
         new() { Id = AppCommands.NewQuery, DisplayName = "Cmd_NewQuery", Category = "CmdCat_Files", DefaultShortcut = "Ctrl+N", IconName = "InsertDriveFile" },
         new() { Id = AppCommands.SaveScript, DisplayName = "Cmd_SaveScript", Category = "CmdCat_Files", DefaultShortcut = "Ctrl+S", IconName = "Code" },
         new() { Id = AppCommands.SaveVqe, DisplayName = "Cmd_SaveVqe", Category = "CmdCat_Files", DefaultShortcut = "Ctrl+Shift+S", IconName = "DataObject" },
         new() { Id = AppCommands.ParseAst, DisplayName = "Cmd_ParseAst", Category = "CmdCat_Files", DefaultShortcut = "", IconName = "AutoFixHigh" },
         new() { Id = AppCommands.ToggleVqe, DisplayName = "Cmd_ToggleVqe", Category = "CmdCat_Files", DefaultShortcut = "Ctrl+Alt+V", IconName = "Schema" },
         new() { Id = AppCommands.ClearWorkspace, DisplayName = "Cmd_ClearWorkspace", Category = "CmdCat_Files", DefaultShortcut = "", IconName = "ClearAll" },
         new() { Id = AppCommands.RefreshWorkspace, DisplayName = "Cmd_RefreshWorkspace", Category = "CmdCat_Files", DefaultShortcut = "Ctrl+R", IconName = "Refresh" },

         // --- 4. DATA EXPORT ---
         new() { Id = AppCommands.ExportCsv, DisplayName = "Cmd_ExportCsv", Category = "CmdCat_Export", DefaultShortcut = "", IconName = "GridOn" },
         new() { Id = AppCommands.ExportJson, DisplayName = "Cmd_ExportJson", Category = "CmdCat_Export", DefaultShortcut = "", IconName = "DataObject" },
         new() { Id = AppCommands.ExportExcel, DisplayName = "Cmd_ExportExcel", Category = "CmdCat_Export", DefaultShortcut = "", IconName = "TableView" },

         // --- 5. DDL & DATABASE OBJECTS ---
         new() { Id = AppCommands.OpenTableDesigner, DisplayName = "Cmd_OpenTableDesigner", Category = "CmdCat_Database", DefaultShortcut = "Ctrl+T", IconName = "TableChart" },
         new() { Id = AppCommands.OpenViewDesigner, DisplayName = "Cmd_OpenViewDesigner", Category = "CmdCat_Database", DefaultShortcut = "", IconName = "Visibility" },
         new() { Id = AppCommands.OpenProcedureDesigner, DisplayName = "Cmd_OpenProcedureDesigner", Category = "CmdCat_Database", DefaultShortcut = "", IconName = "Code" },

         // --- 6. HELP & ABOUT ---
         new() { Id = AppCommands.OpenUserManual, DisplayName = "Cmd_OpenUserManual", Category = "CmdCat_Help", DefaultShortcut = "F1", IconName = "MenuBook" },
         new() { Id = AppCommands.ReportIssue, DisplayName = "Cmd_ReportIssue", Category = "CmdCat_Help", DefaultShortcut = "", IconName = "BugReport" },
         new() { Id = AppCommands.OpenAboutDialog, DisplayName = "Cmd_OpenAboutDialog", Category = "CmdCat_Help", DefaultShortcut = "", IconName = "Info" }
      };
   }
}