/*
  MorningMeetingV2 — 全量建库 + 建表（UTF-8）
  数据库名（暂定）: MorningMeetingV2

  使用方式:
  1. 在 SSMS / sqlcmd 中执行本脚本（建议 sqlcmd -f 65001 或 SSMS 以 Unicode 保存）。
  2. 结构变更时仅维护本文件：提供「完整」DROP + CREATE，不提供单独 ALTER 脚本。
  3. 若库中已有业务数据，执行前请备份；本脚本会 DROP 所有 mm_ 表后重建（数据会丢失）。

  SchemaVersion: 2026.11.05.1
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'MorningMeetingV2')
BEGIN
    CREATE DATABASE MorningMeetingV2;
END
GO

USE MorningMeetingV2;
GO

/* ---------- DROP（依赖逆序） ---------- */
IF OBJECT_ID(N'dbo.mm_TaskCompletionPhoto', N'U') IS NOT NULL DROP TABLE dbo.mm_TaskCompletionPhoto;
IF OBJECT_ID(N'dbo.mm_TaskProjectImage', N'U') IS NOT NULL DROP TABLE dbo.mm_TaskProjectImage;
IF OBJECT_ID(N'dbo.mm_TaskProject', N'U') IS NOT NULL DROP TABLE dbo.mm_TaskProject;
IF OBJECT_ID(N'dbo.mm_Task', N'U') IS NOT NULL DROP TABLE dbo.mm_Task;
IF OBJECT_ID(N'dbo.mm_TemplateProjectImage', N'U') IS NOT NULL DROP TABLE dbo.mm_TemplateProjectImage;
IF OBJECT_ID(N'dbo.mm_TemplateProject', N'U') IS NOT NULL DROP TABLE dbo.mm_TemplateProject;
IF OBJECT_ID(N'dbo.mm_Template', N'U') IS NOT NULL DROP TABLE dbo.mm_Template;
IF OBJECT_ID(N'dbo.mm_ProjectImage', N'U') IS NOT NULL DROP TABLE dbo.mm_ProjectImage;
IF OBJECT_ID(N'dbo.mm_Project', N'U') IS NOT NULL DROP TABLE dbo.mm_Project;
IF OBJECT_ID(N'dbo.mm_LineGroupMonthlyTarget', N'U') IS NOT NULL DROP TABLE dbo.mm_LineGroupMonthlyTarget;
IF OBJECT_ID(N'dbo.mm_LineGroupAccount', N'U') IS NOT NULL DROP TABLE dbo.mm_LineGroupAccount;
IF OBJECT_ID(N'dbo.mm_UserLineGroupScope', N'U') IS NOT NULL DROP TABLE dbo.mm_UserLineGroupScope;
IF OBJECT_ID(N'dbo.mm_UserRole', N'U') IS NOT NULL DROP TABLE dbo.mm_UserRole;
IF OBJECT_ID(N'dbo.mm_AppUser', N'U') IS NOT NULL DROP TABLE dbo.mm_AppUser;
IF OBJECT_ID(N'dbo.mm_LineGroupLine', N'U') IS NOT NULL DROP TABLE dbo.mm_LineGroupLine;
IF OBJECT_ID(N'dbo.mm_LineGroup', N'U') IS NOT NULL DROP TABLE dbo.mm_LineGroup;
IF OBJECT_ID(N'dbo.mm_Line', N'U') IS NOT NULL DROP TABLE dbo.mm_Line;
IF OBJECT_ID(N'dbo.mm_SchemaVersion', N'U') IS NOT NULL DROP TABLE dbo.mm_SchemaVersion;
GO

/* ---------- CREATE ---------- */

CREATE TABLE dbo.mm_SchemaVersion
(
    Id            INT            NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_SchemaVersion PRIMARY KEY,
    Version       NVARCHAR(32)   NOT NULL,
    Description   NVARCHAR(256)  NULL,
    AppliedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_SchemaVersion_AppliedAt DEFAULT (SYSUTCDATETIME())
);
GO

CREATE TABLE dbo.mm_Line
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_Line PRIMARY KEY,
    Code          NVARCHAR(64)   NOT NULL,
    Name          NVARCHAR(128)  NOT NULL,
    IsActive      BIT            NOT NULL CONSTRAINT DF_mm_Line_IsActive DEFAULT (1),
    SortOrder     INT            NOT NULL CONSTRAINT DF_mm_Line_SortOrder DEFAULT (0),
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_Line_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_mm_Line_Code UNIQUE (Code)
);
GO

