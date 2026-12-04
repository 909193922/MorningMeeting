using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Api.Controllers;

[Authorize(Roles = "Display,Admin,Leader")]
[Route("api/display")]
public class DisplayController(IDisplayService display) : ApiControllerBase
{
    [HttpPost("summary")]
    public async Task<ActionResult<ApiResult<DisplaySummaryVm>>> Summary([FromBody] DisplaySummaryRequestVm request, CancellationToken ct) =>
        OkResult(await display.GetSummaryAsync(request, ct));

    [HttpPost("line-group-tasks")]
    public async Task<ActionResult<ApiResult<List<TaskListItemVm>>>> LineGroupTasks([FromBody] DisplayTasksRequestVm request, CancellationToken ct) =>
        OkResult(await display.GetTasksAsync(request, ct));
}
