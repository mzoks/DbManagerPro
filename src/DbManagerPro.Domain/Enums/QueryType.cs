namespace DbManagerPro.Domain.Enums;

/// <summary>
/// Defines the primary type of SQL query being generated or parsed (DML operations).
/// Based on this type, the UI can adapt its layout (e.g., hiding JOIN options for INSERT queries).
/// </summary>
public enum QueryType
{
   /// <summary>
   /// Query for retrieving data (SELECT).
   /// </summary>
   Select = 0,

   /// <summary>
   /// Query for inserting new records (INSERT).
   /// </summary>
   Insert = 1,

   /// <summary>
   /// Query for modifying existing records (UPDATE).
   /// </summary>
   Update = 2,

   /// <summary>
   /// Query for removing records (DELETE).
   /// </summary>
   Delete = 3
}