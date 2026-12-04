using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Api.Controllers;

[Authorize]
public class TemplatesController(IMasterDataService master, IConfiguration config) : ApiControllerBase
{
    [HttpPost("projects/selectable")]
    public async Task<ActionResult<ApiResult<List<ProjectVm>>>> ListSelectableProjects(CancellationToken ct) =>
        OkResult(await master.ListSelectableProjectsAsync(ct));

    [HttpPost("projects/images")]
    public async Task<ActionResult<ApiResult<List<ProjectImageVm>>>> ListProjectImages([FromBody] ProjectIdRequestVm request, CancellationToken ct) =>
        OkResult(await master.ListProjectImagesAsync(request.ProjectId, ct));

    [HttpPost("projects/content")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveProjectContent([FromBody] ProjectContentVm request, CancellationToken ct)
    {
        await master.SaveProjectContentAsync(request.ProjectId, request.ContentHtml, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("templates/list")]
    public async Task<ActionResult<ApiResult<List<TemplateVm>>>> ListTemplates(CancellationToken ct) =>
        OkResult(await master.ListTemplatesAsync(GetUserId(), ct));

    [HttpPost("templates/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveTemplates([FromBody] List<TemplateVm> rows, CancellationToken ct)
    {
        await master.SaveTemplatesAsync(GetUserId(), rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("templates/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteTemplates([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteTemplatesAsync(GetUserId(), request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("templates/preview")]
    public async Task<ActionResult<ApiResult<TaskPreviewVm>>> PreviewTemplate([FromBody] TemplatePreviewRequestVm request, CancellationToken ct) =>
        OkResult(await master.GetTemplatePreviewAsync(GetUserId(), request, config["Urls"], ct));

    [HttpPost("template-projects/list")]
    public async Task<ActionResult<ApiResult<List<TemplateProjectVm>>>> ListTemplateProjects([FromBody] IdRequestVm request, CancellationToken ct) =>
        OkResult(await master.ListTemplateProjectsAsync(GetUserId(), request.Id, ct));

    [HttpPost("template-projects/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveTemplateProjects([FromBody] List<TemplateProjectVm> rows, CancellationToken ct)
    {
        await master.SaveTemplateProjectsAsync(GetUserId(), rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("template-projects/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteTemplateProjects([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteTemplateProjectsAsync(GetUserId(), request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("template-project-images/list")]
    public async Task<ActionResult<ApiResult<List<TemplateProjectImageVm>>>> ListTemplateProjectImages([FromBody] TemplateProjectIdRequestVm request, CancellationToken ct) =>
        OkResult(await master.ListTemplateProjectImagesAsync(GetUserId(), request.TemplateProjectId, ct));

    [HttpPost("template-project-images/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SaveTemplateProjectImages([FromBody] List<TemplateProjectImageVm> rows, CancellationToken ct)
    {
        await master.SaveTemplateProjectImagesAsync(GetUserId(), rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("template-project-images/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeleteTemplateProjectImages([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeleteTemplateProjectImagesAsync(GetUserId(), request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("templates/public/list")]
    public async Task<ActionResult<ApiResult<List<TemplateVm>>>> ListPublicTemplates(CancellationToken ct) =>
        OkResult(await master.ListPublicTemplatesAsync(ct));

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("templates/public/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SavePublicTemplates([FromBody] List<TemplateVm> rows, CancellationToken ct)
    {
        await master.SavePublicTemplatesAsync(GetUserId(), rows, ct);
        return OkResult(new EmptyResultVm());
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("templates/public/delete")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> DeletePublicTemplates([FromBody] DeleteIdsRequestVm request, CancellationToken ct)
    {
        await master.DeletePublicTemplatesAsync(request.Ids, ct);
        return OkResult(new EmptyResultVm());
    }

    [HttpPost("templates/public/projects/list")]
    public async Task<ActionResult<ApiResult<List<PublicTemplateProjectCheckVm>>>> ListPublicTemplateProjects([FromBody] IdRequestVm request, CancellationToken ct) =>
        OkResult(await master.ListPublicTemplateProjectsAsync(request.Id, ct));

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("templates/public/projects/save")]
    public async Task<ActionResult<ApiResult<EmptyResultVm>>> SavePublicTemplateProjects([FromBody] SavePublicTemplateProjectsVm request, CancellationToken ct)
    {
        await master.SavePublicTemplateProjectsAsync(request.TemplateId, request.ProjectIds, ct);
        return OkResult(new EmptyResultVm());
    }

    private long GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.TryParse(sub, out var id) ? id : 0;
    }
}
