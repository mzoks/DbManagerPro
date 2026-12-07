using System;
using System.Collections.Generic;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines application-wide notification and status logging operations for displaying
/// user feedback messages and maintaining a session activity log.
/// </summary>
public interface IStatusMessageService
{
   // ==========================================
   // 1. PROPERTIES
   // ==========================================

   /// <summary>
   /// Gets the read-only chronological collection of recorded status messages.
   /// </summary>
   IReadOnlyList<AppStatusMessage> History { get; }

   /// <summary>
   /// Gets the most recently added status message, or <c>null</c> if the history is empty.
   /// </summary>
   AppStatusMessage? LatestMessage { get; }

   // ==========================================
   // 2. EVENTS
   // ==========================================

   /// <summary>
   /// Raised whenever a new status message is recorded so subscribed UI components
   /// (such as status bars and message consoles) can update.
   /// </summary>
   event Action? OnMessageAdded;

   // ==========================================
   // 3. METHODS
   // ==========================================

   /// <summary>
   /// Records a new status message with the specified severity level and notifies subscribed listeners.
   /// </summary>
   /// <param name="text">Human-readable status or diagnostic message text.</param>
   /// <param name="type">Severity classification of the message (defaults to <see cref="StatusMessageType.Info"/>).</param>
   void AddMessage(string text, StatusMessageType type = StatusMessageType.Info);

   /// <summary>
   /// Clears all recorded status messages from the current session history.
   /// </summary>
   void ClearHistory();
}