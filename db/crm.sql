IF DB_ID('CrmApp_Crm') IS NULL CREATE DATABASE CrmApp_Crm;
GO
USE CrmApp_Crm;
GO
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
-- OwnerId refers to a user in the Identity service; no cross-database foreign key.
IF OBJECT_ID('Opportunities') IS NULL
CREATE TABLE Opportunities (
    Id            INT IDENTITY PRIMARY KEY,
    ClientId      INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
    OwnerId       INT NOT NULL,
    Title         NVARCHAR(150) NOT NULL,
    Amount        DECIMAL(18,2) NOT NULL CHECK (Amount >= 0),
    Stage         NVARCHAR(20) NOT NULL CHECK (Stage IN ('Lead','Qualified','Proposal','Negotiation','Won','Lost')),
    ExpectedClose DATE NULL,
    CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
-- AssignedToId refers to a user in the Identity service; no cross-database foreign key.
IF OBJECT_ID('Activities') IS NULL
CREATE TABLE Activities (
    Id           INT IDENTITY PRIMARY KEY,
    ClientId     INT NOT NULL REFERENCES Clients(Id) ON DELETE CASCADE,
    AssignedToId INT NOT NULL,
    Type         NVARCHAR(20) NOT NULL CHECK (Type IN ('Call','Meeting','Email','Task')),
    Subject      NVARCHAR(150) NOT NULL,
    Notes        NVARCHAR(2000) NULL,
    DueDate      DATE NOT NULL,
    IsDone       BIT NOT NULL DEFAULT 0,
    CreatedAt    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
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
GO
