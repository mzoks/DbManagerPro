# DbManagerPro — User Manual

**DbManagerPro** is a Windows desktop Microsoft SQL Server (`MSSQL`) management studio and bidirectional Visual Query Editor (VQE) built on **.NET 10** using **WPF**, **Blazor Hybrid**, and **MudBlazor**. Designed around Clean Architecture principles, it combines a responsive T-SQL code editor, an AST-driven visual query canvas, schema designers, and safe inline result editing in a single unified workspace.

## 1. System Requirements & Getting Started

### Prerequisites

* **Operating System:** Windows 10 (version 1809 or later) or Windows 11 (64-bit).

* **Runtime:** **.NET 10 Desktop Runtime** (or the .NET 10 SDK when building from source; not required if running a self-contained release build).

* **WebView Component:** **Microsoft Edge WebView2 Runtime** (pre-installed on Windows 11 and modern Windows 10 installations).

* **Database Server:** Network access to one or more Microsoft SQL Server instances (local, on-premises, or cloud-hosted).

### Installation & First Launch

1. Extract the release archive to a local folder, keeping **`DbManagerPro.Desktop.exe`**, **`commands_config.json`**, **`DbManagerPro.Desktop.staticwebassets.endpoints.json`**, and the **`wwwroot`** directory together in the same folder.

2. Launch **`DbManagerPro.Desktop.exe`**.

3. Open the **Connections** dialog from the top toolbar (or via the configured shortcut) to scan for available SQL Server instances or enter server credentials manually.

4. Select a target database in the **Object Explorer** or toolbar dropdown to begin querying or designing schema objects.

## 2. Connection Management & Environment Safety

DbManagerPro provides centralized connection management with built-in safeguards to prevent accidental changes on critical servers.

### Connecting to SQL Server

* **Automatic Network Discovery:** Scan your local network to detect active Microsoft SQL Server instances automatically.

* **Server History:** Quickly select from a dropdown list of previously connected server hostnames and named instances.

* **Authentication Modes:** Connect using **Windows Authentication** (Integrated Security) or **SQL Server Authentication** (login and password).

* **Local Persistence:** Saved connection profiles are stored locally in `%APPDATA%\DbManagerPro\connections.json` (e.g., `C:\Users\<Username>\AppData\Roaming\DbManagerPro\connections.json`) for instant one-click reconnection.

### Environment Classification

Each connection profile can be assigned an environment tier to provide clear visual context throughout the workspace:

| Environment Tier | Intended Use | Workspace Behavior | 
| ----- | ----- | ----- | 
| **Local** | Local developer instances (`localhost` / `SQLEXPRESS`) | Standard workspace theme and unrestricted prototyping | 
| **Development** | Shared development databases | Clear environment badge in the connection bar | 
| **Testing** | QA and automated integration test databases | Visual environment indicator to distinguish from dev/prod | 
| **Staging** | Pre-production verification environments | Highlighted environment warning indicator | 
| **Production** | Live production databases | Prominent visual warning indicators to prevent unintended edits | 

## 3. Workspace Layout & Session Management

The interface is organized into four resizable, collapsible panels that adapt to your screen size and workflow.

### Workspace Panels

1. **Object Explorer (Left):** Hierarchical tree view displaying connected servers, databases, tables, columns (with primary/foreign key icons and data types), views, stored procedures, and functions.

2. **Query Workspace — SQL Editor & VQE (Top Center):** A synchronized workspace featuring a T-SQL editor alongside the interactive Visual Query Editor canvas.

3. **Properties Panel (Right):** Context-sensitive property inspector for selected tables, columns, `JOIN` connectors, filter criteria, and query settings.

4. **Results & Messages Panel (Bottom):**

   * **Results Tab:** Interactive data grid displaying query output rows.

   * **Messages Tab:** Displays execution status, affected row counts, execution duration, and detailed syntax or runtime error messages.

### Layout & Session Persistence

* **Panel Resizing & Collapsing:** Drag splitter bars between panels to adjust proportions, collapse individual sidebars to maximize canvas space, or double-click splitters to reset layout balance. Panel sizes and visibility states are saved automatically in `LocalStorage`.

* **Automatic & Manual Workspaces (`AutoWorkspace` / `ManualWorkspace`):** Your active session state is continuously preserved (`AutoWorkspace`) so you can resume work seamlessly after closing the application. You can also explicitly refresh (`Ctrl+R`) or clear the workspace at any time.

## 4. Visual Query Editor (VQE)

The Visual Query Editor enables visual query construction while maintaining live, two-way synchronization with standard T-SQL.

### Bidirectional `SQL ↔ Visual Diagram (AST)` Sync

* **Visual-to-SQL:** Adding tables, checking columns, modifying joins, or defining filters on the canvas immediately updates the T-SQL statement in the editor.

* **SQL-to-Visual:** Writing or pasting T-SQL in the editor and running **Parse AST** parses the query through the Microsoft ScriptDom Abstract Syntax Tree (AST) engine and reconstructs the visual diagram automatically.

### Building Queries Visually

