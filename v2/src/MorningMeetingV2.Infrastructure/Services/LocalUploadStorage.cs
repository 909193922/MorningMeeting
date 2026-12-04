using Microsoft.AspNetCore.Hosting;
using MorningMeetingV2.Application.Abstractions;

namespace MorningMeetingV2.Infrastructure.Services;

public class LocalUploadStorage(IWebHostEnvironment env) : IUploadStorage
{
    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        var safe = Path.GetFileName(fileName);
        var stored = $"{Guid.NewGuid():N}_{safe}";
        var dir = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(dir);
        var full = Path.Combine(dir, stored);
        await using var fs = File.Create(full);
        await content.CopyToAsync(fs, ct);
        return stored;
    }

    public string GetRelativePath(string storedFileName) => $"uploads/{storedFileName}";
}