CREATE TABLE dbo.mm_LineGroup
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_LineGroup PRIMARY KEY,
    Code          NVARCHAR(64)   NOT NULL,
    Name          NVARCHAR(128)  NOT NULL,
    IsActive      BIT            NOT NULL CONSTRAINT DF_mm_LineGroup_IsActive DEFAULT (1),
    SortOrder     INT            NOT NULL CONSTRAINT DF_mm_LineGroup_SortOrder DEFAULT (0),
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_LineGroup_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_mm_LineGroup_Code UNIQUE (Code)
);
GO

CREATE TABLE dbo.mm_LineGroupLine
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_LineGroupLine PRIMARY KEY,
    LineGroupId   BIGINT         NOT NULL,
    LineId        BIGINT         NOT NULL,
    CONSTRAINT FK_mm_LineGroupLine_Group FOREIGN KEY (LineGroupId) REFERENCES dbo.mm_LineGroup (Id),
    CONSTRAINT FK_mm_LineGroupLine_Line FOREIGN KEY (LineId) REFERENCES dbo.mm_Line (Id),
    CONSTRAINT UQ_mm_LineGroupLine UNIQUE (LineGroupId, LineId)
);
GO

CREATE TABLE dbo.mm_AppUser
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_AppUser PRIMARY KEY,
    EmployeeNo    NVARCHAR(32)   NOT NULL,
    DisplayName   NVARCHAR(64)   NOT NULL,
    PasswordHash  NVARCHAR(256)  NOT NULL,
    IsActive      BIT            NOT NULL CONSTRAINT DF_mm_AppUser_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_AppUser_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_mm_AppUser_EmployeeNo UNIQUE (EmployeeNo)
);
GO

CREATE TABLE dbo.mm_UserRole
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_UserRole PRIMARY KEY,
    UserId        BIGINT         NOT NULL,
    Role          NVARCHAR(64)   NOT NULL,
    CONSTRAINT FK_mm_UserRole_User FOREIGN KEY (UserId) REFERENCES dbo.mm_AppUser (Id),
    CONSTRAINT UQ_mm_UserRole UNIQUE (UserId, Role)
);
GO

CREATE TABLE dbo.mm_UserLineGroupScope
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_UserLineGroupScope PRIMARY KEY,
    UserId        BIGINT         NOT NULL,
    LineGroupId   BIGINT         NOT NULL,
    CONSTRAINT FK_mm_UserLineGroupScope_User FOREIGN KEY (UserId) REFERENCES dbo.mm_AppUser (Id),
    CONSTRAINT FK_mm_UserLineGroupScope_Group FOREIGN KEY (LineGroupId) REFERENCES dbo.mm_LineGroup (Id),
    CONSTRAINT UQ_mm_UserLineGroupScope UNIQUE (UserId, LineGroupId)
);
GO

CREATE TABLE dbo.mm_LineGroupAccount
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_LineGroupAccount PRIMARY KEY,
    LoginName     NVARCHAR(64)   NOT NULL,
    PasswordHash  NVARCHAR(256)  NOT NULL,
    LineGroupId   BIGINT         NOT NULL,
    IsActive      BIT            NOT NULL CONSTRAINT DF_mm_LineGroupAccount_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_LineGroupAccount_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_mm_LineGroupAccount_Group FOREIGN KEY (LineGroupId) REFERENCES dbo.mm_LineGroup (Id),
    CONSTRAINT UQ_mm_LineGroupAccount_LoginName UNIQUE (LoginName)
);
GO

CREATE TABLE dbo.mm_LineGroupMonthlyTarget
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_LineGroupMonthlyTarget PRIMARY KEY,
    LineGroupId   BIGINT         NOT NULL,
    [Year]        INT            NOT NULL,
    [Month]       INT            NOT NULL,
    TargetCount   INT            NOT NULL,
    Remark        NVARCHAR(256)  NULL,
    CONSTRAINT FK_mm_LineGroupMonthlyTarget_Group FOREIGN KEY (LineGroupId) REFERENCES dbo.mm_LineGroup (Id),
    CONSTRAINT CK_mm_LineGroupMonthlyTarget_Month CHECK ([Month] >= 1 AND [Month] <= 12),
    CONSTRAINT UQ_mm_LineGroupMonthlyTarget UNIQUE (LineGroupId, [Year], [Month])
);
GO

