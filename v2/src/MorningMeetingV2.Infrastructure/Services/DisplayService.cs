using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;
using DomainTaskStatus = MorningMeetingV2.Domain.Enums.TaskStatus;
using SqlSugar;
using MorningMeetingV2.Domain.Entities;

namespace MorningMeetingV2.Infrastructure.Services;

public class DisplayService(ISqlSugarClient db, ITaskService taskService) : IDisplayService
{
    public async Task<DisplaySummaryVm> GetSummaryAsync(DisplaySummaryRequestVm request, CancellationToken ct = default)
    {
        var date = request.TaskDate.ToDateTime(TimeOnly.MinValue);
        var inProgress = await db.Queryable<MmTask>()
            .Where(t => t.LineGroupId == request.LineGroupId && t.TaskDate == date && t.Status == DomainTaskStatus.InProgress)
            .CountAsync();

        var onDisplayIds = await db.Queryable<MmTask>()
            .Where(t => t.LineGroupId == request.LineGroupId && t.TaskDate == date && t.IsOnDisplay)
            .Select(t => t.Id)
            .Take(1)
            .ToListAsync();

        return new DisplaySummaryVm
        {
            InProgressCount = inProgress,
            OnDisplayTaskId = onDisplayIds.Count > 0 ? onDisplayIds[0] : null
        };
    }

    public async Task<List<TaskListItemVm>> GetTasksAsync(DisplayTasksRequestVm request, CancellationToken ct = default)
    {
        var list = await taskService.QueryTasksAsync(new TaskQueryVm
        {
            DateFrom = request.TaskDate,
            DateTo = request.TaskDate
        }, ct);

        return list.Where(x => x.LineGroupId == request.LineGroupId && x.TaskDate == request.TaskDate)
            .OrderByDescending(x => x.IsOnDisplay)
            .ThenByDescending(x => x.Id)
            .ToList();
    }
}
