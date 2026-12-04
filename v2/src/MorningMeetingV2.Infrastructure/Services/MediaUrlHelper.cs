namespace MorningMeetingV2.Infrastructure.Services;

public static class MediaUrlHelper
{
    public static string ToUrl(string? baseUrl, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            return "/" + relativePath.TrimStart('/');
        return baseUrl.TrimEnd('/') + "/" + relativePath.TrimStart('/');
    }
}
