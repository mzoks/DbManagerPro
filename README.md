# DbManagerPro

**DbManagerPro** is a modern desktop IDE and database management tool for Microsoft SQL Server, built with **WPF**, **Blazor Hybrid (`BlazorWebView`)**, **MudBlazor**, **Monaco Editor**, and **Microsoft ScriptDom**. It combines a responsive T-SQL code editor, a bidirectional Visual Query Editor (VQE), schema design tools, and inline result grid editing within a modular Clean Architecture codebase.

![DbManagerPro SQL Workspace — Object Explorer, Monaco T-SQL Editor, and Results Grid](docs/images/Slika1.Editor.png)
*Main SQL Workspace featuring the Object Explorer, schema-aware Monaco T-SQL Editor, ribbon toolbar, and live query results grid.*

---

## Key Features

### SQL Workspace & Intelligent Editor
* **Monaco T-SQL Editor:** Rich syntax highlighting, customizable formatting via Microsoft ScriptDom, and custom post-processing rules (such as `JOIN ... ON` line breaking).
* **Schema-Aware IntelliSense & Qualification:** Context-aware autocompletion for tables, aliases, columns, primary/foreign keys, and T-SQL keywords, alongside automatic column qualification (`QualifyObjectNames`).
* **Syntax Validation & Query Library:** Pre-execution syntax checks (`SET PARSEONLY ON`), multi-tab workspace management, and persistent saved queries (`SaveQueryDialog`, `ManageQueriesDialog`).

### Visual Query Editor (VQE)
* **Bidirectional SQL ↔ AST Sync:** Parse raw T-SQL queries into an interactive visual diagram (`QueryDefinition`) and render visual changes back into clean T-SQL in real time.
* **Smart Auto-Join Graph:** Drag and drop tables onto the canvas (`VqeDiagram`) to automatically infer and construct `LEFT JOIN` or `CROSS JOIN` paths from database foreign key metadata.
* **Visual Query Designers:** Dedicated tabs for managing projections and aliases (**Columns**), filter predicates (**Filters**), aggregations (**Grouping**), and JSON query project serialization.

### Schema Management & Programmability
* **Object Explorer & Table Designer:** Browse servers, databases, schemas, tables, views, stored procedures, and functions, or scaffold new tables, columns, indexes, and foreign keys (`TableDesigner`).
* **Missing Schema Detection:** Automatically detects unmapped tables or columns referenced in a query and proposes `CREATE TABLE` DDL scripts (`CreateTableConfirmationDialog`).
* **Round-Trip Stored Procedure Workflows:** Convert stored procedures into parameterized ad-hoc test scripts (`SP_EDIT_MODE`) and compile edits back into clean `ALTER PROCEDURE` statements, plus metadata-tracked `ALTER` workflows for views and functions.

### Results Grid, Inline Editing & Export
* **Primary-Key-Aware Inline Editing:** Edit cell values directly inside the query results grid (`ResultsGrid`) with automatic primary key mapping, change tracking, and parameterized `UPDATE` execution (`CommitDialog`).
* **Data Export:** Stream query results directly to downloadable files (CSV, JSON, SQL scripts) via `IDataExportService` and `IFileDownloadService`.

### Customization & Localization
* **Multi-Environment Connections:** Local network SQL Server instance discovery, saved server history, environment tagging (`DatabaseEnvironment`), and JSON-backed connection profiles.
* **Configurable Commands & Shortcuts:** Customizable toolbar/command definitions (`commands_config.json`), global keyboard shortcuts, and persistent user preferences.
* **Multi-Language UI:** Built-in localization (`AppResources`) supporting **English**, **Croatian (`hr`)**, **Serbian Latin (`sr-Latn`)**, and **Serbian Cyrillic (`sr-Cyrl`)**.

---

## Screenshots

### Visual Query Editor — Interactive Diagram
Drag-and-drop table canvas (`VqeDiagram`) with automatic foreign-key join detection, column projection checkboxes, alias badges, and `GROUP` / `HAVING` indicators synchronized directly with the T-SQL editor.

![Visual Query Editor — Visual Diagram](docs/images/Slika5.Djagram.png)

### Aggregations, Grouping & HAVING Designer
Configure `GROUP BY` columns, aggregate functions, and `HAVING` filter conditions visually while keeping the underlying SQL query and results grid in sync.

![Visual Query Editor — Aggregations and Grouping](docs/images/Slika2.Columns.png)

### Visual WHERE Filters & Table Properties Inspector

| WHERE Clause Builder | Table Design Properties Panel |
| :---: | :---: |
| ![Visual Query Editor — WHERE Filters](docs/images/Slika3.Aggregations.png) | ![Visual Query Editor — Table Properties Inspector](docs/images/Slika4.Filters.png) |
| Build and manage `WHERE` predicates with table/column selectors and comparison operators. | Inspect selected diagram tables, assign display aliases, or remove tables from the active query. |

---

## Architecture

The solution follows **Clean Architecture** principles across five decoupled projects:

```text
DbManagerPro/
├── DbManagerPro.slnx                  # Solution file
├── Ocisti.bat                         # Utility script to clean bin/obj build artifacts
├── docs/
│   └── images/                        # README and documentation screenshots
└── src/
    ├── DbManagerPro.Domain/           # Core entities, QueryBuilder AST nodes, enums, and domain exceptions
    ├── DbManagerPro.Application/      # Service interfaces, formatting models, command constants, and VQE orchestration
    ├── DbManagerPro.Infrastructure/   # SQL Server data access, ScriptDom parser/generator/visitors, and JSON persistence
    ├── DbManagerPro.Presentation/     # Razor Class Library (RCL) with MudBlazor UI, Workspace, VQE, dialogs, and localization
    └── DbManagerPro.Desktop/          # WPF host application embedding BlazorWebView and static web assets
```

