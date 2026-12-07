using System;
using DbManagerPro.Domain.Enums;

namespace DbManagerPro.Domain.Entities;

/// <summary>
/// Domain entity representing an application status message.
/// Used to notify the user about operation outcomes, errors, or warnings (status bar or toast notifications).
/// </summary>
public class AppStatusMessage
{
   // ==========================================
   // 1. MESSAGE DATA
   // ==========================================

   /// <summary>
   /// Status message text displayed to the user.
   /// </summary>
   public string Text { get; set; } = string.Empty;

   /// <summary>
   /// Message type (Info, Success, Warning, Error) that determines its visual representation (e.g., icon color).
   /// </summary>
   public StatusMessageType Type { get; set; }

   /// <summary>
   /// Exact timestamp when the status message was generated.
   /// </summary>
   public DateTime Timestamp { get; set; } = DateTime.Now;
}