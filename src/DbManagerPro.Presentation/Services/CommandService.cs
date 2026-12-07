using System;
using DbManagerPro.Application.Interfaces;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// In-memory event bus service responsible for dispatching application-wide commands.
/// Decouples command triggers (such as keyboard shortcuts and toolbar buttons) from
/// target components (such as the workspace shell or SQL editor) that execute them.
/// </summary>
public class CommandService : ICommandService
{
   // ==========================================
   // 1. EVENTS
   // ==========================================

   /// <summary>
   /// Raised when a command execution is requested.
   /// UI components and handlers subscribe to this event to react to specific command identifiers.
   /// </summary>
   public event Action<string>? OnCommandRequested;

   // ==========================================
   // 2. PUBLIC METHODS (API)
   // ==========================================

   /// <summary>
   /// Dispatches a command to all active subscribers.
   /// </summary>
   /// <param name="commandName">Unique identifier or name of the command (e.g., <c>AppCommands.ExecuteQuery</c>).</param>
   public void RequestCommand(string commandName)
   {
      if (string.IsNullOrWhiteSpace(commandName))
         return;

      OnCommandRequested?.Invoke(commandName);
   }
}