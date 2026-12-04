using Android.Content;

namespace MorningMeetingV2.Mobile.Leader;

public static class ApkInstaller
{
    public static void Install(string path)
    {
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        var file = new Java.IO.File(path);
        var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(context, context.PackageName + ".fileProvider", file);
        var intent = new Intent(Intent.ActionView);
        intent.SetDataAndType(uri, "application/vnd.android.package-archive");
        intent.AddFlags(ActivityFlags.GrantReadUriPermission);
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }
}
