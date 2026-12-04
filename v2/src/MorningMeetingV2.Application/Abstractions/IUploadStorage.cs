namespace MorningMeetingV2.Application.Abstractions;

public interface IUploadStorage
{
    Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct = default);
    string GetRelativePath(string storedFileName);
}
