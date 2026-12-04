using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Api.Controllers;

[AllowAnonymous]
public class ClientUiController(IConfiguration config) : ApiControllerBase
{
    [HttpGet("/api/client-ui")]
    public ActionResult<ApiResult<ClientUiVm>> Get()
    {
        var width = config.GetValue("ClientUi:ProjectButtonMaxWidth", 160d);
        if (width <= 0)
            width = 160;
        return OkResult(new ClientUiVm { ProjectButtonMaxWidth = width });
    }
}
