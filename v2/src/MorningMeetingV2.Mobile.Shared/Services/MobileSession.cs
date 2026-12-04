using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Mobile.Shared.Services;

public class MobileSession
{
    public string? Token { get; set; }
    public string DisplayName { get; set; } = "";
    public long? UserId { get; set; }
    public List<LineGroupScopeVm> LineGroups { get; set; } = [];
    public List<string> Roles { get; set; } = [];

    public long? SelectedLineGroupId { get; set; }

    public bool IsLoggedIn => !string.IsNullOrEmpty(Token);

    public void ApplyLogin(LoginResultVm result)
    {
        Token = result.Token;
        DisplayName = result.DisplayName;
        UserId = result.UserId;
        LineGroups = result.LineGroups;
        Roles = result.Roles;
        SelectedLineGroupId = LineGroups.Count == 1 ? LineGroups[0].Id : null;
    }

    public void Clear()
    {
        Token = null;
        DisplayName = "";
        UserId = null;
        LineGroups = [];
        Roles = [];
        SelectedLineGroupId = null;
    }

    public bool IsLeader => Roles.Contains(RoleNames.Leader, StringComparer.OrdinalIgnoreCase);
}
