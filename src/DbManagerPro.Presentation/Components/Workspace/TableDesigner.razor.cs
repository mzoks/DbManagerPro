using System.Text;
using DbManagerPro.Application.Interfaces;
using DbManagerPro.Domain.Entities;
using DbManagerPro.Domain.Enums;
using DbManagerPro.Presentation.Services;
using Microsoft.AspNetCore.Components;

namespace DbManagerPro.Presentation.Components.Workspace;

public partial class TableDesigner : ComponentBase
{
   // ==========================================
   // 1. INJECTED SERVICES & PARAMETERS
   // ==========================================

   [Inject] public WorkspaceStateService WorkspaceState { get; set; } = default!;
   [Inject] public IStatusMessageService StatusMessages { get; set; } = default!;

   [Parameter] public EventCallback<string> OnScriptGenerated { get; set; }
   [Parameter] public TableInfo? ExistingTable { get; set; }
   [Parameter] public EventCallback OnCancel { get; set; }

   // ==========================================
   // 2. STATE VARIABLES
   // ==========================================

   public TableDesignModel Design { get; set; } = new();

   private bool IsEditMode => ExistingTable != null;

   private readonly List<ColumnDesignModel> _originalColumns = new();
   private string? _loadedTableFullName;

   private static readonly string[] _sqlDataTypes =
   {
      "int", "bigint", "smallint", "tinyint", "bit",
      "decimal", "numeric", "money", "float",
      "date", "datetime", "datetime2",
      "varchar", "nvarchar", "char", "nchar",
      "uniqueidentifier", "varbinary"
   };

   // ==========================================
   // 3. LIFECYCLE METHODS
   // ==========================================

   protected override void OnParametersSet()
   {
      if (ExistingTable != null && _loadedTableFullName != ExistingTable.FullName)
      {
         LoadExistingTable(ExistingTable);
      }
      else if (ExistingTable == null && _loadedTableFullName != null)
      {
         ResetToNewTable();
      }
      else if (ExistingTable == null && Design.Columns.Count == 0)
      {
         ResetToNewTable();
      }
   }

   private void LoadExistingTable(TableInfo table)
   {
      _loadedTableFullName = table.FullName;
      Design.Columns.Clear();
      _originalColumns.Clear();

      var parts = table.FullName.Replace("[", "").Replace("]", "").Split('.');
      Design.Schema = parts.Length > 1 ? parts[0] : "dbo";
      Design.Name = parts.Length > 1 ? parts[1] : parts[0];

      foreach (var col in table.Columns ?? Enumerable.Empty<ColumnInfo>())
      {
         string length = col.MaxLength == -1 ? "MAX" : (col.MaxLength > 0 ? col.MaxLength.ToString() : string.Empty);

         var newCol = new ColumnDesignModel
         {
            OriginalName = col.Name,
            Name = col.Name,
            DataType = col.DataType,
            Length = length,
            Precision = col.Precision > 0 ? col.Precision : 18,
            Scale = col.Scale > 0 ? col.Scale : 2,
            IsNullable = col.IsNullable,
            IsPrimaryKey = col.IsPrimaryKey,
            IsIdentity = col.IsIdentity
         };

         Design.Columns.Add(newCol);

         _originalColumns.Add(new ColumnDesignModel
         {
            OriginalName = newCol.OriginalName,
            Name = newCol.Name,
            DataType = newCol.DataType,
            Length = newCol.Length,
            Precision = newCol.Precision,
            Scale = newCol.Scale,
            IsNullable = newCol.IsNullable
         });
      }
   }

   private void ResetToNewTable()
   {
      _loadedTableFullName = null;
      Design.Schema = "dbo";
      Design.Name = Loc["NewTableDefaultName"].Value;
      Design.Columns.Clear();
      _originalColumns.Clear();
      Design.Columns.Add(new ColumnDesignModel
      {
         Name = "Id",
         DataType = "int",
         IsPrimaryKey = true,
         IsIdentity = true,
         IsNullable = false
      });
   }

