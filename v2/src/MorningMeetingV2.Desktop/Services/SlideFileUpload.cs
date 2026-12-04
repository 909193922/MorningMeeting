using System.IO;
using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Desktop.Services;

public static class SlideFileUpload
{
    public const string FileFilter = "图片和演示文稿|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.pptx;*.ppt;*.ppsx|图片|*.jpg;*.jpeg;*.png;*.webp;*.gif|PowerPoint|*.pptx;*.ppt;*.ppsx";

    private static readonly string[] PresentationExtensions = [".ppt", ".pptx", ".ppsx"];

    public static bool IsPresentation(string filePath) =>
        PresentationExtensions.Contains(Path.GetExtension(filePath), StringComparer.OrdinalIgnoreCase);

    public static async Task<List<UploadResultVm>> UploadAsync(ApiClient api, string filePath, CancellationToken ct = default)
    {
        if (!IsPresentation(filePath))
            return [await api.UploadFileAsync(filePath, ct)];

        IReadOnlyList<string> slides = await Task.Run(() => new PowerPointSlideExporter().ExportToImages(filePath), ct);
        var uploaded = new List<UploadResultVm>(slides.Count);
        try
        {
            foreach (var slide in slides)
                uploaded.Add(await api.UploadFileAsync(slide, ct));
            return uploaded;
        }
        finally
        {
            if (slides.Count > 0)
            {
                var directory = Path.GetDirectoryName(slides[0]);
                if (!string.IsNullOrEmpty(directory))
                {
                    try { Directory.Delete(directory, true); }
                    catch { /* Temporary slide files can be removed later. */ }
                }
            }
        }
    }
}
