using System.Net.Http;
using System.Windows;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using Microsoft.Extensions.Configuration;
using MorningMeetingV2.Desktop.Services;
using MorningMeetingV2.Desktop.ViewModels;
using SkiaSharp;

namespace MorningMeetingV2.Desktop;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var typeface = SKTypeface.FromFamilyName("Microsoft YaHei") ?? SKTypeface.Default;
        LiveCharts.Configure(config => config.AddSkiaSharp().HasGlobalSKTypeface(typeface));  //为何？main
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        var session = new SessionState();
        var http = new HttpClient();
        var api = new ApiClient(http)
        {
            BaseUrl = ServerSettings.Load() ?? config["ApiBaseUrl"] ?? "http://localhost:5024"
        };

        var loginVm = new LoginViewModel(api, session);
        var login = new LoginWindow(loginVm);
        if (login.ShowDialog() != true)
        {
            Shutdown();
            return;
        }

        var shellVm = new ShellViewModel(api, session);
        var shell = new MainShellWindow(shellVm);
        MainWindow = shell;
        shell.Show();
        ShutdownMode = ShutdownMode.OnMainWindowClose;
    }
}
