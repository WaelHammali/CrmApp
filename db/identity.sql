IF DB_ID('CrmApp_Identity') IS NULL CREATE DATABASE CrmApp_Identity;
GO
USE CrmApp_Identity;
GO
IF OBJECT_ID('Users') IS NULL
CREATE TABLE Users (
    Id           INT IDENTITY PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CHECK (Role IN ('Admin','ViceAdmin','User')),
    IsActive     BIT NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
IF OBJECT_ID('ApiTokens') IS NULL
CREATE TABLE ApiTokens (
    Id         INT IDENTITY PRIMARY KEY,
    UserId     INT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    Label      NVARCHAR(100) NOT NULL,
    TokenHash  NVARCHAR(64) NOT NULL UNIQUE,
    CreatedAt  DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    RevokedAt  DATETIME2 NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ApiTokens_UserId')
CREATE INDEX IX_ApiTokens_UserId ON ApiTokens(UserId);
GO
-- Databases created before the ViceAdmin role existed only accept Admin and User.
DECLARE @check SYSNAME = (SELECT name FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID('Users') AND definition LIKE '%Role%' AND definition NOT LIKE '%ViceAdmin%');
IF @check IS NOT NULL
BEGIN
    DECLARE @sql NVARCHAR(400) = N'ALTER TABLE Users DROP CONSTRAINT ' + QUOTENAME(@check);
    EXEC (@sql);
    ALTER TABLE Users ADD CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin','ViceAdmin','User'));
END
GO
