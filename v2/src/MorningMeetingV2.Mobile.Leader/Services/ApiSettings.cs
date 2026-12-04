using System.Text.Json;

namespace MorningMeetingV2.Mobile.Leader.Services;

public static class ApiSettings
{
    public const string PreferenceKey = "api_base_url";

    public static string LoadSavedOrDefault()
    {
        var saved = Preferences.Default.Get(PreferenceKey, "");
        return string.IsNullOrWhiteSpace(saved) ? ReadPackagedBaseUrl() : saved.Trim();
    }

    public static void Save(string url) =>
        Preferences.Default.Set(PreferenceKey, url.Trim());

    private static string ReadPackagedBaseUrl()
    {
        try
        {
            using var stream = FileSystem.OpenAppPackageFileAsync("appsettings.json").GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.TryGetProperty("ApiBaseUrl", out var value))
            {
                var url = value.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(url))
                    return url;
            }
        }
        catch
        {
            // The packaged file is the factory default. If it cannot be read, keep a local fallback.
        }

        return "http://127.0.0.1:5024";
    }
}
