using System;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines an in-memory command bus contract for dispatching application-wide commands
/// between UI triggers (toolbars, menus, keyboard shortcuts) and workspace handlers.
/// </summary>
public interface ICommandService
{
   // ==========================================
   // 1. EVENTS
   // ==========================================

   /// <summary>
   /// Raised when a component requests execution of a specific command.
   /// Workspace shells and editors subscribe to this event to handle command execution.
   /// </summary>
   event Action<string>? OnCommandRequested;

   // ==========================================
   // 2. METHODS
   // ==========================================

   /// <summary>
   /// Dispatches a command request to all subscribed listeners.
   /// </summary>
   /// <param name="commandName">Unique command identifier (e.g., from <c>AppCommands</c>).</param>
   void RequestCommand(string commandName);
}