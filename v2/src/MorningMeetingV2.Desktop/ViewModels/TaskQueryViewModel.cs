using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Desktop.Services;
using MorningMeetingV2.Desktop.Windows;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class TaskQueryViewModel : ObservableObject
{
    private readonly ApiClient _api;
    private bool _filtersLoaded;
    private int _detailVersion;

    [ObservableProperty] private DateTime? _dateFrom = DateTime.Today.AddDays(-7);
    [ObservableProperty] private DateTime? _dateTo = DateTime.Today;
    [ObservableProperty] private TaskListItemVm? _selectedTask;

    public QueryFilter LineGroups { get; } = new();
    public QueryFilter Users { get; } = new();
    public QueryFilter Projects { get; } = new();
    public ObservableCollection<TaskListItemVm> Rows { get; } = [];
    public ObservableCollection<TaskPreviewProjectVm> ProjectRows { get; } = [];

    public TaskQueryViewModel(ApiClient api) => _api = api;

    [RelayCommand]
    private async Task LoadFiltersAsync()
    {
        if (_filtersLoaded)
            return;
        _filtersLoaded = true;
        try
        {
            var groups = await _api.ListLineGroupsAsync();
            LineGroups.SetChoices(groups
                .Where(g => g.Id > 0 && g.IsActive)
                .Select(g => (g.Id, string.IsNullOrWhiteSpace(g.Name) ? g.Code : g.Name)));

            var users = await _api.ListUsersAsync();
            Users.SetChoices(users
                .Where(u => u.Id > 0 && u.IsActive)
                .OrderBy(u => u.DisplayName)
                .Select(u => (u.Id, string.IsNullOrWhiteSpace(u.DisplayName) ? u.EmployeeNo : u.DisplayName)));

            var projects = await _api.ListSelectableProjectsAsync();
            Projects.SetChoices(projects
                .Where(p => p.Id > 0 && p.IsPublic)
                .Select(p => (p.Id, string.IsNullOrWhiteSpace(p.Name) ? p.Code : p.Name)));
        }
        catch (Exception ex)
        {
            _filtersLoaded = false;
            Growl.Error(ex.Message);
        }
    }

    [RelayCommand]
    private async Task QueryAsync()
    {
        _detailVersion++;
        ProjectRows.Clear();
        SelectedTask = null;
        Rows.Clear();
        try
        {
            var q = new TaskQueryVm();
            if (DateFrom.HasValue) q.DateFrom = DateOnly.FromDateTime(DateFrom.Value);
            if (DateTo.HasValue) q.DateTo = DateOnly.FromDateTime(DateTo.Value);
            if (LineGroups.HasLimit) q.LineGroupIds = LineGroups.SelectedIds;
            if (Users.HasLimit) q.UserIds = Users.SelectedIds;
            if (Projects.HasLimit) q.ProjectIds = Projects.SelectedIds;
            foreach (var x in await _api.QueryTasksAsync(q))
                Rows.Add(x);
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    partial void OnSelectedTaskChanged(TaskListItemVm? value) => _ = ShowProjectsAsync(value);

    [RelayCommand]
    private void PreviewProject(TaskPreviewProjectVm? project)
    {
        if (project is null)
            return;
        if (project.DisplayKind == ProjectDisplayKind.Image && project.ImageUrls.Count == 0)
        {
            Growl.Warning("没有可预览的图片");
            return;
        }

        var win = new ProjectContentWindow(project);
        win.Owner = System.Windows.Application.Current.MainWindow;
        win.ShowDialog();
    }

    private async Task ShowProjectsAsync(TaskListItemVm? task)
    {
        var version = ++_detailVersion;
        ProjectRows.Clear();
        if (task is null || task.Id <= 0)
            return;
        try
        {
            var preview = await _api.GetTaskPreviewAsync(task.Id);
            if (version != _detailVersion)
                return;
            foreach (var project in preview.Projects.OrderBy(p => p.SortOrder))
                ProjectRows.Add(project);
        }
        catch (Exception ex)
        {
            if (version == _detailVersion)
                Growl.Error(ex.Message);
        }
    }
}

public partial class QueryChoice : ObservableObject
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    [ObservableProperty] private bool _isSelected;
    public event Action? SelectionChanged;
    partial void OnIsSelectedChanged(bool value) => SelectionChanged?.Invoke();
    public override string ToString() => Name;
}

public partial class QueryFilter : ObservableObject
{
    private bool _syncing;
    private QueryChoice? _allChoice;
    private readonly List<QueryChoice> _items = [];

    public ObservableCollection<QueryChoice> DropDownItems { get; } = [];

    public string Summary
    {
        get
        {
            var picked = _items.Where(g => g.IsSelected).Select(g => g.Name).ToList();
            if (picked.Count == 0)
                return "";
            if (_items.Count > 0 && picked.Count == _items.Count)
                return "全选";
            return string.Join("，", picked);
        }
    }

    public bool HasLimit
    {
        get
        {
            var picked = _items.Count(g => g.IsSelected);
            return picked > 0 && picked < _items.Count;
        }
    }

    public List<long> SelectedIds => _items.Where(g => g.IsSelected).Select(g => g.Id).ToList();

    public void SelectOnly(long id)
    {
        _syncing = true;
        foreach (var item in _items)
            item.IsSelected = item.Id == id;
        _syncing = false;
        RefreshAll();
    }

    public void SetChoices(IEnumerable<(long Id, string Name)> choices)
    {
        if (_allChoice is not null)
            _allChoice.SelectionChanged -= OnAllChanged;
        foreach (var item in _items)
            item.SelectionChanged -= OnChoiceChanged;
        DropDownItems.Clear();
        _items.Clear();
        _allChoice = new QueryChoice { Id = 0, Name = "全选" };
        _allChoice.SelectionChanged += OnAllChanged;
        DropDownItems.Add(_allChoice);
        foreach (var (id, name) in choices)
        {
            var choice = new QueryChoice { Id = id, Name = name };
            choice.SelectionChanged += OnChoiceChanged;
            _items.Add(choice);
            DropDownItems.Add(choice);
        }
        RefreshAll();
    }

    private void OnAllChanged()
    {
        if (_syncing || _allChoice is null)
            return;
        _syncing = true;
        foreach (var item in _items)
            item.IsSelected = _allChoice.IsSelected;
        _syncing = false;
        OnPropertyChanged(nameof(Summary));
    }

    private void OnChoiceChanged()
    {
        if (!_syncing)
            RefreshAll();
    }

    private void RefreshAll()
    {
        var all = _items.Count > 0 && _items.All(g => g.IsSelected);
        if (_allChoice is not null && _allChoice.IsSelected != all)
        {
            _syncing = true;
            _allChoice.IsSelected = all;
            _syncing = false;
        }
        OnPropertyChanged(nameof(Summary));
    }
}