   // ==========================================
   // 4. UI ACTIONS & FIELD SYNCHRONIZATION
   // ==========================================

   private void AddColumn()
   {
      Design.Columns.Add(new ColumnDesignModel
      {
         DataType = "nvarchar",
         Length = "50",
         IsNullable = true
      });
   }

   private void RemoveColumn(ColumnDesignModel col)
   {
      Design.Columns.Remove(col);
   }

   private void OnPrimaryKeyChanged(ColumnDesignModel col, bool isPk)
   {
      col.IsPrimaryKey = isPk;
      if (isPk)
      {
         col.IsNullable = false;
      }
   }

   private void OnDataTypeChanged(ColumnDesignModel col, string newType)
   {
      col.DataType = newType;
      if (!SupportsIdentity(newType))
      {
         col.IsIdentity = false;
      }
   }

   private async Task HandleCancelAsync()
   {
      if (OnCancel.HasDelegate)
      {
         await OnCancel.InvokeAsync();
      }
   }

   // ==========================================
   // 5. SQL TYPE & DEFINITION HELPERS
   // ==========================================

   private static bool HasLength(string dataType) =>
      dataType.Contains("char", StringComparison.OrdinalIgnoreCase) ||
      dataType.Contains("binary", StringComparison.OrdinalIgnoreCase);

   private static bool HasPrecisionAndScale(string dataType) =>
      dataType.Equals("decimal", StringComparison.OrdinalIgnoreCase) ||
      dataType.Equals("numeric", StringComparison.OrdinalIgnoreCase);

   private static bool SupportsIdentity(string dataType) =>
      dataType.Equals("int", StringComparison.OrdinalIgnoreCase) ||
      dataType.Equals("bigint", StringComparison.OrdinalIgnoreCase);

   private string GetColumnDef(ColumnDesignModel col)
   {
      string def = $"[{col.Name.Trim()}] {col.DataType}";

      if (HasLength(col.DataType) && !string.IsNullOrWhiteSpace(col.Length))
         def += $"({col.Length.Trim()})";
      else if (HasPrecisionAndScale(col.DataType))
         def += $"({col.Precision},{col.Scale})";

      if (col.IsIdentity && SupportsIdentity(col.DataType) && !IsEditMode)
         def += " IDENTITY(1,1)";

      def += col.IsNullable ? " NULL" : " NOT NULL";

      if (!string.IsNullOrWhiteSpace(col.DefaultValue))
         def += $" DEFAULT {col.DefaultValue.Trim()}";

      return def;
   }

   // ==========================================
   // 6. VALIDATION & SQL SCRIPT GENERATION
   // ==========================================

   private bool ValidateDesign(out string errorMessage)
   {
      if (string.IsNullOrWhiteSpace(Design.Schema))
      {
         errorMessage = "Unesite naziv šeme (npr. dbo).";
         return false;
      }

      if (string.IsNullOrWhiteSpace(Design.Name))
      {
         errorMessage = "Unesite naziv tabele.";
         return false;
      }

      if (Design.Columns.Count == 0)
      {
         errorMessage = "Tabela mora sadržavati barem jednu kolonu.";
         return false;
      }

      if (Design.Columns.Any(c => string.IsNullOrWhiteSpace(c.Name)))
      {
         errorMessage = "Sve kolone moraju imati definisan naziv.";
         return false;
      }

      errorMessage = string.Empty;
      return true;
   }

