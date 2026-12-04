using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Services;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class StatsViewModel : ObservableObject
{
    private readonly ApiClient _api;

    [ObservableProperty] private int _year = DateTime.Today.Year;
    [ObservableProperty] private int _month = DateTime.Today.Month;

    public QueryFilter LineGroups { get; } = new();
    public QueryFilter MeetingTypes { get; } = new();
    public ObservableCollection<StatsMonthVm> Rows { get; } = [];

    public StatsViewModel(ApiClient api)
    {
        _api = api;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            var groups = await _api.ListLineGroupsAsync();
            LineGroups.SetChoices(groups
                .Where(group => group.IsActive)
                .Select(group => (
                    group.Id,
                    string.IsNullOrWhiteSpace(group.Name) ? group.Code : group.Name)));

            var templates = await _api.ListPublicTemplatesAsync();
            MeetingTypes.SetChoices(templates
                .Where(template => template.IsActive)
                .Select(template => (template.Id, template.DisplayName)));
        }
        catch (Exception ex)
        {
            Growl.Error(ex.Message);
        }
    }

    [RelayCommand]
    private async Task QueryAsync()
    {
        try
        {
            Rows.Clear();
            var data = await _api.GetMonthlyStatsAsync(new StatsQueryVm
            {
                Year = Year,
                Month = Month,
                LineGroupIds = LineGroups.HasLimit ? LineGroups.SelectedIds : [],
                TemplateIds = MeetingTypes.HasLimit ? MeetingTypes.SelectedIds : []
            });
            foreach (var x in data)
                Rows.Add(x);
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }
}
