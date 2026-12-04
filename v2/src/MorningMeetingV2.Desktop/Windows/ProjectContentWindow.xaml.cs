using System.IO;
using System.Text.Json;
using System.Windows;
using HandyControl.Controls;
using Microsoft.Web.WebView2.Core;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.Windows;

public partial class ProjectContentWindow
{
    private const string PreviewPage = """
        <!DOCTYPE html>
        <html>
        <head>
        <meta charset="utf-8">
        <style>
          html, body { margin: 0; background: #fff; }
          #view {
            box-sizing: border-box;
            min-height: 100vh;
            padding: 12px;
            font-family: "Microsoft YaHei", sans-serif;
            font-size: 14px;
            line-height: 1.6;
          }
          #view img { max-width: 100%; height: auto; }
        </style>
        </head>
        <body>
        <div id="view"></div>
        <script>
        function setHtml(html) { document.getElementById('view').innerHTML = html || ''; }
        </script>
        </body>
        </html>
        """;

    private readonly TaskPreviewProjectVm _project;

    public ProjectContentWindow(TaskPreviewProjectVm project)
    {
        InitializeComponent();
        _project = project;
        DataContext = new ProjectContentPreviewViewModel(project);
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_project.DisplayKind != ProjectDisplayKind.Text)
            return;
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MorningMeetingV2",
                "webview2");
            Directory.CreateDirectory(folder);
            var env = await CoreWebView2Environment.CreateAsync(null, folder);
            await Browser.EnsureCoreWebView2Async(env);
            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Browser.NavigationCompleted += (_, _) => tcs.TrySetResult(true);
            Browser.NavigateToString(PreviewPage);
            await tcs.Task;
            await Browser.CoreWebView2!.ExecuteScriptAsync($"setHtml({JsonSerializer.Serialize(_project.ContentHtml)})");
        }
        catch (Exception ex)
        {
            Growl.Warning(ex.Message);
        }
    }
}
