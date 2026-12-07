using System;
using System.Collections.Generic;
using System.Linq;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Presentation.Services;

/// <summary>
/// In-memory service for managing application-wide status messages and notifications (Notification / Status Bar).
/// Maintains a bounded FIFO message history and notifies subscribed UI components when updates occur.
/// </summary>
public class StatusMessageService : IStatusMessageService
{
   // ==========================================
   // 1. FIELDS & CONFIGURATION
   // ==========================================

   private readonly List<AppStatusMessage> _messages = new();

   // Cap message history at 50 entries to prevent unbounded memory growth
   private const int MaxMessages = 50;

   // ==========================================
   // 2. PUBLIC PROPERTIES & EVENTS
   // ==========================================

   /// <summary>
   /// Gets a read-only view of the stored status message history.
   /// </summary>
   public IReadOnlyList<AppStatusMessage> History => _messages.AsReadOnly();

   /// <summary>
   /// Gets the most recently added status message, or <c>null</c> if the history is empty.
   /// </summary>
   public AppStatusMessage? LatestMessage => _messages.LastOrDefault();

   /// <summary>
   /// Raised when a new status message is added or the history is cleared.
   /// UI components subscribe to this event to trigger <c>StateHasChanged()</c>.
   /// </summary>
   public event Action? OnMessageAdded;

   // ==========================================
   // 3. PUBLIC METHODS (API)
   // ==========================================

   /// <summary>
   /// Appends a new status message to the history and notifies subscribers to refresh the UI.
   /// Automatically evicts the oldest entries when the maximum history capacity is exceeded.
   /// </summary>
   /// <param name="text">Message text to display.</param>
   /// <param name="type">Severity or category of the status message (defaults to <see cref="StatusMessageType.Info"/>).</param>
   public void AddMessage(string text, StatusMessageType type = StatusMessageType.Info)
   {
      if (string.IsNullOrWhiteSpace(text))
         return;

      var message = new AppStatusMessage
      {
         Text = text,
         Type = type,
         Timestamp = DateTime.Now
      };

      _messages.Add(message);

      // Maintain bounded FIFO queue capacity
      while (_messages.Count > MaxMessages)
      {
         _messages.RemoveAt(0);
      }

      OnMessageAdded?.Invoke();
   }

   /// <summary>
   /// Clears all stored status messages from the history and notifies subscribers to refresh the UI.
   /// </summary>
   public void ClearHistory()
   {
      if (_messages.Count == 0)
         return;

      _messages.Clear();
      OnMessageAdded?.Invoke();
   }
}