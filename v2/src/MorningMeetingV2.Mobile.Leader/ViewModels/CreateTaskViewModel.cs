using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Mobile.Shared.Pages;
using MorningMeetingV2.Mobile.Shared.Services;

namespace MorningMeetingV2.Mobile.Leader.ViewModels;

public partial class CreateTaskViewModel(MobileApiClient api, MobileSession session) : ObservableObject
{
    public ObservableCollection<LineGroupScopeVm> LineGroups { get; } = [];

    [ObservableProperty] private LineGroupScopeVm? _selectedLineGroup;
    [ObservableProperty] private DateTime _taskDate = DateTime.Today;
    [ObservableProperty] private TemplateVm? _selectedTemplate;
    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _isBusy;

    public ObservableCollection<TemplateVm> Templates { get; } = [];
    public ObservableCollection<TodayTaskRow> TodayTasks { get; } = [];

    public string WelcomeText => session.DisplayName;

    [RelayCommand]
    private async Task InitializeAsync()
    {
        LineGroups.Clear();
        foreach (var g in session.LineGroups)
            LineGroups.Add(g);
        SelectedLineGroup = LineGroups.FirstOrDefault(g => g.Id == session.SelectedLineGroupId)
                            ?? LineGroups.FirstOrDefault();
        await LoadTemplatesAsync();
        await RefreshTodayTasksAsync();
    }

    partial void OnSelectedLineGroupChanged(LineGroupScopeVm? value)
    {
        if (value is not null)
            session.SelectedLineGroupId = value.Id;
        _ = RefreshTodayTasksAsync();
    }

    partial void OnTaskDateChanged(DateTime value) => _ = RefreshTodayTasksAsync();

    [RelayCommand]
    private async Task LoadTemplatesAsync()
    {
        try
        {
            Templates.Clear();
            foreach (var t in await api.ListActiveTemplatesAsync())
                Templates.Add(t);
            SelectedTemplate = Templates.FirstOrDefault();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task RefreshTodayTasksAsync()
    {
        if (SelectedLineGroup is null)
            return;
        try
        {
            var date = DateOnly.FromDateTime(TaskDate);
            var list = await api.QueryTasksAsync(new TaskQueryVm
            {
                DateFrom = date,
                DateTo = date
            });
            StatusMessage = null;
            TodayTasks.Clear();
            foreach (var row in list.Where(x => x.LineGroupId == SelectedLineGroup.Id).OrderByDescending(x => x.CreatedAt))
            {
                TodayTasks.Add(new TodayTaskRow
                {
                    Task = row,
                    ShowAsMapped = row.MappedDate == date && row.TaskDate != date
                });
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task CreateTaskAsync()
    {
        StatusMessage = null;
        if (SelectedLineGroup is null)
        {
            StatusMessage = "请选择线别组";
            return;
        }
        if (SelectedTemplate is null || SelectedTemplate.Id == 0)
        {
            StatusMessage = "请选择模板";
            return;
        }
        IsBusy = true;
        try
        {
            var created = await api.CreateTaskAsync(new CreateTaskRequestVm
            {
                LineGroupId = SelectedLineGroup.Id,
                TaskDate = DateOnly.FromDateTime(TaskDate),
                TemplateId = SelectedTemplate.Id
            });
            await Shell.Current.GoToAsync($"{nameof(TaskPreviewPage)}?taskId={created.Id}");
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteTaskAsync(TaskListItemVm? item)
    {
        if (item is null || !item.CanDelete)
            return;
        var confirmed = await Shell.Current.DisplayAlertAsync("删除任务", "确定删除该任务？", "删除", "取消");
        if (!confirmed)
            return;
        try
        {
            await api.DeleteTaskAsync(item.Id);
            await RefreshTodayTasksAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private Task OpenTaskAsync(TaskListItemVm? item)
    {
        if (item is null)
            return Task.CompletedTask;
        return Shell.Current.GoToAsync($"{nameof(TaskPreviewPage)}?taskId={item.Id}");
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        session.Clear();
        api.SetToken(null);
        await Shell.Current.GoToAsync("//LoginPage");
    }
}

public sealed class TodayTaskRow
{
    public required TaskListItemVm Task { get; init; }
    public bool ShowAsMapped { get; init; }
    public string TemplateName => Task.TemplateName;
    public string CreatedAtText => Task.CreatedAtText;
    public string LineGroupName => Task.LineGroupName;
    public bool CanDelete => Task.CanDelete;
}
