using System.IO;
using System.Xml.Linq;

namespace MorningMeetingV2.Desktop.Services;

public static class ClickOnceVersion
{
    public static string Text
    {
        get
        {
            var version = TryRead();
            return version is null ? "未通过 ClickOnce 安装" : "版本 " + version;
        }
    }

    private static string? TryRead()
    {
        try
        {
            var manifest = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.manifest").FirstOrDefault();
            if (manifest is null)
                return null;
            var identity = XDocument.Load(manifest)
                .Descendants()
                .FirstOrDefault(e => e.Name.LocalName == "assemblyIdentity");
            var version = identity?.Attribute("version")?.Value;
            return string.IsNullOrWhiteSpace(version) ? null : version;
        }
        catch
        {
            return null;
        }
    }
}
