using System.IO;
using System.Text.Json;

namespace MorningMeetingV2.Desktop.Services;

public static class ServerSettings
{
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MorningMeetingV2",
        "server.json");

    public static string? Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
            if (!doc.RootElement.TryGetProperty("ApiBaseUrl", out var value))
                return null;
            var url = value.GetString()?.Trim();
            return string.IsNullOrWhiteSpace(url) ? null : url;
        }
        catch
        {
            return null;
        }
    }

    public static void Save(string url)
    {
        var dir = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(new Dictionary<string, string> { ["ApiBaseUrl"] = url });
        File.WriteAllText(FilePath, json);
    }
}
