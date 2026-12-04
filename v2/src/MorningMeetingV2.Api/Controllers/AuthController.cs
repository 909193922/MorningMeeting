using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Api.Controllers;

public class AuthController(IAuthService auth) : ApiControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<ApiResult<LoginResultVm>>> Login([FromBody] LoginRequestVm request, CancellationToken ct) =>
        OkResult(await auth.LoginAsync(request, ct));
}
