# CRM (ASP.NET Core MVC, Dapper, SQL Server)

## Run it
1. Install the .NET 10 SDK and SQL Server (LocalDB or Express).
2. Run `database.sql` once (SQL Server Management Studio, or `sqlcmd -S "(localdb)\MSSQLLocalDB" -i database.sql`).
3. If you use SQL Server Express, change the connection string in `appsettings.json` to
   `Server=.\SQLEXPRESS;Database=CrmApp;Trusted_Connection=True;TrustServerCertificate=True`
4. In this folder: `dotnet run`, then open the address shown in the terminal.
5. On first launch, the app asks you to create the administrator account.

## With VS Code
Open this folder, accept the recommended extensions (C# Dev Kit, SQL Server), then press F5 and choose C#,
or type `dotnet run` in the terminal.

If you already ran an older `database.sql`, run the new one again: it only creates the missing tables.

## Features
Clients, contacts, sales pipeline, tasks and follow-ups, dashboard, users and roles.

## Roles
- Admin: everything, including user management and deleting clients.
- User: clients, contacts, opportunities and tasks.

## Structure
- `Data/`: Dapper repositories (all SQL is here)
- `Controllers/`, `Views/`, `Models/`: MVC
