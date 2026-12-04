using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Application.Abstractions;

public interface ITaskService
{
    Task<long> CreateTaskAsync(long userId, CreateTaskRequestVm request, CancellationToken ct = default);
    Task<TaskPreviewVm> GetTaskPreviewAsync(long taskId, string? publicBaseUrl, CancellationToken ct = default);
    Task CompleteTrainingAsync(long userId, long taskId, CancellationToken ct = default);
    Task CompleteWithPhotoAsync(long userId, CompletePhotoRequestVm request, CancellationToken ct = default);
    Task SetOnDisplayAsync(long userId, long taskId, CancellationToken ct = default);
    Task DeleteTaskAsync(long taskId, CancellationToken ct = default);
    Task SetReviewAsync(long taskId, DateOnly reviewDate, CancellationToken ct = default);
    Task<List<TaskListItemVm>> QueryTasksAsync(TaskQueryVm query, CancellationToken ct = default);
}
