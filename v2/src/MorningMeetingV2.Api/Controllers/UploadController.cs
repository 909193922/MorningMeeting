using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Api.Controllers;

[Authorize]
public class UploadController(IUploadStorage storage) : ApiControllerBase
{
    [HttpPost("file")]
    [RequestSizeLimit(20_000_000)]
    public async Task<ActionResult<ApiResult<UploadResultVm>>> Upload(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
            return BadRequest(ApiResult<UploadResultVm>.Fail("空文件。", "empty_file"));

        await using var stream = file.OpenReadStream();
        var stored = await storage.SaveAsync(stream, file.FileName, ct);
        var relative = storage.GetRelativePath(stored);
        return OkResult(new UploadResultVm { RelativePath = relative, FileName = file.FileName });
    }
}
