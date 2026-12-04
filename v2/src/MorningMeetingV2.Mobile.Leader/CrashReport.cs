using Android.App;
using Android.Widget;

namespace MorningMeetingV2.Mobile.Leader;

internal static class CrashReport
{
    private static string? _text;
    private static bool _showing;

    public static void Remember(Exception exception) => _text = exception.ToString();

    public static void Remember(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
            _text = text;
    }

    public static void ShowIfPending(Activity activity)
    {
        if (_text is not null)
            Show(activity, _text);
    }

    public static void Show(Activity activity, string text)
    {
        if (_showing)
            return;
        _showing = true;
        _text = text;
        activity.RunOnUiThread(() =>
        {
            var view = new Android.Widget.ScrollView(activity);
            var message = new TextView(activity) { Text = text };
            message.SetPadding(48, 24, 48, 24);
            message.SetTextIsSelectable(true);
            view.AddView(message);
            new AlertDialog.Builder(activity)
                .SetTitle("启动失败")
                .SetView(view)
                .SetCancelable(false)
                .SetPositiveButton("确定", (_, _) =>
                {
                    Android.OS.Process.KillProcess(Android.OS.Process.MyPid());
                })
                .Show();
        });
    }
}
