using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Desktop.Services;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.ViewModels;

public partial class LoginViewModel(ApiClient api, SessionState session) : ObservableObject
{
    public ApiBusy Busy => api.Busy;

    [ObservableProperty] private string _serverUrl = api.BaseUrl;
    [ObservableProperty] private string _employeeNo = "admin";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string? _errorMessage;

    public string VersionText { get; } = ClickOnceVersion.Text;

    public event EventHandler? LoginSucceeded;

    public bool ApplyServerUrl()
    {
        var url = ServerUrl.Trim().TrimEnd('/');
        if (url.Length == 0)
        {
            ErrorMessage = "请填写服务器地址";
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            ErrorMessage = "服务器地址无效，请以 http:// 开头";
            return false;
        }

        ErrorMessage = null;
        api.BaseUrl = url;
        ServerUrl = url;
        ServerSettings.Save(url);
        return true;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (!ApplyServerUrl())
            return;
        try
        {
            var result = await api.LoginAsync(EmployeeNo, Password);
            api.SetToken(result.Token);
            session.DisplayName = result.DisplayName;
            session.Token = result.Token;
            session.UserId = result.UserId ?? 0;
            session.Roles = result.Roles;
            LoginSucceeded?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}

public class SessionState
{
    public string? Token { get; set; }
    public long UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public List<string> Roles { get; set; } = [];
    public bool IsAdmin => Roles.Contains(RoleNames.Admin, StringComparer.OrdinalIgnoreCase);
}