CREATE TABLE dbo.mm_Project
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_Project PRIMARY KEY,
    Code          NVARCHAR(64)   NOT NULL,
    Name          NVARCHAR(128)  NOT NULL,
    IsPublic      BIT            NOT NULL CONSTRAINT DF_mm_Project_IsPublic DEFAULT (0),
    IsActive      BIT            NOT NULL CONSTRAINT DF_mm_Project_IsActive DEFAULT (1),
    DisplayKind   TINYINT        NOT NULL CONSTRAINT DF_mm_Project_DisplayKind DEFAULT (0),
    ExpiresOn     DATE           NULL,
    SortOrder     INT            NOT NULL CONSTRAINT DF_mm_Project_SortOrder DEFAULT (0),
    Remark        NVARCHAR(256)  NULL,
    ContentHtml   NVARCHAR(MAX)  NULL,
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_Project_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_mm_Project_Code UNIQUE (Code),
    CONSTRAINT CK_mm_Project_DisplayKind CHECK (DisplayKind IN (0, 1))
);
GO

CREATE TABLE dbo.mm_ProjectImage
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_ProjectImage PRIMARY KEY,
    ProjectId     BIGINT         NOT NULL,
    RelativePath  NVARCHAR(512)  NOT NULL,
    FileName      NVARCHAR(256)  NOT NULL,
    SortOrder     INT            NOT NULL CONSTRAINT DF_mm_ProjectImage_SortOrder DEFAULT (0),
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_ProjectImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_mm_ProjectImage_Project FOREIGN KEY (ProjectId) REFERENCES dbo.mm_Project (Id)
);
GO

CREATE TABLE dbo.mm_Template
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_Template PRIMARY KEY,
    Name          NVARCHAR(128)  NOT NULL,
    IsActive      BIT            NOT NULL CONSTRAINT DF_mm_Template_IsActive DEFAULT (1),
    Version       INT            NOT NULL CONSTRAINT DF_mm_Template_Version DEFAULT (1),
    Remark        NVARCHAR(256)  NULL,
    OwnerUserId   BIGINT         NOT NULL,
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_Template_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_mm_Template_Owner FOREIGN KEY (OwnerUserId) REFERENCES dbo.mm_AppUser (Id)
);
GO

CREATE TABLE dbo.mm_TemplateProject
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_TemplateProject PRIMARY KEY,
    TemplateId    BIGINT         NOT NULL,
    ProjectId     BIGINT         NOT NULL,
    SortOrder     INT            NOT NULL CONSTRAINT DF_mm_TemplateProject_SortOrder DEFAULT (0),
    IsEnabled     BIT            NOT NULL CONSTRAINT DF_mm_TemplateProject_IsEnabled DEFAULT (1),
    CONSTRAINT FK_mm_TemplateProject_Template FOREIGN KEY (TemplateId) REFERENCES dbo.mm_Template (Id),
    CONSTRAINT FK_mm_TemplateProject_Project FOREIGN KEY (ProjectId) REFERENCES dbo.mm_Project (Id),
    CONSTRAINT UQ_mm_TemplateProject UNIQUE (TemplateId, ProjectId)
);
GO

CREATE TABLE dbo.mm_TemplateProjectImage
(
    Id                  BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_TemplateProjectImage PRIMARY KEY,
    TemplateProjectId   BIGINT         NOT NULL,
    RelativePath        NVARCHAR(512)  NOT NULL,
    FileName            NVARCHAR(256)  NOT NULL,
    SortOrder           INT            NOT NULL CONSTRAINT DF_mm_TemplateProjectImage_SortOrder DEFAULT (0),
    CreatedAt           DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_TemplateProjectImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_mm_TemplateProjectImage_TP FOREIGN KEY (TemplateProjectId) REFERENCES dbo.mm_TemplateProject (Id)
);
GO

