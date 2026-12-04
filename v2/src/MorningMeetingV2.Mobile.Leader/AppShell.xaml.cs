using MorningMeetingV2.Mobile.Leader.Pages;
using MorningMeetingV2.Mobile.Shared.Pages;

namespace MorningMeetingV2.Mobile.Leader;

public partial class AppShell : Shell
{
    public AppShell(LoginPage loginPage, CreateTaskPage createTaskPage)
    {
        InitializeComponent();
        StartupTrace.Write("H5", "AppShell.ctor", "before TaskPreviewPage type");
        Routing.RegisterRoute(nameof(TaskPreviewPage), typeof(TaskPreviewPage));
        StartupTrace.Write("H5", "AppShell.ctor", "after TaskPreviewPage type");

        Items.Add(CreateShellContent("登录", "LoginPage", loginPage));
        StartupTrace.Write("H2", "AppShell.ctor", "login page added");
        Items.Add(CreateShellContent("创建任务", "CreateTaskPage", createTaskPage));
        StartupTrace.Write("H2", "AppShell.ctor", "create task page added");

        CurrentItem = Items[0];
        StartupTrace.Write("H2", "AppShell.ctor", "current item set");
    }

    private static ShellContent CreateShellContent(string title, string route, Page page)
    {
        var content = new ShellContent
        {
            Title = title,
            Route = route,
            Content = page
        };
        Shell.SetNavBarIsVisible(content, false);
        Shell.SetTabBarIsVisible(content, false);
        return content;
    }
}
