using SqlSugar;

namespace MorningMeetingV2.Infrastructure;

public static class DbSchema
{
    public static async Task EnsureAsync(ISqlSugarClient db)
    {
        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_Template', 'GroupName') IS NOT NULL
                ALTER TABLE dbo.mm_Template DROP COLUMN GroupName;
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_Template', 'IsPublic') IS NULL
                ALTER TABLE dbo.mm_Template ADD IsPublic BIT NOT NULL
                    CONSTRAINT DF_mm_Template_IsPublic DEFAULT (0);
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_Template', 'SourcePublicTemplateId') IS NULL
                ALTER TABLE dbo.mm_Template ADD SourcePublicTemplateId BIGINT NULL;
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_LineGroupMonthlyTarget', 'TemplateId') IS NULL
                ALTER TABLE dbo.mm_LineGroupMonthlyTarget ADD TemplateId BIGINT NULL;
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_mm_LineGroupMonthlyTarget_Group')
                ALTER TABLE dbo.mm_LineGroupMonthlyTarget DROP CONSTRAINT FK_mm_LineGroupMonthlyTarget_Group;
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_Task', 'MappedDate') IS NULL
                ALTER TABLE dbo.mm_Task ADD MappedDate DATE NULL;
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_Project', 'ContentHtml') IS NULL
                ALTER TABLE dbo.mm_Project ADD ContentHtml NVARCHAR(MAX) NULL;
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_Project', 'ExpiresOn') IS NULL
                ALTER TABLE dbo.mm_Project ADD ExpiresOn DATE NULL;

            IF COL_LENGTH('dbo.mm_Project', 'DisplayKind') IS NULL
                ALTER TABLE dbo.mm_Project ADD DisplayKind TINYINT NOT NULL
                    CONSTRAINT DF_mm_Project_DisplayKind DEFAULT (0);

            IF COL_LENGTH('dbo.mm_Template', 'OwnerUserId') IS NULL
                ALTER TABLE dbo.mm_Template ADD OwnerUserId BIGINT NULL;

            IF COL_LENGTH('dbo.mm_Task', 'TemplateName') IS NULL
                ALTER TABLE dbo.mm_Task ADD TemplateName NVARCHAR(128) NOT NULL
                    CONSTRAINT DF_mm_Task_TemplateName DEFAULT (N'');

            IF COL_LENGTH('dbo.mm_Task', 'LineGroupName') IS NULL
                ALTER TABLE dbo.mm_Task ADD LineGroupName NVARCHAR(128) NOT NULL
                    CONSTRAINT DF_mm_Task_LineGroupName DEFAULT (N'');

            IF COL_LENGTH('dbo.mm_Task', 'CreatedByName') IS NULL
                ALTER TABLE dbo.mm_Task ADD CreatedByName NVARCHAR(64) NOT NULL
                    CONSTRAINT DF_mm_Task_CreatedByName DEFAULT (N'');
            """);

        await db.Ado.ExecuteCommandAsync("""
            UPDATE t
            SET OwnerUserId = u.Id
            FROM dbo.mm_Template t
            INNER JOIN dbo.mm_AppUser u ON u.EmployeeNo = N'admin'
            WHERE t.OwnerUserId IS NULL;

            UPDATE t
            SET OwnerUserId = r.UserId
            FROM dbo.mm_Template t
            CROSS APPLY (
                SELECT TOP 1 UserId FROM dbo.mm_UserRole WHERE Role = N'Admin' ORDER BY UserId
            ) r
            WHERE t.OwnerUserId IS NULL;

            UPDATE t SET TemplateName = tpl.Name
            FROM dbo.mm_Task t
            INNER JOIN dbo.mm_Template tpl ON tpl.Id = t.TemplateId
            WHERE t.TemplateName = N'';

            UPDATE t SET LineGroupName = g.Name
            FROM dbo.mm_Task t
            INNER JOIN dbo.mm_LineGroup g ON g.Id = t.LineGroupId
            WHERE t.LineGroupName = N'';

            UPDATE t SET CreatedByName = u.DisplayName
            FROM dbo.mm_Task t
            INNER JOIN dbo.mm_AppUser u ON u.Id = t.CreatedByUserId
            WHERE t.CreatedByName = N'';
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF NOT EXISTS (SELECT 1 FROM dbo.mm_Template WHERE OwnerUserId IS NULL)
               AND EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'dbo.mm_Template') AND name = N'OwnerUserId' AND is_nullable = 1)
                ALTER TABLE dbo.mm_Template ALTER COLUMN OwnerUserId BIGINT NOT NULL;

            IF COL_LENGTH('dbo.mm_Template', 'OwnerUserId') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_mm_Template_Owner')
               AND NOT EXISTS (SELECT 1 FROM dbo.mm_Template WHERE OwnerUserId IS NULL)
                ALTER TABLE dbo.mm_Template ADD CONSTRAINT FK_mm_Template_Owner
                    FOREIGN KEY (OwnerUserId) REFERENCES dbo.mm_AppUser (Id);

            IF EXISTS (
                SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID(N'dbo.mm_Task') AND name = N'TemplateId' AND is_nullable = 0)
            BEGIN
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_mm_Task_Template')
                    ALTER TABLE dbo.mm_Task DROP CONSTRAINT FK_mm_Task_Template;
                ALTER TABLE dbo.mm_Task ALTER COLUMN TemplateId BIGINT NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_mm_Task_Template')
                    ALTER TABLE dbo.mm_Task ADD CONSTRAINT FK_mm_Task_Template
                        FOREIGN KEY (TemplateId) REFERENCES dbo.mm_Template (Id);
            END
            """);

        await db.Ado.ExecuteCommandAsync("""
            IF COL_LENGTH('dbo.mm_TaskProject', 'DisplayKind') IS NULL
                ALTER TABLE dbo.mm_TaskProject ADD DisplayKind TINYINT NOT NULL
                    CONSTRAINT DF_mm_TaskProject_DisplayKind DEFAULT (0);

            IF COL_LENGTH('dbo.mm_TaskProject', 'ContentHtml') IS NULL
                ALTER TABLE dbo.mm_TaskProject ADD ContentHtml NVARCHAR(MAX) NULL;
            """);

        await db.Ado.ExecuteCommandAsync("""
            UPDATE tp
            SET DisplayKind = p.DisplayKind,
                ContentHtml = p.ContentHtml
            FROM dbo.mm_TaskProject tp
            INNER JOIN dbo.mm_Project p ON p.Id = tp.SourceProjectId
            WHERE tp.DisplayKind = 0 AND p.DisplayKind = 1;
            """);
    }
}
