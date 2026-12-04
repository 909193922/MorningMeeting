using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Desktop.Services;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class ShellViewModel(ApiClient api, SessionState session) : ObservableObject
{
    public ApiBusy Busy => api.Busy;

    public string WelcomeText => string.IsNullOrEmpty(session.DisplayName) ? "" : $"{session.DisplayName} / 已登录";
    public bool IsAdmin => session.IsAdmin;

    [ObservableProperty] private object? _currentPage;
    [ObservableProperty] private string _selectedMenu = "";
    [ObservableProperty] private string _pageTitle = "";

    [RelayCommand]
    private void OpenOrg() => Show("org", "基准信息", new OrgMaintenanceViewModel(api));

    [RelayCommand]
    private void OpenTargets() => Show("targets", "任务目标", new MonthlyTargetsViewModel(api));

    [RelayCommand]
    private void OpenProjects() => Show("projects", "项目编辑", new ProjectsViewModel(api));

    [RelayCommand]
    private void OpenPublicTemplates() => Show("public-templates", "公共模板维护", new PublicTemplatesViewModel(api));

    [RelayCommand]
    private void OpenTemplates() => Show("templates", "个人模板维护", new TemplatesViewModel(api));

    [RelayCommand]
    private void OpenStats() => Show("stats", "统计", new StatsViewModel(api));

    [RelayCommand]
    private void OpenChartStats() => Show("chart-stats", "图表统计", new ChartStatsViewModel(api));

    [RelayCommand]
    private void OpenTaskQuery() => Show("tasks", "任务查询", new TaskQueryViewModel(api));

    private void Show(string menu, string title, object page)
    {
        SelectedMenu = menu;
        PageTitle = title;
        CurrentPage = page;
    }

    public void OpenDefault() => OpenOrg();
}
