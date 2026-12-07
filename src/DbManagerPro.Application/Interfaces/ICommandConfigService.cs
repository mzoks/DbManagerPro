using System.Collections.Generic;
using System.Threading.Tasks;
using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines operations for loading, persisting, and customizing application command definitions
/// and their associated keyboard shortcuts.
/// </summary>
public interface ICommandConfigService
{
   // ==========================================
   // 1. PROPERTIES
   // ==========================================

   /// <summary>
   /// Gets the read-only collection of all registered application command definitions.
   /// </summary>
   IReadOnlyList<CommandDefinition> Commands { get; }

   // ==========================================
   // 2. PERSISTENCE OPERATIONS
   // ==========================================

   /// <summary>
   /// Loads command definitions and any user-customized keyboard shortcuts from storage.
   /// </summary>
   Task LoadCommandsAsync();

   /// <summary>
   /// Persists the current command shortcut configurations to storage.
   /// </summary>
   Task SaveCommandsAsync();

   // ==========================================
   // 3. SHORTCUT MANAGEMENT
   // ==========================================

   /// <summary>
   /// Assigns a custom keyboard shortcut to the specified command identifier.
   /// </summary>
   /// <param name="commandId">Unique identifier of the target command (e.g., <c>AppCommands.ExecuteQuery</c>).</param>
   /// <param name="newShortcut">Key combination string to bind to the command.</param>
   void UpdateCustomShortcut(string commandId, string newShortcut);

   /// <summary>
   /// Resets all customized keyboard shortcuts back to their built-in default bindings.
   /// </summary>
   void RestoreDefaults();
}