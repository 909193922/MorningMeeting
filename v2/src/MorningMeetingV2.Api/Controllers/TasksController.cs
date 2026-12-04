using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Api.Controllers;

[Authorize]
public class TasksController(ITaskService tasks, IConfiguration config) : ApiControllerBase
{
    [HttpPost("create")]
    public async Task<ActionResult<ApiResult<CreateTaskResponseVm>>> Create([FromBody] CreateTaskRequestVm request, CancellationToken ct)
    {
        var userId = GetUserId();
        var id = await tasks.CreateTaskAsync(userId, request, ct);
        return OkResult(new CreateTaskResponseVm { Id = id });
    }

    [HttpPost("get")]
    public async Task<ActionResult<ApiResult<TaskPreviewVm>>> Get([FromBody] IdRequestVm request, CancellationToken ct)
    {
        var baseUrl = config["Urls"];
        return OkResult(await tasks.GetTaskPreviewAsync(request.Id, baseUrl, ct));
    }

    [HttpPost("query")]
    public async Task<ActionResult<ApiResult<List<TaskListItemVm>>>> Query([FromBody] TaskQueryVm query, CancellationToken ct) =>
        OkResult(await tasks.QueryTasksAsync(query, ct));

    [HttpPost("complete-training")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> CompleteTraining([FromBody] CompleteTrainingRequestVm request, CancellationToken ct)
    {
        await tasks.CompleteTrainingAsync(GetUserId(), request.TaskId, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("complete-with-photo")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> CompleteWithPhoto([FromBody] CompletePhotoRequestVm request, CancellationToken ct)
    {
        await tasks.CompleteWithPhotoAsync(GetUserId(), request, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> Delete([FromBody] IdRequestVm request, CancellationToken ct)
    {
        await tasks.DeleteTaskAsync(request.Id, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("set-review")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SetReview([FromBody] SetReviewRequestVm request, CancellationToken ct)
    {
        await tasks.SetReviewAsync(request.TaskId, request.ReviewDate, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("set-on-display")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SetOnDisplay([FromBody] SetOnDisplayRequestVm request, CancellationToken ct)
    {
        await tasks.SetOnDisplayAsync(GetUserId(), request.TaskId, ct);
        return OkResult(new EmptyResultVm());
    }

    private long GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.TryParse(sub, out var id) ? id : 0;
    }
}
