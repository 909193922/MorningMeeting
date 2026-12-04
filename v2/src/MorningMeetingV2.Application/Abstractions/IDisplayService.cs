using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Application.Abstractions;

public interface IDisplayService
{
    Task<DisplaySummaryVm> GetSummaryAsync(DisplaySummaryRequestVm request, CancellationToken ct = default);
    Task<List<TaskListItemVm>> GetTasksAsync(DisplayTasksRequestVm request, CancellationToken ct = default);
}