* **`DbManagerPro.Domain`:** Zero external dependencies; defines `DatabaseSchemaCache`, `QueryDefinition`, AST nodes (`JoinNode`, `WhereNode`, `ColumnNode`, `SetOperationNode`), `QueryExecutionResult`, and domain enums.
* **`DbManagerPro.Application`:** Defines contracts (`IDbExplorerService`, `ISqlParserService`, `ISqlGeneratorService`, `IVisualQueryOrchestratorService`, `ISpWorkflowService`, `IDataGridService`, etc.) and implements `VisualQueryOrchestratorService`.
* **`DbManagerPro.Infrastructure`:** Implements SQL Server connectivity (`SqlServerExplorer`), network discovery (`SqlServerDiscoveryService`), ScriptDom AST visitors (`SchemaAwareQualifyVisitor`, `TableCollectorVisitor`), DDL/CRUD template generation, and local JSON storage.
* **`DbManagerPro.Presentation`:** Self-contained Blazor UI layer housing the IDE workspace (`Workspace`, `ObjectExplorer`, `WorkspaceEditor`, `ResultsGrid`, `TableDesigner`, `VqeTabs`), dialogs, state/execution services, and `.resx` localization files.
* **`DbManagerPro.Desktop`:** Thin WPF host (`MainWindow`, `App.xaml.cs`) configuring Dependency Injection and hosting the Razor UI inside `BlazorWebView`.

---

## Tech Stack

* **Runtime & Desktop Host:** .NET (Windows WPF), Blazor Hybrid (`Microsoft.AspNetCore.Components.WebView.Wpf`)
* **UI Component Library:** MudBlazor
* **Code Editor:** BlazorMonaco (Microsoft Monaco Editor)
* **SQL Parsing & Formatting:** Microsoft.SqlServer.TransactSql.ScriptDom
* **Database Engine:** Microsoft SQL Server (`Microsoft.Data.SqlClient` / Dapper)

---

## System Requirements

* **OS:** Windows 10 (version 1809 or later) or Windows 11 (64-bit)
* **Runtime:** **.NET 10 Desktop Runtime** (for framework-dependent builds)
* **WebView:** **Microsoft Edge WebView2 Runtime** (pre-installed on Windows 11 and modern Windows 10 systems)
* **Database:** Microsoft SQL Server (local, on-premises, or Azure SQL)

---

## Installation & Quick Start

1. Download the latest release archive (e.g., `DbManagerPro-v1.0.0-win-x64.zip`) from the **Releases** page.
2. Extract the entire archive into a folder of your choice (keep `DbManagerPro.Desktop.exe`, `commands_config.json`, `DbManagerPro.Desktop.staticwebassets.endpoints.json`, and the `wwwroot` folder together in the same directory).
3. Run **`DbManagerPro.Desktop.exe`**.
4. Open the **Connections** dialog to scan your network or enter your SQL Server connection details.

For a complete walkthrough of all tools, designers, and default keyboard shortcuts, see the **[User Manual](USER_MANUAL.md)**.

---

## Configuration & Data Storage

DbManagerPro stores user settings and connection profiles separately from the application binaries so your configuration is preserved across updates:

| Location | File | Description |
| :--- | :--- | :--- |
| `%APPDATA%\DbManagerPro\` | `connections.json` | Saved SQL Server connection profiles, server history, and environment classifications |
| `%APPDATA%\DbManagerPro\` | `user_preferences.json` | User settings including UI theme, interface language, default row limit, and custom keyboard shortcuts |
| `<Application Folder>\` | `commands_config.json` | Default command definitions and factory shortcut mappings shipped with the application |

> **Tip:** `%APPDATA%\DbManagerPro\` typically resolves to `C:\Users\<YourUsername>\AppData\Roaming\DbManagerPro\`. You can back up or migrate `connections.json` and `user_preferences.json` directly between machines.

---

## Getting Started

### Prerequisites
* **Windows 10 / 11**
* **.NET SDK** (matching the target framework in `DbManagerPro.Desktop.csproj`)
* **Microsoft Edge WebView2 Runtime** (pre-installed on Windows 11; required for `BlazorWebView`)
* Access to a **Microsoft SQL Server** instance (LocalDB, Express, Developer, or Standard/Enterprise)

### Build & Run

1. **Clone the repository:**
   ```bash
   git clone https://github.com/mzoks/Net.Wpf.DbManagerPro.git
   cd Net.Wpf.DbManagerPro
   ```

2. **Restore dependencies and build the solution:**
   ```bash
   dotnet build DbManagerPro.slnx
   ```

3. **Run the desktop application:**
   ```bash
   dotnet run --project src/DbManagerPro.Desktop/DbManagerPro.Desktop.csproj
   ```
   Alternatively, open `DbManagerPro.slnx` in **Visual Studio 2022+** (v17.10+ for `.slnx` support), set `DbManagerPro.Desktop` as the startup project, and press `F5`.

### Cleaning Build Artifacts
Run `Ocisti.bat` from the repository root to remove all `bin` and `obj` directories across the solution before archiving or performing a clean rebuild.

---

## License

This project is licensed under the **PolyForm Noncommercial License 1.0.0** — see the [LICENSE](LICENSE.md) file or [polyformproject.org](https://polyformproject.org/licenses/noncommercial/1.0.0/) for full details.

* **Personal & Educational Use:** Free to inspect, build, modify, and use for noncommercial purposes.
* **Commercial Use:** Use within a business, enterprise, or commercial environment requires a separate commercial license from the copyright holder (**Zoran Malinovic** — `mzoks@msn.com`).