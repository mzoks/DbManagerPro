using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Models;

/// <summary>
/// Encapsulates SQL code formatting preferences, combining custom post-processing rules
/// with native Microsoft ScriptDom generator options.
/// </summary>
public class AppSqlFormattingPreferences
{
   // ==========================================
   // 1. CUSTOM FORMATTING OPTIONS
   // ==========================================

   /// <summary>
   /// Gets or sets a value indicating whether the <c>ON</c> predicate of a <c>JOIN</c> clause
   /// should be placed on a new indented line (custom post-processing rule not natively provided by ScriptDom).
   /// </summary>
   public bool BreakJoinOnClause { get; set; } = false;

   // ==========================================
   // 2. SCRIPTDOM GENERATOR OPTIONS
   // ==========================================

   /// <summary>
   /// Gets or sets the native Microsoft ScriptDom formatting options (indentation, keyword casing, clause alignment, etc.).
   /// </summary>
   public ScriptDomSettings ScriptDom { get; set; } = new();
}