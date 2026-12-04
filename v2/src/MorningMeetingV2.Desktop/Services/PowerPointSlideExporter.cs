using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Office.Core;
using Microsoft.Office.Interop.PowerPoint;
using PowerPointApplication = Microsoft.Office.Interop.PowerPoint.Application;

namespace MorningMeetingV2.Desktop.Services;

public sealed class PowerPointSlideExporter
{
    private const int ExportWidth = 1920;
    private const int ExportHeight = 1080;

    public IReadOnlyList<string> ExportToImages(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("未选择演示文稿。", nameof(filePath));
        if (!File.Exists(filePath))
            throw new FileNotFoundException("找不到演示文稿。", filePath);

        var outputDirectory = CreateOutputDirectory();
        var imagePaths = new List<string>();
        PowerPointApplication? application = null;
        Presentation? presentation = null;
        try
        {
            application = new PowerPointApplication
            {
                Visible = MsoTriState.msoTriStateToggle,
                DisplayAlerts = PpAlertLevel.ppAlertsNone,
            };
            presentation = application.Presentations.Open(
                filePath,
                ReadOnly: MsoTriState.msoTrue,
                Untitled: MsoTriState.msoFalse,
                WithWindow: MsoTriState.msoFalse);

            var slideCount = presentation.Slides.Count;
            if (slideCount == 0)
                throw new InvalidOperationException("演示文稿中没有幻灯片。");

            for (var index = 1; index <= slideCount; index++)
            {
                Slide? slide = null;
                try
                {
                    slide = presentation.Slides[index];
                    var imagePath = Path.Combine(outputDirectory, $"slide_{index:D3}.png");
                    slide.Export(imagePath, "PNG", ExportWidth, ExportHeight);
                    imagePaths.Add(imagePath);
                }
                finally
                {
                    if (slide != null)
                        Marshal.ReleaseComObject(slide);
                }
            }

            return imagePaths;
        }
        finally
        {
            try
            {
                if (presentation != null)
                {
                    presentation.Close();
                    Marshal.ReleaseComObject(presentation);
                }
            }
            catch
            {
                // PowerPoint may already have closed the presentation.
            }

            try
            {
                if (application != null)
                {
                    application.Quit();
                    Marshal.ReleaseComObject(application);
                }
            }
            catch
            {
                // Quit can fail if PowerPoint was closed by the user.
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    private static string CreateOutputDirectory()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MorningMeetingV2",
            "ppt-slides",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
