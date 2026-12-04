using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Application.ViewModels;

public class IdRequestVm
{
    public long Id { get; set; }
}

public class LineVm
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}

public class LineGroupVm
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}

public class LineGroupLineVm
{
    public long Id { get; set; }
    public long LineGroupId { get; set; }
    public long LineId { get; set; }
}

public class MonthlyTargetVm
{
    public long Id { get; set; }
    public long LineGroupId { get; set; }
    public long TemplateId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int TargetCount { get; set; }
    public string? Remark { get; set; }
}

public class StatsMonthVm
{
    public long LineGroupId { get; set; }
    public string LineGroupName { get; set; } = "";
    public long TemplateId { get; set; }
    public string TemplateName { get; set; } = "";
    public int Year { get; set; }
    public int Month { get; set; }
    public int TargetCount { get; set; }
    public int ActualCount { get; set; }
    public int InProgressCount { get; set; }

    public string AchievementRateText =>
        TargetCount <= 0
            ? ""
            : Math.Round(ActualCount * 100.0 / TargetCount).ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public class StatsQueryVm
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<long> LineGroupIds { get; set; } = [];
    public List<long> TemplateIds { get; set; } = [];
}

public class ChartStatsQueryVm
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<long> LineGroupIds { get; set; } = [];
    public List<long> TemplateIds { get; set; } = [];
}

public class ChartBarVm
{
    public long Id { get; set; }
    public string Label { get; set; } = "";
    public int Completed { get; set; }
    public int Target { get; set; }
}

public class ChartStatsVm
{
    public int TargetTotal { get; set; }
    public int CompletedCount { get; set; }
    public int InProgressCount { get; set; }
    public bool TrendByLineGroup { get; set; }
    public List<ChartBarVm> Trend { get; set; } = [];
    public List<ChartBarVm> LineGroups { get; set; } = [];
    public List<ChartBarVm> Templates { get; set; } = [];
    public List<ChartBarVm> Projects { get; set; } = [];
}

public class ProjectVm
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsPublic { get; set; }
    public bool IsActive { get; set; } = true;
    public ProjectDisplayKind DisplayKind { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public int SortOrder { get; set; }
    public string? Remark { get; set; }
    public string? ContentHtml { get; set; }
}

public class ProjectContentVm
{
    public long ProjectId { get; set; }
    public string? ContentHtml { get; set; }
}

public class ProjectImageVm
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string RelativePath { get; set; } = "";
    public string FileName { get; set; } = "";
    public int SortOrder { get; set; }
}

public class ProjectIdRequestVm
{
    public long ProjectId { get; set; }
}

public class TemplateVm
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool IsPublic { get; set; }
    public int Version { get; set; } = 1;
    public string? Remark { get; set; }
    public long? SourcePublicTemplateId { get; set; }
    public List<TemplateProjectVm> Projects { get; set; } = [];

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "未命名模板" : Name.Trim();
}

public class PublicTemplateProjectCheckVm
{
    public long ProjectId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public bool IsChecked { get; set; }
}

public class SavePublicTemplateProjectsVm
{
    public long TemplateId { get; set; }
    public List<long> ProjectIds { get; set; } = [];
}

public class TemplateProjectVm
{
    public long Id { get; set; }
    public long TemplateId { get; set; }
    public long ProjectId { get; set; }
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool CanChangeProject { get; set; } = true;
}

public class TemplateProjectImageVm
{
    public long Id { get; set; }
    public long TemplateProjectId { get; set; }
    public string RelativePath { get; set; } = "";
    public string FileName { get; set; } = "";
    public int SortOrder { get; set; }
}

public class TemplateProjectIdRequestVm
{
    public long TemplateProjectId { get; set; }
}

public class TemplatePreviewRequestVm
{
    public long TemplateId { get; set; }
    public string? LineGroupName { get; set; }
    public DateOnly? SampleTaskDate { get; set; }
}

public class UserAdminVm
{
    public long Id { get; set; }
    public string EmployeeNo { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? NewPassword { get; set; }
    public bool IsActive { get; set; } = true;
    public List<string> Roles { get; set; } = [];
    public List<long> LineGroupIds { get; set; } = [];
}

public class LineGroupAccountVm
{
    public long Id { get; set; }
    public string LoginName { get; set; } = "";
    public string? NewPassword { get; set; }
    public long LineGroupId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class DeleteIdsRequestVm
{
    public List<long> Ids { get; set; } = [];
}
