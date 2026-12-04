using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Api.Controllers;

[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Leader)]
public class LeaderController(IMasterDataService master) : ApiControllerBase
{
    [HttpPost("templates/list-active")]
    public async Task<ActionResult<ApiResult<List<TemplateVm>>>> ListActiveTemplates(CancellationToken ct) =>
        OkResult(await master.ListActiveTemplatesAsync(GetUserId(), ct));

    private long GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.TryParse(sub, out var id) ? id : 0;
    }
}
