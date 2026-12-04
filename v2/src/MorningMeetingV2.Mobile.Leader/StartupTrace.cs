using System.Text;

namespace MorningMeetingV2.Mobile.Leader;

internal static class StartupTrace
{
    public static void Write(string hypothesisId, string location, string message, string? detail = null)
    {
        // #region agent log
        try
        {
            var line =
                "{\"sessionId\":\"eaf552\",\"hypothesisId\":\"" + Esc(hypothesisId) +
                "\",\"location\":\"" + Esc(location) +
                "\",\"message\":\"" + Esc(message) +
                "\",\"data\":{\"detail\":\"" + Esc(detail) +
                "\"},\"timestamp\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}";
            Android.Util.Log.Error("MMDBG", line);
            try
            {
                var dir = Android.App.Application.Context?.CacheDir?.AbsolutePath;
                if (!string.IsNullOrEmpty(dir))
                    File.AppendAllText(Path.Combine(dir, "debug-eaf552.log"), line + "\n");
            }
            catch
            {
                // Cache dir may be unavailable before the application context exists.
            }

            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(400) };
                using var req = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:7579/ingest/d26e445f-0f1c-4938-82c1-91892b148e6f");
                req.Headers.TryAddWithoutValidation("X-Debug-Session-Id", "eaf552");
                req.Content = new StringContent(line, Encoding.UTF8, "application/json");
                http.Send(req);
            }
            catch
            {
                // The device can only reach this when USB reverse is active.
            }
        }
        catch
        {
            // Tracing must not replace the original crash.
        }
        // #endregion
    }

    private static string Esc(string? value) =>
        (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
}
