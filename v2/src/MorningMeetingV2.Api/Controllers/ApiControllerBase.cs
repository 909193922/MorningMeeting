using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;

namespace MorningMeetingV2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<ApiResult<T>> OkResult<T>(T data) => Ok(ApiResult<T>.Ok(data));
}