/* Status: 0=InProgress, 1=Completed. CompletionKind: NULL=未完成, 1=Photo, 2=Training */
CREATE TABLE dbo.mm_Task
(
    Id                BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_Task PRIMARY KEY,
    LineGroupId       BIGINT         NOT NULL,
    LineGroupName     NVARCHAR(128)  NOT NULL CONSTRAINT DF_mm_Task_LineGroupName DEFAULT (N''),
    TaskDate          DATE           NOT NULL,
    MappedDate        DATE           NULL,
    TemplateId        BIGINT         NULL,
    TemplateName      NVARCHAR(128)  NOT NULL CONSTRAINT DF_mm_Task_TemplateName DEFAULT (N''),
    CreatedByUserId   BIGINT         NOT NULL,
    CreatedByName     NVARCHAR(64)   NOT NULL CONSTRAINT DF_mm_Task_CreatedByName DEFAULT (N''),
    Status            TINYINT        NOT NULL CONSTRAINT DF_mm_Task_Status DEFAULT (0),
    CompletionKind    TINYINT        NULL,
    CompletedAt       DATETIME2(3)   NULL,
    IsOnDisplay       BIT            NOT NULL CONSTRAINT DF_mm_Task_IsOnDisplay DEFAULT (0),
    CreatedAt         DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_Task_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_mm_Task_Group FOREIGN KEY (LineGroupId) REFERENCES dbo.mm_LineGroup (Id),
    CONSTRAINT FK_mm_Task_Template FOREIGN KEY (TemplateId) REFERENCES dbo.mm_Template (Id),
    CONSTRAINT FK_mm_Task_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES dbo.mm_AppUser (Id),
    CONSTRAINT CK_mm_Task_Status CHECK (Status IN (0, 1)),
    CONSTRAINT CK_mm_Task_CompletionKind CHECK (CompletionKind IS NULL OR CompletionKind IN (1, 2))
);
GO

CREATE UNIQUE INDEX UX_mm_Task_OnDisplay_GroupDate
    ON dbo.mm_Task (LineGroupId, TaskDate)
    WHERE IsOnDisplay = 1;
GO

CREATE INDEX IX_mm_Task_Group_Date ON dbo.mm_Task (LineGroupId, TaskDate);
CREATE INDEX IX_mm_Task_CreatedBy ON dbo.mm_Task (CreatedByUserId);
GO

CREATE TABLE dbo.mm_TaskProject
(
    Id              BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_TaskProject PRIMARY KEY,
    TaskId          BIGINT         NOT NULL,
    SourceProjectId BIGINT         NULL,
    Name            NVARCHAR(128)  NOT NULL,
    SortOrder       INT            NOT NULL CONSTRAINT DF_mm_TaskProject_SortOrder DEFAULT (0),
    DisplayKind     TINYINT        NOT NULL CONSTRAINT DF_mm_TaskProject_DisplayKind DEFAULT (0),
    ContentHtml     NVARCHAR(MAX)  NULL,
    CONSTRAINT FK_mm_TaskProject_Task FOREIGN KEY (TaskId) REFERENCES dbo.mm_Task (Id) ON DELETE CASCADE,
    CONSTRAINT FK_mm_TaskProject_Project FOREIGN KEY (SourceProjectId) REFERENCES dbo.mm_Project (Id)
);
GO

CREATE TABLE dbo.mm_TaskProjectImage
(
    Id              BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_TaskProjectImage PRIMARY KEY,
    TaskProjectId   BIGINT         NOT NULL,
    RelativePath    NVARCHAR(512)  NOT NULL,
    FileName        NVARCHAR(256)  NULL,
    SortOrder       INT            NOT NULL CONSTRAINT DF_mm_TaskProjectImage_SortOrder DEFAULT (0),
    CONSTRAINT FK_mm_TaskProjectImage_TP FOREIGN KEY (TaskProjectId) REFERENCES dbo.mm_TaskProject (Id) ON DELETE CASCADE
);
GO

CREATE TABLE dbo.mm_TaskCompletionPhoto
(
    Id            BIGINT         NOT NULL IDENTITY(1,1) CONSTRAINT PK_mm_TaskCompletionPhoto PRIMARY KEY,
    TaskId        BIGINT         NOT NULL,
    RelativePath  NVARCHAR(512)  NOT NULL,
    FileName      NVARCHAR(256)  NULL,
    CreatedAt     DATETIME2(3)   NOT NULL CONSTRAINT DF_mm_TaskCompletionPhoto_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_mm_TaskCompletionPhoto_Task FOREIGN KEY (TaskId) REFERENCES dbo.mm_Task (Id) ON DELETE CASCADE
);
GO

INSERT INTO dbo.mm_SchemaVersion (Version, Description)
VALUES (N'2026.11.05.1', N'Initial MorningMeetingV2 schema');
GO

PRINT N'MorningMeetingV2 schema created successfully.';
GO