1. **Add Tables & Views:** Drag tables or views from the **Object Explorer** onto the VQE canvas.

2. **Automatic Foreign Key Joins:** When two related tables are dropped onto the canvas, DbManagerPro inspects database foreign key constraints and automatically creates the corresponding `JOIN` connector.

3. **Supported Statement Types:** Visually design `SELECT`, `INSERT`, `UPDATE`, and `DELETE` queries.

4. **Select & Alias Columns:** Check columns inside table cards to include them in the output, assign column aliases, and configure `ORDER BY` sorting.

5. **Aggregations & Grouping:** Apply aggregate functions (`COUNT`, `SUM`, `AVG`, `MIN`, `MAX`) to columns; DbManagerPro automatically generates and maintains the required `GROUP BY` clause.

6. **Visual Filtering (`WHERE` & `HAVING`):** Define row and aggregate filter conditions with support for comparison operators, `AND`/`OR` logic, and nested parenthesis grouping.

7. **Subqueries, CTEs & Set Operations:** Work with Common Table Expressions (CTEs) and subquery containers, as well as set operators (`UNION`, `UNION ALL`, `INTERSECT`, `EXCEPT`).

### Customizing Joins & Canvas Display

* **Join Configuration:** Click any join line between tables to inspect or switch its join type (`INNER`, `LEFT`, `RIGHT`, `FULL`, `CROSS`) and edit join predicates in the **Properties** panel.

* **Table Card Display Modes:** Toggle table cards on the canvas between three density levels:

  * **Minimal:** Displays only the table header and selected output columns.

  * **KeysOnly:** Displays primary keys, foreign keys, and active join/output columns.

  * **Full:** Displays every column along with its SQL Server data type.

* **Canvas Navigation:** Use zoom controls to inspect large schemas and click **Auto-Arrange** to automatically organize table cards into a clean, non-overlapping layout.

## 5. T-SQL Editor & Refactoring Tools

The code editor integrates Microsoft ScriptDom analysis to catch errors early and keep T-SQL scripts clean and consistent.

* **Syntax Check (`Ctrl+Shift+B`):** Validates T-SQL syntax without executing the query using SQL Server `SET PARSEONLY ON` and ScriptDom AST validation. Any syntax error reports the exact **line** and **column** number in the **Messages** panel.

* **Format T-SQL Code (`Ctrl+K, Ctrl+D`):** Reformats SQL scripts with standardized keyword casing, alignment, and indentation based on Microsoft ScriptDom formatting rules.

* **Qualify Columns (`Ctrl+Q`):** Automatically prefixes unqualified column names with their respective table names or aliases, eliminating ambiguous column errors in multi-table joins.

* **Smart Schema Detection & DDL Quick-Fix:** Detects references to tables, columns, or foreign keys that do not yet exist in the target database and offers to generate the corresponding `CREATE` / `ALTER` DDL script automatically.

* **CRUD & DDL Templates:** Generate ready-to-run `SELECT`, `INSERT`, `UPDATE`, `DELETE`, and object creation scripts directly from database objects in the **Object Explorer**.

## 6. Schema & Programmability Designers

DbManagerPro includes dedicated designers for creating and modifying database structures and programmable objects.

### Visual Table Designer (`Ctrl+T`)

* Create new tables or alter existing table definitions visually without writing boilerplate DDL by hand.

* Configure column names, SQL Server data types, lengths/precision, `NULL` / `NOT NULL` constraints, default values, primary keys, and foreign key relationships.

* Review and execute the generated DDL script directly against the connected database.

### Views, Functions & Stored Procedures

* **`ALTER` Mode with Change-Tracking Header:** Opening an existing `VIEW`, `FUNCTION`, or `PROCEDURE` loads its definition wrapped in an `ALTER` statement accompanied by a structured modification-tracking header block.

* **Stored Procedure Test Mode (`F5`):** Convert any stored procedure into a standalone executable test script that automatically generates `DECLARE` blocks for all input parameters. Populate test values and press `F5` to debug and verify procedure output before applying changes to the server.

## 7. Query Execution, Inline Data Editing & Export

### Executing Queries

* Press **`F5`** (or click **Execute**) to run the full script in the editor, or highlight a specific block of SQL to execute only the selection.

* **Default Row Cap (`Default Top Rows`):** To protect client memory when querying large tables, DbManagerPro applies a configurable default row limit of **1,000 rows** (adjustable in Settings).

### Inline Editing in the Results Grid

You can edit data directly inside the **Results Grid**, including updatable columns returned by `JOIN` queries:

1. Double-click a cell in the **Results Grid** and enter the new value. Modified cells are visually highlighted as pending changes.

2. DbManagerPro verifies that the underlying table defines a **Primary Key** and enforces **optimistic concurrency checks** (ensuring the row was not modified by another user since it was fetched) before constructing parameterized `UPDATE` statements.

3. Press **`Ctrl+Enter`** (*Apply Changes*) to commit all pending edits to the database, or press **`Escape`** (*Discard Changes*) to revert uncommitted edits.

### Exporting Data & Saving Work

