IF DB_ID('CrmApp_Audit') IS NULL CREATE DATABASE CrmApp_Audit;
GO
USE CrmApp_Audit;
GO
IF OBJECT_ID('AuditLog') IS NULL
CREATE TABLE AuditLog (
    Id         INT IDENTITY PRIMARY KEY,
    Action     NVARCHAR(50) NOT NULL,
    ActorEmail NVARCHAR(150) NULL,
    ActorId    INT NULL,
    Entity     NVARCHAR(50) NOT NULL,
    EntityId   NVARCHAR(50) NULL,
    Success    BIT NOT NULL,
    Details    NVARCHAR(500) NULL,
    At         DATETIME2 NOT NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLog_At')
CREATE INDEX IX_AuditLog_At ON AuditLog(At DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLog_ActorEmail')
CREATE INDEX IX_AuditLog_ActorEmail ON AuditLog(ActorEmail);
GO
