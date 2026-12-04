using MorningMeetingV2.Domain.Enums;
using DomainTaskStatus = MorningMeetingV2.Domain.Enums.TaskStatus;

namespace MorningMeetingV2.Application.ViewModels;

public class CreateTaskRequestVm
{
    public long LineGroupId { get; set; }
    public DateOnly TaskDate { get; set; }
    public long TemplateId { get; set; }
}

public class CreateTaskResponseVm
{
    public long Id { get; set; }
}

public class EmptyResultVm
{
}

public class TaskListItemVm
{
    public long Id { get; set; }
    public long LineGroupId { get; set; }
    public string LineGroupName { get; set; } = "";
    public DateOnly TaskDate { get; set; }
    public DateOnly? MappedDate { get; set; }
    public DomainTaskStatus Status { get; set; }
    public bool IsOnDisplay { get; set; }
    public string TemplateName { get; set; } = "";
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public bool CanDelete => Status != DomainTaskStatus.Completed;

    public string StatusText => Status == DomainTaskStatus.Completed ? "已完成" : "进行中";

    public string CreatedAtText
    {
        get
        {
            if (CreatedAt == default)
                return "";
            var utc = CreatedAt.Kind == DateTimeKind.Utc
                ? CreatedAt
                : DateTime.SpecifyKind(CreatedAt, DateTimeKind.Utc);
            return utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        }
    }
}

public class TaskPreviewVm
{
    public long TaskId { get; set; }
    public DateOnly TaskDate { get; set; }
    public DateOnly? MappedDate { get; set; }
    public string LineGroupName { get; set; } = "";
    public DomainTaskStatus Status { get; set; }
    public bool IsOnDisplay { get; set; }
    public List<TaskPreviewProjectVm> Projects { get; set; } = [];
}

public class TaskPreviewProjectVm
{
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public ProjectDisplayKind DisplayKind { get; set; }
    public string DisplayKindText => DisplayKind == ProjectDisplayKind.Text ? "正文" : "图片";
    public string? ContentHtml { get; set; }
    public List<string> ImageUrls { get; set; } = [];
}

public class CompleteTrainingRequestVm
{
    public long TaskId { get; set; }
}

public class CompletePhotoRequestVm
{
    public long TaskId { get; set; }
    public List<string> RelativePaths { get; set; } = [];
}

public class SetOnDisplayRequestVm
{
    public long TaskId { get; set; }
}

public class SetReviewRequestVm
{
    public long TaskId { get; set; }
    public DateOnly ReviewDate { get; set; }
}

public class ClientUiVm
{
    public double ProjectButtonMaxWidth { get; set; }
}

public class TaskQueryVm
{
    public long? UserId { get; set; }
    public long? LineId { get; set; }
    public List<long>? LineGroupIds { get; set; }
    public List<long>? UserIds { get; set; }
    public List<long>? ProjectIds { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

public class DisplaySummaryRequestVm
{
    public long LineGroupId { get; set; }
    public DateOnly TaskDate { get; set; }
}

public class DisplaySummaryVm
{
    public int InProgressCount { get; set; }
    public long? OnDisplayTaskId { get; set; }
}

public class DisplayTasksRequestVm
{
    public long LineGroupId { get; set; }
    public DateOnly TaskDate { get; set; }
}
