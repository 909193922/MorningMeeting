using Microsoft.Extensions.Logging;
using MorningMeetingV2.Mobile.Leader.Pages;
using MorningMeetingV2.Mobile.Leader.Services;
using MorningMeetingV2.Mobile.Leader.ViewModels;
using MorningMeetingV2.Mobile.Shared.Pages;
using MorningMeetingV2.Mobile.Shared.Services;
using MorningMeetingV2.Mobile.Shared.ViewModels;

namespace MorningMeetingV2.Mobile.Leader;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<MobileSession>();
        builder.Services.AddSingleton<ClientUiSettings>();
        builder.Services.AddSingleton<MobileApiClient>(sp =>
        {
            var http = new HttpClient();
            var api = new MobileApiClient(http);
            api.BaseUrl = ApiSettings.LoadSavedOrDefault();
            return api;
        });

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<CreateTaskViewModel>();
        builder.Services.AddTransient<TaskPreviewViewModel>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<CreateTaskPage>();
        builder.Services.AddTransient<TaskPreviewPage>();
        builder.Services.AddTransient<AppShell>();

#if ANDROID
        Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("OverlayArrow", (handler, view) =>
        {
            if (view is not Button button || button.StyleId != "OverlayArrow")
                return;
            var platform = handler.PlatformView;
            var transparent = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
            platform.BackgroundTintList = transparent;
            platform.Background = null;
            platform.Elevation = 0;
            platform.StateListAnimator = null;
            platform.RippleColor = transparent;
        });
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
