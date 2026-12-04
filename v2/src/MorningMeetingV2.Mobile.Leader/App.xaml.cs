using Microsoft.Extensions.DependencyInjection;
using MorningMeetingV2.Mobile.Shared.Services;

namespace MorningMeetingV2.Mobile.Leader;

public partial class App : Microsoft.Maui.Controls.Application
{
    public App()
    {
        StartupTrace.Write("H2", "App.ctor", "before InitializeComponent");
        InitializeComponent();
        StartupTrace.Write("H2", "App.ctor", "after InitializeComponent");
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        try
        {
            StartupTrace.Write("H2", "App.CreateWindow", "before shell");
            var services = IPlatformApplication.Current!.Services;
            var shell = services.GetRequiredService<AppShell>();
            StartupTrace.Write("H2", "App.CreateWindow", "shell created");
            _ = LoadClientUiAsync(services);
            return new Window(shell);
        }
        catch (Exception ex)
        {
            StartupTrace.Write("H2", "App.CreateWindow", "threw", ex.ToString());
            System.Diagnostics.Debug.WriteLine(ex.ToString());
            throw;
        }
    }

    private static async Task LoadClientUiAsync(IServiceProvider services)
    {
        try
        {
            var api = services.GetRequiredService<MobileApiClient>();
            var ui = services.GetRequiredService<ClientUiSettings>();
            var width = await api.GetProjectButtonMaxWidthAsync();
            if (width is > 0)
                ui.ProjectButtonMaxWidth = width.Value;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