   private async Task GenerateScriptAsync()
   {
      if (!ValidateDesign(out string validationError))
      {
         StatusMessages.AddMessage(validationError, StatusMessageType.Warning);
         return;
      }

      string schema = Design.Schema.Trim();
      string tableName = Design.Name.Trim();
      var sb = new StringBuilder();

      if (!IsEditMode)
      {
         // --- CREATING A NEW TABLE ---
         sb.AppendLine($"CREATE TABLE [{schema}].[{tableName}]");
         sb.AppendLine("(");

         var pkColumns = Design.Columns
             .Where(c => c.IsPrimaryKey)
             .Select(c => c.Name.Trim())
             .ToList();

         for (int i = 0; i < Design.Columns.Count; i++)
         {
            var col = Design.Columns[i];
            sb.Append($"    {GetColumnDef(col)}");

            if (i < Design.Columns.Count - 1 || pkColumns.Any())
               sb.AppendLine(",");
            else
               sb.AppendLine();
         }

         if (pkColumns.Any())
         {
            sb.AppendLine($"    CONSTRAINT [PK_{tableName}] PRIMARY KEY CLUSTERED");
            sb.AppendLine("    (");
            sb.AppendLine($"        {string.Join(", ", pkColumns.Select(p => $"[{p}] ASC"))}");
            sb.AppendLine("    )");
         }

         sb.AppendLine(");");
      }
      else
      {
         // --- MODIFYING EXISTING TABLE (ALTER) ---
         string tblName = $"[{schema}].[{tableName}]";
         bool hasChanges = false;

         // 1. Drop columns removed from the list
         var droppedCols = _originalColumns
             .Where(oc => !Design.Columns.Any(dc => dc.OriginalName == oc.OriginalName))
             .ToList();

         foreach (var drop in droppedCols)
         {
            sb.AppendLine($"ALTER TABLE {tblName} DROP COLUMN [{drop.OriginalName}];");
            hasChanges = true;
         }

         // 2. Add completely new columns
         var addedCols = Design.Columns.Where(c => c.OriginalName == null).ToList();
         foreach (var add in addedCols)
         {
            sb.AppendLine($"ALTER TABLE {tblName} ADD {GetColumnDef(add)};");
            hasChanges = true;
         }

         // 3. Change types and names for existing columns
         foreach (var col in Design.Columns.Where(c => c.OriginalName != null))
         {
            var orig = _originalColumns.First(o => o.OriginalName == col.OriginalName);
            string trimmedName = col.Name.Trim();

            if (trimmedName != orig.Name)
            {
               string escapedNewName = trimmedName.Replace("'", "''");
               sb.AppendLine($"EXEC sp_rename '[{schema}].[{tableName}].[{orig.Name}]', '{escapedNewName}', 'COLUMN';");
               hasChanges = true;
            }

            if (col.DataType != orig.DataType ||
                col.Length != orig.Length ||
                col.Precision != orig.Precision ||
                col.Scale != orig.Scale ||
                col.IsNullable != orig.IsNullable)
            {
               sb.AppendLine($"ALTER TABLE {tblName} ALTER COLUMN {GetColumnDef(col)};");
               hasChanges = true;
            }
         }

         if (!hasChanges)
         {
            sb.AppendLine(Loc["NoStructuralChangesDetected"].Value);
         }
      }

      string script = sb.ToString();

      if (OnScriptGenerated.HasDelegate)
      {
         await OnScriptGenerated.InvokeAsync(script);
      }
      else
      {
         WorkspaceState.SetSqlQuery(script);
      }
   }

   // ==========================================
   // 7. INTERNAL MODELS
   // ==========================================

   public class TableDesignModel
   {
      public string Schema { get; set; } = "dbo";
      public string Name { get; set; } = string.Empty;
      public List<ColumnDesignModel> Columns { get; set; } = new();
   }

   public class ColumnDesignModel
   {
      public string? OriginalName { get; set; }
      public string Name { get; set; } = string.Empty;
      public string DataType { get; set; } = "nvarchar";
      public string Length { get; set; } = "50";
      public int Precision { get; set; } = 18;
      public int Scale { get; set; } = 2;
      public bool IsNullable { get; set; } = true;
      public bool IsPrimaryKey { get; set; }
      public bool IsIdentity { get; set; }
      public string DefaultValue { get; set; } = string.Empty;
   }
}