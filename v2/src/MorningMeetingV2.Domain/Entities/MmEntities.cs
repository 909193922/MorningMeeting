using MorningMeetingV2.Domain.Enums;
using SqlSugar;

namespace MorningMeetingV2.Domain.Entities;

[SugarTable("mm_Line")]
public class MmLine
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 64)]
    public string Code { get; set; } = "";

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_LineGroup")]
public class MmLineGroup
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 64)]
    public string Code { get; set; } = "";

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_LineGroupLine")]
public class MmLineGroupLine
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long LineGroupId { get; set; }
    public long LineId { get; set; }
}

[SugarTable("mm_AppUser")]
public class MmAppUser
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 32)]
    public string EmployeeNo { get; set; } = "";

    [SugarColumn(Length = 64)]
    public string DisplayName { get; set; } = "";

    [SugarColumn(Length = 256)]
    public string PasswordHash { get; set; } = "";

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_UserRole")]
public class MmUserRole
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long UserId { get; set; }

    [SugarColumn(Length = 64)]
    public string Role { get; set; } = "";
}

[SugarTable("mm_UserLineGroupScope")]
public class MmUserLineGroupScope
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long UserId { get; set; }
    public long LineGroupId { get; set; }
}

[SugarTable("mm_LineGroupAccount")]
public class MmLineGroupAccount
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 64)]
    public string LoginName { get; set; } = "";

    [SugarColumn(Length = 256)]
    public string PasswordHash { get; set; } = "";

    public long LineGroupId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_LineGroupMonthlyTarget")]
public class MmLineGroupMonthlyTarget
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long LineGroupId { get; set; }

    [SugarColumn(IsNullable = true)]
    public long? TemplateId { get; set; }

    public int Year { get; set; }

    [SugarColumn(ColumnName = "Month")]
    public int Month { get; set; }

    public int TargetCount { get; set; }

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? Remark { get; set; }
}

[SugarTable("mm_Project")]
public class MmProject
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 64)]
    public string Code { get; set; } = "";

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = "";

    public bool IsPublic { get; set; }
    public bool IsActive { get; set; } = true;
    public ProjectDisplayKind DisplayKind { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public int SortOrder { get; set; }

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? Remark { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = "nvarchar(max)")]
    public string? ContentHtml { get; set; }

    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_ProjectImage")]
public class MmProjectImage
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long ProjectId { get; set; }

    [SugarColumn(Length = 512)]
    public string RelativePath { get; set; } = "";

    [SugarColumn(Length = 256)]
    public string FileName { get; set; } = "";

    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_Template")]
public class MmTemplate
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;
    public bool IsPublic { get; set; }
    public int Version { get; set; } = 1;
    public long? OwnerUserId { get; set; }
    public long? SourcePublicTemplateId { get; set; }

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? Remark { get; set; }

    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_TemplateProject")]
public class MmTemplateProject
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long TemplateId { get; set; }
    public long ProjectId { get; set; }
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
}

[SugarTable("mm_TemplateProjectImage")]
public class MmTemplateProjectImage
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long TemplateProjectId { get; set; }

    [SugarColumn(Length = 512)]
    public string RelativePath { get; set; } = "";

    [SugarColumn(Length = 256)]
    public string FileName { get; set; } = "";

    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_Task")]
public class MmTask
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long LineGroupId { get; set; }

    [SugarColumn(Length = 128)]
    public string LineGroupName { get; set; } = "";

    public DateTime TaskDate { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? MappedDate { get; set; }

    public long? TemplateId { get; set; }

    [SugarColumn(Length = 128)]
    public string TemplateName { get; set; } = "";

    public long CreatedByUserId { get; set; }

    [SugarColumn(Length = 64)]
    public string CreatedByName { get; set; } = "";
    public MorningMeetingV2.Domain.Enums.TaskStatus Status { get; set; }

    [SugarColumn(IsNullable = true)]
    public CompletionKind? CompletionKind { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? CompletedAt { get; set; }

    public bool IsOnDisplay { get; set; }
    public DateTime CreatedAt { get; set; }
}

[SugarTable("mm_TaskProject")]
public class MmTaskProject
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long TaskId { get; set; }

    [SugarColumn(IsNullable = true)]
    public long? SourceProjectId { get; set; }

    [SugarColumn(Length = 128)]
    public string Name { get; set; } = "";

    public int SortOrder { get; set; }
    public ProjectDisplayKind DisplayKind { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = "nvarchar(max)")]
    public string? ContentHtml { get; set; }
}

[SugarTable("mm_TaskProjectImage")]
public class MmTaskProjectImage
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long TaskProjectId { get; set; }

    [SugarColumn(Length = 512)]
    public string RelativePath { get; set; } = "";

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? FileName { get; set; }

    public int SortOrder { get; set; }
}

[SugarTable("mm_TaskCompletionPhoto")]
public class MmTaskCompletionPhoto
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    public long TaskId { get; set; }

    [SugarColumn(Length = 512)]
    public string RelativePath { get; set; } = "";

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? FileName { get; set; }

    public DateTime CreatedAt { get; set; }
}