* **Result Set Export:** Export query results directly from the toolbar or command menu into **CSV** (`.csv`), **Microsoft Excel** (`.xlsx`), or **JSON** (`.json`).

* **Save SQL Script (`Ctrl+S`):** Downloads or saves the raw `.sql` text file.

* **Save VQE Session (`Ctrl+Shift+S`):** Saves both the SQL query and the visual diagram metadata (table coordinates, zoom level, and layout state) so the exact visual workspace can be reopened later.

## 8. Settings, Configuration Storage & Keyboard Shortcuts

Open the **Settings** dialog to customize appearance, localization, query limits, and keybindings:

* **Themes:** Switch between **Light** and **Dark** themes.

* **Interface Language:** Available in **English (`en`)**, **Serbian Latin (`sr-Latn`)**, and **Croatian (`hr`)**.

* **Default Top Rows:** Configure the default maximum number of rows returned for preview queries (default: `1000`).

* **Custom Shortcuts:** Click any command in the **Keyboard Shortcuts** settings tab to assign a custom key combination, or click **Reset to Defaults** to restore factory bindings.

### Configuration File Locations

DbManagerPro stores user-specific settings and connection profiles inside your Windows user roaming profile (`%APPDATA%\DbManagerPro\`, typically `C:\Users\<Username>\AppData\Roaming\DbManagerPro\`) so they persist across application upgrades:

| Location | File | Purpose | 
| ----- | ----- | ----- | 
| `%APPDATA%\DbManagerPro\` | `connections.json` | Saved SQL Server connection definitions, server history, and environment tags | 
| `%APPDATA%\DbManagerPro\` | `user_preferences.json` | Saved UI theme, language preference, default row limits, and custom keyboard shortcuts | 
| `<Application Folder>\` | `commands_config.json` | Default command definitions and baseline shortcut configurations | 

### Default Keyboard Shortcuts Reference

#### Execution & Connections

| Command | Default Shortcut | Description | 
| ----- | ----- | ----- | 
| **Execute Query** | `F5` | Execute the current script or highlighted SQL selection | 
| **Apply Changes** | `Ctrl+Enter` | Commit pending inline edits in the Results Grid to the database | 
| **Check Syntax** | `Ctrl+Shift+B` | Validate T-SQL syntax without executing (`SET PARSEONLY ON` + AST) | 
| **Discard Changes** | `Escape` | Revert uncommitted inline edits in the Results Grid | 
| **Refresh Explorer** | *Unassigned* | Reload databases, tables, views, and routines in Object Explorer | 
| **Open Connections Dialog** | *Unassigned* | Open the SQL Server connection and environment manager | 

#### Editor Tools

| Command | Default Shortcut | Description | 
| ----- | ----- | ----- | 
| **Format Code** | `Ctrl+K, Ctrl+D` | Format T-SQL script using Microsoft ScriptDom rules | 
| **Qualify Columns** | `Ctrl+Q` | Prefix column references with their table names or aliases | 
| **Open Settings** | *Unassigned* | Open application preferences, themes, language, and shortcut bindings | 

#### File Operations & Workspace

| Command | Default Shortcut | Description | 
| ----- | ----- | ----- | 
| **New Query** | `Ctrl+N` | Open a clean query editor and VQE canvas | 
| **Save Script** | `Ctrl+S` | Save the active T-SQL query as a `.sql` file | 
| **Save VQE** | `Ctrl+Shift+S` | Save the query along with VQE diagram layout and coordinates | 
| **Parse AST** | *Unassigned* | Parse the current T-SQL text and synchronize the Visual Query Editor | 
| **Clear Workspace** | *Unassigned* | Reset the active editor, diagram canvas, and results pane | 
| **Refresh Workspace** | `Ctrl+R` | Reload and synchronize the current workspace session | 

#### Data Export

| Command | Default Shortcut | Description | 
| ----- | ----- | ----- | 
| **Export CSV** | *Unassigned* | Export the current query result set to a `.csv` file | 
| **Export JSON** | *Unassigned* | Export the current query result set to a `.json` file | 
| **Export Excel** | *Unassigned* | Export the current query result set to an Excel `.xlsx` workbook | 

#### DDL & Database Objects

| Command | Default Shortcut | Description | 
| ----- | ----- | ----- | 
| **Open Table Designer** | `Ctrl+T` | Launch the visual table creation and schema editor | 
| **Open View Designer** | *Unassigned* | Open or create a SQL view in `ALTER`/`CREATE` designer mode | 
| **Open Procedure Designer** | *Unassigned* | Open or create a stored procedure in `ALTER` and `F5` test mode | 

## 9. License

This project is licensed under the **PolyForm Noncommercial License 1.0.0** — see the [LICENSE](LICENSE) file or [polyformproject.org](https://polyformproject.org/licenses/noncommercial/1.0.0/) for full details.

* **Personal & Educational Use:** Free to inspect, build, modify, and use for noncommercial purposes.

* **Commercial Use:** Use within a business, enterprise, or commercial environment requires a separate commercial license from the copyright holder (**Zoran Malinovic** — `mzoks@msn.com`).