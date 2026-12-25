IF DB_ID('CrmApp') IS NULL CREATE DATABASE CrmApp;
GO
USE CrmApp;
GO
IF OBJECT_ID('Users') IS NULL
CREATE TABLE Users (
    Id           INT IDENTITY PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CHECK (Role IN ('Admin','User')),
    IsActive     BIT NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
IF OBJECT_ID('Clients') IS NULL
CREATE TABLE Clients (
    Id        INT IDENTITY PRIMARY KEY,
    Name      NVARCHAR(150) NOT NULL,
    Email     NVARCHAR(150) NULL,
    Phone     NVARCHAR(30)  NULL,
    City      NVARCHAR(100) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
IF OBJECT_ID('Contacts') IS NULL
CREATE TABLE Contacts (
    Id       INT IDENTITY PRIMARY KEY,
    ClientId INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
    FullName NVARCHAR(100) NOT NULL,
    Email    NVARCHAR(150) NULL,
    Phone    NVARCHAR(30)  NULL,
    JobTitle NVARCHAR(100) NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Contacts_ClientId')
CREATE INDEX IX_Contacts_ClientId ON Contacts(ClientId);
IF OBJECT_ID('Opportunities') IS NULL
CREATE TABLE Opportunities (
    Id            INT IDENTITY PRIMARY KEY,
    ClientId      INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
    OwnerId       INT NOT NULL REFERENCES Users(Id),
    Title         NVARCHAR(150) NOT NULL,
    Amount        DECIMAL(18,2) NOT NULL CHECK (Amount >= 0),
    Stage         NVARCHAR(20) NOT NULL CHECK (Stage IN ('Lead','Qualified','Proposal','Negotiation','Won','Lost')),
    ExpectedClose DATE NULL,
    CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
IF OBJECT_ID('Activities') IS NULL
CREATE TABLE Activities (
    Id           INT IDENTITY PRIMARY KEY,
    ClientId     INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
    AssignedToId INT NOT NULL REFERENCES Users(Id),
    Type         NVARCHAR(20) NOT NULL CHECK (Type IN ('Call','Meeting','Email','Task')),
    Subject      NVARCHAR(150) NOT NULL,
    Notes        NVARCHAR(2000) NULL,
    DueDate      DATE NOT NULL,
    IsDone       BIT NOT NULL DEFAULT 0,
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
