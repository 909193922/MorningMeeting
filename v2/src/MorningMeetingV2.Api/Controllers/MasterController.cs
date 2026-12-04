using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Api.Controllers;

[Authorize]
public class MasterController(IMasterDataService master) : ApiControllerBase
{
    [HttpPost("lines/list")]
    public async Task<ActionResult<ApiResult<List<LineVm>>>> ListLines(CancellationToken ct) =>
        OkResult(await master.ListLinesAsync(ct));

    [HttpPost("lines/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveLines([FromBody] List<LineVm> rows, CancellationToken ct)
    {
        await master.SaveLinesAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("lines/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteLines([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteLinesAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("line-groups/list")]
    public async Task<ActionResult<ApiResult<List<LineGroupVm>>>> ListLineGroups(CancellationToken ct) =>
        OkResult(await master.ListLineGroupsAsync(ct));

    [HttpPost("line-groups/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveLineGroups([FromBody] List<LineGroupVm> rows, CancellationToken ct)
    {
        await master.SaveLineGroupsAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("line-groups/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteLineGroups([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteLineGroupsAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("monthly-targets/list")]
    public async Task<ActionResult<ApiResult<List<MonthlyTargetVm>>>> ListTargets(CancellationToken ct) =>
        OkResult(await master.ListMonthlyTargetsAsync(ct));

    [HttpPost("monthly-targets/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveTargets([FromBody] List<MonthlyTargetVm> rows, CancellationToken ct)
    {
        await master.SaveMonthlyTargetsAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("monthly-targets/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteTargets([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteMonthlyTargetsAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("stats/monthly")]
    public async Task<ActionResult<ApiResult<List<StatsMonthVm>>>> MonthlyStats([FromBody] StatsQueryVm query, CancellationToken ct) =>
        OkResult(await master.GetMonthlyStatsAsync(query, ct));

    [HttpPost("stats/chart")]
    public async Task<ActionResult<ApiResult<ChartStatsVm>>> ChartStats([FromBody] ChartStatsQueryVm query, CancellationToken ct) =>
        OkResult(await master.GetChartStatsAsync(query, ct));

    [HttpPost("stats/templates")]
    public async Task<ActionResult<ApiResult<List<TemplateVm>>>> ChartTemplates(CancellationToken ct) =>
        OkResult(await master.ListAllTemplatesAsync(ct));

    [HttpPost("line-group-lines/list")]
    public async Task<ActionResult<ApiResult<List<LineGroupLineVm>>>> ListLineGroupLines(CancellationToken ct) =>
        OkResult(await master.ListLineGroupLinesAsync(ct));

    [HttpPost("line-group-lines/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveLineGroupLines([FromBody] List<LineGroupLineVm> rows, CancellationToken ct)
    {
        await master.SaveLineGroupLinesAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("line-group-lines/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteLineGroupLines([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteLineGroupLinesAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("users/list")]
    public async Task<ActionResult<ApiResult<List<UserAdminVm>>>> ListUsers(CancellationToken ct) =>
        OkResult(await master.ListUsersAsync(ct));

    [HttpPost("users/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveUsers([FromBody] List<UserAdminVm> rows, CancellationToken ct)
    {
        await master.SaveUsersAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("line-group-accounts/list")]
    public async Task<ActionResult<ApiResult<List<LineGroupAccountVm>>>> ListAccounts(CancellationToken ct) =>
        OkResult(await master.ListLineGroupAccountsAsync(ct));

    [HttpPost("line-group-accounts/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveAccounts([FromBody] List<LineGroupAccountVm> rows, CancellationToken ct)
    {
        await master.SaveLineGroupAccountsAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("projects/list")]
    public async Task<ActionResult<ApiResult<List<ProjectVm>>>> ListProjects(CancellationToken ct) =>
        OkResult(await master.ListProjectsAsync(ct));

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("projects/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveProjects([FromBody] List<ProjectVm> rows, CancellationToken ct)
    {
        await master.SaveProjectsAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("projects/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteProjects([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteProjectsAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("project-images/list")]
    public async Task<ActionResult<ApiResult<List<ProjectImageVm>>>> ListProjectImages([FromBody] ProjectIdRequestVm request, CancellationToken ct) =>
        OkResult(await master.ListProjectImagesAsync(request.ProjectId, ct));

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("project-images/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveProjectImages([FromBody] List<ProjectImageVm> rows, CancellationToken ct)
    {
        await master.SaveProjectImagesAsync(rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("project-images/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteProjectImages([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteProjectImagesAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }
}
