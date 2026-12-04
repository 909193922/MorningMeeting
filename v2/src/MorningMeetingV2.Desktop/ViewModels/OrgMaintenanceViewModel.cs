using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandyControl.Controls;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;
using MorningMeetingV2.Desktop.Helpers;
using MorningMeetingV2.Desktop.Services;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class OrgMaintenanceViewModel : ObservableObject
{
    private readonly ApiClient _api;

    /// <summary>由 <see cref="Views.OrgMaintenanceView"/> 注入，刷新前结束 DataGrid 编辑。</summary>
    public Action? EndGridEdit { get; set; }

    public OrgMaintenanceViewModel(ApiClient api)
    {
        _api = api;
        _ = LoadAsync();
    }

    public ObservableCollection<LineVm> Lines { get; } = [];
    public ObservableCollection<LineGroupVm> LineGroups { get; } = [];
    public ObservableCollection<LineGroupLineVm> GroupLines { get; } = [];
    public ObservableCollection<UserRow> Users { get; } = [];
    public ObservableCollection<UserGroupRow> UserGroups { get; } = [];
    public string[] RoleChoices { get; } = [RoleNames.Admin, RoleNames.Leader];

    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private LineVm? _selectedLine;
    [ObservableProperty] private LineGroupVm? _selectedLineGroup;
    [ObservableProperty] private LineGroupLineVm? _selectedGroupLine;
    [ObservableProperty] private UserRow? _selectedUser;
    [ObservableProperty] private UserGroupRow? _selectedUserGroup;

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            EndGridEdit?.Invoke();

            var lines = await _api.ListLinesAsync();
            var groups = await _api.ListLineGroupsAsync();
            var groupLines = await _api.ListLineGroupLinesAsync();

            GroupLines.Clear();
            foreach (var x in groupLines)
                GroupLines.Add(x);

            Lines.Clear();
            foreach (var x in lines)
                Lines.Add(x);

            LineGroups.Clear();
            foreach (var x in groups)
                LineGroups.Add(x);

            var users = await _api.ListUsersAsync();
            Users.Clear();
            UserGroups.Clear();
            foreach (var user in users)
            {
                var row = UserRow.From(user);
                Users.Add(row);
                var groupIds = user.LineGroupIds.Where(id => id > 0).Distinct().ToList();
                if (groupIds.Count > 0)
                    UserGroups.Add(UserGroupRow.Create(user.Id, LineGroups, groupIds));
            }

            StatusMessage = "已刷新";
        }
        catch (Exception ex)
        {
            Growl.Error(ex.Message);
        }
    }

    [RelayCommand]
    private async Task SaveLinesAsync()
    {
        try
        {
            await _api.SaveLinesAsync(Lines.ToList());
            Growl.Success("线别已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task SaveGroupsAsync()
    {
        try
        {
            await _api.SaveLineGroupsAsync(LineGroups.ToList());
            Growl.Success("线别组已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void AddLine() => Lines.Add(new LineVm { IsActive = true });

    [RelayCommand]
    private void AddGroup() => LineGroups.Add(new LineGroupVm { IsActive = true });

    [RelayCommand]
    private void AddGroupLine() => GroupLines.Add(new LineGroupLineVm());

    [RelayCommand]
    private async Task SaveGroupLinesAsync()
    {
        var newRows = GroupLines.Where(x => x.Id == 0).ToList();
        if (newRows.Count == 0)
        {
            Growl.Warning("没有待保存的新行");
            return;
        }

        foreach (var row in newRows)
        {
            if (row.LineGroupId <= 0 || row.LineId <= 0)
            {
                Growl.Warning("请选择线别组和线别");
                return;
            }

            var duplicate = GroupLines.Any(x =>
                x.LineGroupId == row.LineGroupId && x.LineId == row.LineId && !ReferenceEquals(x, row));
            if (duplicate)
            {
                Growl.Warning("该组-线关系已存在");
                return;
            }
        }

        try
        {
            await _api.SaveLineGroupLinesAsync(newRows);
            Growl.Success("组-线关系已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedLineAsync()
    {
        if (SelectedLine is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedLine.Id == 0)
        {
            Lines.Remove(SelectedLine);
            return;
        }
        if (!DeleteConfirm.Ask("该线别"))
            return;
        try
        {
            await _api.DeleteLinesAsync([SelectedLine.Id]);
            Growl.Success("已删除");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedLineGroupAsync()
    {
        if (SelectedLineGroup is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedLineGroup.Id == 0)
        {
            LineGroups.Remove(SelectedLineGroup);
            return;
        }
        if (!DeleteConfirm.Ask("该线别组"))
            return;
        try
        {
            await _api.DeleteLineGroupsAsync([SelectedLineGroup.Id]);
            Growl.Success("已删除");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task DeleteSelectedGroupLineAsync()
    {
        if (SelectedGroupLine is null)
            return;
        EndGridEdit?.Invoke();
        if (SelectedGroupLine.Id == 0)
        {
            GroupLines.Remove(SelectedGroupLine);
            return;
        }
        if (!DeleteConfirm.Ask("该组-线关系"))
            return;
        try
        {
            await _api.DeleteLineGroupLinesAsync([SelectedGroupLine.Id]);
            Growl.Success("已删除");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void AddUser() => Users.Add(new UserRow { IsActive = true, Role = RoleNames.Leader });

    [RelayCommand]
    private void AddUserGroup()
    {
        var user = Users.FirstOrDefault(u => u.Id != 0);
        if (user is null)
        {
            Growl.Warning("请先保存用户");
            return;
        }
        UserGroups.Add(UserGroupRow.Create(user.Id, LineGroups, []));
    }

    [RelayCommand]
    private async Task SaveUsersAsync()
    {
        try
        {
            EndGridEdit?.Invoke();
            ApplyGroupLinks();
            await _api.SaveUsersAsync(Users.Select(u => u.ToVm()).ToList());
            Growl.Success("用户已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private async Task SaveUserGroupsAsync()
    {
        if (Users.Any(u => u.Id == 0))
        {
            Growl.Warning("请先保存新建的用户");
            return;
        }
        if (UserGroups.Any(g => g.UserId <= 0 || g.SelectedIds.Count == 0))
        {
            Growl.Warning("请选择用户和线别组");
            return;
        }
        try
        {
            EndGridEdit?.Invoke();
            ApplyGroupLinks();
            await _api.SaveUsersAsync(Users.Select(u => u.ToVm()).ToList());
            Growl.Success("用户-组关系已保存");
            await LoadAsync();
        }
        catch (Exception ex) { Growl.Error(ex.Message); }
    }

    [RelayCommand]
    private void DeleteSelectedUserGroup()
    {
        if (SelectedUserGroup is null)
            return;
        EndGridEdit?.Invoke();
        UserGroups.Remove(SelectedUserGroup);
    }

    private void ApplyGroupLinks()
    {
        foreach (var user in Users)
        {
            user.LineGroupIds = user.Id == 0
                ? []
                : UserGroups.Where(g => g.UserId == user.Id).SelectMany(g => g.SelectedIds).Distinct().ToList();
        }
    }
}

public partial class UserRow : ObservableObject
{
    public long Id { get; set; }
    [ObservableProperty] private string _employeeNo = "";
    [ObservableProperty] private string _displayName = "";
    [ObservableProperty] private string? _newPassword;
    [ObservableProperty] private bool _isActive = true;
    [ObservableProperty] private string _role = RoleNames.Leader;
    public List<long> LineGroupIds { get; set; } = [];
    public string Name => string.IsNullOrWhiteSpace(DisplayName) ? EmployeeNo : $"{DisplayName}（{EmployeeNo}）";

    private static string PickRole(IEnumerable<string> roles)
    {
        if (roles.Any(role => string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
            return RoleNames.Admin;
        if (roles.Any(role => string.Equals(role, RoleNames.Leader, StringComparison.OrdinalIgnoreCase)))
            return RoleNames.Leader;
        return RoleNames.Leader;
    }

    public static UserRow From(UserAdminVm user) => new()
    {
        Id = user.Id,
        EmployeeNo = user.EmployeeNo,
        DisplayName = user.DisplayName,
        IsActive = user.IsActive,
        Role = PickRole(user.Roles),
        LineGroupIds = user.LineGroupIds.ToList()
    };

    public UserAdminVm ToVm() => new()
    {
        Id = Id,
        EmployeeNo = EmployeeNo,
        DisplayName = DisplayName,
        NewPassword = string.IsNullOrWhiteSpace(NewPassword) ? null : NewPassword,
        IsActive = IsActive,
        Roles = [PickRole([Role])],
        LineGroupIds = LineGroupIds
    };
}

public partial class GroupChoice : ObservableObject
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    [ObservableProperty] private bool _isSelected;

    public override string ToString() => Name;

    public event Action? SelectionChanged;

    partial void OnIsSelectedChanged(bool value) => SelectionChanged?.Invoke();
}

public partial class UserGroupRow : ObservableObject
{
    private bool _syncing;

    [ObservableProperty] private long _userId;
    [ObservableProperty] private bool _allSelected;
    public ObservableCollection<GroupChoice> Groups { get; } = [];
    public IReadOnlyList<long> SelectedIds => Groups.Where(g => g.IsSelected).Select(g => g.Id).ToList();
    public ObservableCollection<GroupChoice> DropDownItems { get; } = [];
    public string Summary
    {
        get
        {
            var picked = Groups.Where(g => g.IsSelected).Select(g => g.Name).ToList();
            if (picked.Count == 0)
                return "";
            if (Groups.Count > 0 && picked.Count == Groups.Count)
                return "全选";
            return string.Join("，", picked);
        }
    }

    private GroupChoice? _allChoice;

    public static UserGroupRow Create(long userId, IEnumerable<LineGroupVm> groups, IEnumerable<long> selected)
    {
        var selectedIds = selected.ToHashSet();
        var row = new UserGroupRow { UserId = userId };
        row._allChoice = new GroupChoice { Id = 0, Name = "全选" };
        row._allChoice.SelectionChanged += row.OnAllChoiceChanged;
        row.DropDownItems.Add(row._allChoice);
        foreach (var group in groups.Where(g => g.Id > 0))
        {
            var choice = new GroupChoice
            {
                Id = group.Id,
                Name = string.IsNullOrWhiteSpace(group.Name) ? group.Code : group.Name,
                IsSelected = selectedIds.Contains(group.Id)
            };
            choice.SelectionChanged += row.OnChoiceChanged;
            row.Groups.Add(choice);
            row.DropDownItems.Add(choice);
        }
        row.RefreshAllSelected();
        return row;
    }

    partial void OnAllSelectedChanged(bool value)
    {
        if (_syncing || _allChoice is null || _allChoice.IsSelected == value)
            return;
        _allChoice.IsSelected = value;
    }

    private void OnAllChoiceChanged()
    {
        if (_syncing || _allChoice is null)
            return;
        _syncing = true;
        foreach (var group in Groups)
            group.IsSelected = _allChoice.IsSelected;
        AllSelected = _allChoice.IsSelected;
        _syncing = false;
        OnPropertyChanged(nameof(Summary));
    }

    private void OnChoiceChanged()
    {
        if (!_syncing)
            RefreshAllSelected();
    }

    private void RefreshAllSelected()
    {
        var all = Groups.Count > 0 && Groups.All(g => g.IsSelected);
        if (_allChoice is not null && _allChoice.IsSelected != all)
        {
            _syncing = true;
            _allChoice.IsSelected = all;
            _syncing = false;
        }
        if (AllSelected != all)
        {
            _syncing = true;
            AllSelected = all;
            _syncing = false;
        }
        OnPropertyChanged(nameof(Summary));
    }
}
