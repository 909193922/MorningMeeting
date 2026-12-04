using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using HandyControl.Controls;
using Microsoft.Web.WebView2.Core;
using MorningMeetingV2.Desktop.ViewModels;

namespace MorningMeetingV2.Desktop.Windows;

public partial class PreviewWindow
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

    private readonly PreviewWindowViewModel _vm;
    private bool _ready;

    public PreviewWindow(PreviewWindowViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.PropertyChanged += OnViewModelChanged;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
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
            _ready = true;
            await ShowHtmlAsync();
        }
        catch (Exception ex)
        {
            Growl.Warning(ex.Message);
        }
    }

    private async void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PreviewWindowViewModel.IsText) or nameof(PreviewWindowViewModel.CurrentContentHtml))
            await ShowHtmlAsync();
    }

    private async Task ShowHtmlAsync()
    {
        if (!_ready || !_vm.IsText || Browser.CoreWebView2 is null)
            return;
        await Browser.CoreWebView2.ExecuteScriptAsync($"setHtml({JsonSerializer.Serialize(_vm.CurrentContentHtml)})");
    }
}
