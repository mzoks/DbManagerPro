using System;
using System.Threading.Tasks;
using DbManagerPro.Domain.Entities;

namespace DbManagerPro.Application.Interfaces;

/// <summary>
/// Defines operations for loading, persisting, and observing user preferences,
/// saved workspaces, saved queries, and visual diagram layouts.
/// </summary>
public interface IUserPreferencesService
{
   // ==========================================
   // 1. PROPERTIES
   // ==========================================

   /// <summary>
   /// Gets the active in-memory <see cref="UserPreferences"/> instance.
   /// </summary>
   UserPreferences Current { get; }

   // ==========================================
   // 2. EVENTS
   // ==========================================

   /// <summary>
   /// Raised whenever user preferences are loaded or saved so subscribed UI components
   /// can react to configuration changes.
   /// </summary>
   event Action? OnPreferencesChanged;

   // ==========================================
   // 3. PERSISTENCE OPERATIONS
   // ==========================================

   /// <summary>
   /// Loads user preferences from the underlying storage provider into <see cref="Current"/>.
   /// </summary>
   Task LoadAsync();

   /// <summary>
   /// Persists the current <see cref="Current"/> preferences state to storage
   /// and raises <see cref="OnPreferencesChanged"/>.
   /// </summary>
   Task SaveAsync();
}