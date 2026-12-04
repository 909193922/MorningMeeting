using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Application.ViewModels;

public class LoginRequestVm
{
    public LoginType LoginType { get; set; }
    public string? EmployeeNo { get; set; }
    public string? LoginName { get; set; }
    public string Password { get; set; } = "";
}

public class LoginResultVm
{
    public string Token { get; set; } = "";
    public LoginType LoginType { get; set; }
    public string DisplayName { get; set; } = "";
    public long? UserId { get; set; }
    public long? LineGroupId { get; set; }
    public List<LineGroupScopeVm> LineGroups { get; set; } = [];
    public List<string> Roles { get; set; } = [];
}

public class LineGroupScopeVm
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}
