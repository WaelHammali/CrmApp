using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Crm.Tests.Integration;

// Spins up (idempotently) a dedicated *_Test database per service on the same Docker SQL Server
// instance used for local dev. Never touches the non-Test databases. Requires SA_PASSWORD in the
// environment and the crmapp-sql container running, same as manual local dev.
public sealed class SqlTestFixture
{
    public const string IdentityDb = "CrmApp_Identity_Test";
    public const string CrmDb = "CrmApp_Crm_Test";
    public const string AuditDb = "CrmApp_Audit_Test";

    public static string ServerCs => $"Server=localhost,1433;User Id=sa;TrustServerCertificate=True;Password={Password}";
    private static string Password => Environment.GetEnvironmentVariable("SA_PASSWORD")
        ?? throw new InvalidOperationException("SA_PASSWORD must be set to run integration tests (export it from the crmapp-sql container's env).");

    public static IConfiguration ConfigFor(string database)
    {
        var dict = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = $"Server=localhost,1433;Database={database};User Id=sa;TrustServerCertificate=True"
        };
        return new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
    }

    public SqlTestFixture()
    {
        using var conn = new SqlConnection(ServerCs);
        conn.Open();
        Exec(conn, $"IF DB_ID('{IdentityDb}') IS NULL CREATE DATABASE {IdentityDb}");
        Exec(conn, $"IF DB_ID('{CrmDb}') IS NULL CREATE DATABASE {CrmDb}");
        Exec(conn, $"IF DB_ID('{AuditDb}') IS NULL CREATE DATABASE {AuditDb}");

        CreateIdentitySchema(IdentityDb);
        CreateCrmSchema(CrmDb);
        CreateAuditSchema(AuditDb);
    }

    public void ResetIdentity() => CreateIdentitySchema(IdentityDb);
    public void ResetCrm() => CreateCrmSchema(CrmDb);
    public void ResetAudit() => CreateAuditSchema(AuditDb);

    private static void Exec(SqlConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private void CreateIdentitySchema(string db)
    {
        using var conn = new SqlConnection(ServerCs + $";Database={db}");
        conn.Open();
        Exec(conn, """
            IF OBJECT_ID('Users') IS NULL
            CREATE TABLE Users (
                Id INT IDENTITY PRIMARY KEY, FullName NVARCHAR(100) NOT NULL, Email NVARCHAR(150) NOT NULL UNIQUE,
                PasswordHash NVARCHAR(500) NOT NULL, Role NVARCHAR(20) NOT NULL CHECK (Role IN ('Admin','User')),
                IsActive BIT NOT NULL DEFAULT 1, CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
            IF OBJECT_ID('ApiTokens') IS NULL
            CREATE TABLE ApiTokens (
                Id INT IDENTITY PRIMARY KEY, UserId INT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
                Label NVARCHAR(100) NOT NULL, TokenHash NVARCHAR(64) NOT NULL UNIQUE,
                CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(), RevokedAt DATETIME2 NULL);
            """);
        Exec(conn, """
            DECLARE @check SYSNAME = (SELECT name FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID('Users') AND definition LIKE '%Role%' AND definition NOT LIKE '%ViceAdmin%');
            IF @check IS NOT NULL
            BEGIN
                DECLARE @sql NVARCHAR(400) = N'ALTER TABLE Users DROP CONSTRAINT ' + QUOTENAME(@check);
                EXEC (@sql);
                ALTER TABLE Users ADD CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin','ViceAdmin','User'));
            END
            """);
        Exec(conn, "DELETE FROM ApiTokens; DELETE FROM Users; DBCC CHECKIDENT ('Users', RESEED, 0); DBCC CHECKIDENT ('ApiTokens', RESEED, 0);");
    }

    private void CreateCrmSchema(string db)
    {
        using var conn = new SqlConnection(ServerCs + $";Database={db}");
        conn.Open();
        Exec(conn, """
            IF OBJECT_ID('Clients') IS NULL
            CREATE TABLE Clients (
                Id INT IDENTITY PRIMARY KEY, Name NVARCHAR(150) NOT NULL, Email NVARCHAR(150) NULL,
                Phone NVARCHAR(30) NULL, City NVARCHAR(100) NULL, CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
            IF OBJECT_ID('Contacts') IS NULL
            CREATE TABLE Contacts (
                Id INT IDENTITY PRIMARY KEY, ClientId INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
                FullName NVARCHAR(100) NOT NULL, Email NVARCHAR(150) NULL, Phone NVARCHAR(30) NULL, JobTitle NVARCHAR(100) NULL);
            IF OBJECT_ID('Opportunities') IS NULL
            CREATE TABLE Opportunities (
                Id INT IDENTITY PRIMARY KEY, ClientId INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
                OwnerId INT NOT NULL, Title NVARCHAR(150) NOT NULL, Amount DECIMAL(18,2) NOT NULL CHECK (Amount >= 0),
                Stage NVARCHAR(20) NOT NULL CHECK (Stage IN ('Lead','Qualified','Proposal','Negotiation','Won','Lost')),
                ExpectedClose DATE NULL, CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
            IF OBJECT_ID('Activities') IS NULL
            CREATE TABLE Activities (
                Id INT IDENTITY PRIMARY KEY, ClientId INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
                AssignedToId INT NOT NULL, Type NVARCHAR(20) NOT NULL CHECK (Type IN ('Call','Meeting','Email','Task')),
                Subject NVARCHAR(150) NOT NULL, Notes NVARCHAR(2000) NULL, DueDate DATE NOT NULL,
                IsDone BIT NOT NULL DEFAULT 0, CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
            """);
        Exec(conn, """
            IF COL_LENGTH('Activities', 'CompletedAt') IS NULL
            ALTER TABLE Activities ADD CompletedAt DATETIME2 NULL, CompletedById INT NULL;
            -- AuthorId refers to a user in the Identity service; no cross-database foreign key.
            IF OBJECT_ID('TaskComments') IS NULL
            CREATE TABLE TaskComments (
                Id         INT IDENTITY PRIMARY KEY,
                ActivityId INT NOT NULL REFERENCES Activities(Id) ON DELETE CASCADE,
                AuthorId   INT NOT NULL,
                Body       NVARCHAR(1000) NOT NULL,
                CreatedAt  DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
            );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TaskComments_ActivityId')
            CREATE INDEX IX_TaskComments_ActivityId ON TaskComments(ActivityId);
            """);
        Exec(conn, """
            DELETE FROM Activities; DELETE FROM Opportunities; DELETE FROM Contacts; DELETE FROM Clients;
            DBCC CHECKIDENT ('Activities', RESEED, 0); DBCC CHECKIDENT ('Opportunities', RESEED, 0);
            DBCC CHECKIDENT ('Contacts', RESEED, 0); DBCC CHECKIDENT ('Clients', RESEED, 0);
            """);
    }

    private void CreateAuditSchema(string db)
    {
        using var conn = new SqlConnection(ServerCs + $";Database={db}");
        conn.Open();
        Exec(conn, """
            IF OBJECT_ID('AuditLog') IS NULL
            CREATE TABLE AuditLog (
                Id INT IDENTITY PRIMARY KEY, Action NVARCHAR(50) NOT NULL, ActorEmail NVARCHAR(150) NULL,
                ActorId INT NULL, Entity NVARCHAR(50) NOT NULL, EntityId NVARCHAR(50) NULL,
                Success BIT NOT NULL, Details NVARCHAR(500) NULL, At DATETIME2 NOT NULL);
            """);
        Exec(conn, "DELETE FROM AuditLog; DBCC CHECKIDENT ('AuditLog', RESEED, 0);");
    }
}

[CollectionDefinition("Sql")]
public class SqlCollection : ICollectionFixture<SqlTestFixture> { }
