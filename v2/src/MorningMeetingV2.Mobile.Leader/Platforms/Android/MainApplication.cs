using Android.App;
using Android.Runtime;

namespace MorningMeetingV2.Mobile.Leader;

[Application]
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
		StartupTrace.Write("H1", "MainApplication.ctor", "application constructed");
		AppDomain.CurrentDomain.UnhandledException += (_, args) =>
		{
			var text = args.ExceptionObject?.ToString();
			StartupTrace.Write("H2", "UnhandledException", "unhandled", text);
			CrashReport.Remember(text);
		};
		AndroidEnvironment.UnhandledExceptionRaiser += (_, args) =>
		{
			StartupTrace.Write("H2", "UnhandledExceptionRaiser", "android unhandled", args.Exception?.ToString());
			if (args.Exception is not null)
				CrashReport.Remember(args.Exception);
			args.Handled = true;
		};
	}

	protected override MauiApp CreateMauiApp()
	{
		StartupTrace.Write("H4", "MainApplication.CreateMauiApp", "before CreateMauiApp");
		try
		{
			var app = MauiProgram.CreateMauiApp();
			StartupTrace.Write("H4", "MainApplication.CreateMauiApp", "after CreateMauiApp");
			return app;
		}
		catch (Exception ex)
		{
			StartupTrace.Write("H4", "MainApplication.CreateMauiApp", "CreateMauiApp threw", ex.ToString());
			CrashReport.Remember(ex);
			return MauiApp.CreateBuilder().Build();
		}
	}
}
