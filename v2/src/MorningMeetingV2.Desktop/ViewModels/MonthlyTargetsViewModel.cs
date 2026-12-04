using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Helpers;
using MorningMeetingV2.Desktop.Services;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class MonthlyTargetsViewModel : ObservableObject
{
    private readonly ApiClient _api;

    public ObservableCollection<MonthlyTargetVm> Rows { get; } = [];
    public ObservableCollection<TemplateVm> MeetingTypes { get; } = [];

    [ObservableProperty] private MonthlyTargetVm? _selectedRow;

    public MonthlyTargetsViewModel(ApiClient api)
    {
        _api = api;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            MeetingTypes.Clear();
            foreach (var template in await _api.ListPublicTemplatesAsync())
            {
                if (template.IsActive)
                    MeetingTypes.Add(template);
            }
            Rows.Clear();
            foreach (var x in await _api.ListMonthlyTargetsAsync())
            {
                if (x.TemplateId > 0)
                    Rows.Add(x);
            }
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void AddRow() => Rows.Add(new MonthlyTargetVm { Year = DateTime.Today.Year, Month = DateTime.Today.Month });

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            await _api.SaveMonthlyTargetsAsync(Rows.ToList());
            Growl.Success("任务目标已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (SelectedRow is null)
            return;
        if (SelectedRow.Id == 0)
        {
            Rows.Remove(SelectedRow);
            return;
        }
        if (!DeleteConfirm.Ask("该任务目标"))
            return;
        try
        {
            await _api.DeleteMonthlyTargetsAsync([SelectedRow.Id]);
            Growl.Success("已删除");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }
}
