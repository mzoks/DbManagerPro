namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the environment type to which a database belongs.
/// Used for visual warnings in the UI and applying safety rules during query execution.
/// </summary>
public enum DatabaseEnvironment
{
   /// <summary>
   /// Local database on the developer's machine (lowest risk level).
   /// </summary>
   Local = 0,

   /// <summary>
   /// Shared development environment on a server used for day-to-day team work.
   /// </summary>
   Development = 1,

   /// <summary>
   /// Testing environment where the QA team and automated tests verify functionality.
   /// </summary>
   Testing = 2,

   /// <summary>
   /// Staging (pre-production) environment that mirrors the production setup.
   /// </summary>
   Staging = 3,

   /// <summary>
   /// Production environment containing live user data.
   /// Requires the highest level of caution, additional confirmations, and safety restrictions.
   /// </summary>
   Production = 4
}