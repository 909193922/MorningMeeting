using System.Net.Http;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorningMeetingV2.Domain.Enums;
using MorningMeetingV2.Mobile.Leader.Services;
using MorningMeetingV2.Mobile.Leader;
using MorningMeetingV2.Mobile.Shared.Services;

namespace MorningMeetingV2.Mobile.Leader.ViewModels;

public partial class LoginViewModel(MobileApiClient api, MobileSession session) : ObservableObject
{
    [ObservableProperty] private string _employeeNo = "leader01";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _serverUrl = api.BaseUrl;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isUpdating;
    [ObservableProperty] private double _updateProgress;
    [ObservableProperty] private string _updateStatus = "";

    private CancellationTokenSource? _updateCts;

    public string LoginButtonText => IsBusy ? "登录中..." : "登录";

    private bool CanLogin() => !IsUpdating && !IsBusy;

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(LoginButtonText));
        LoginCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsUpdatingChanged(bool value) => LoginCommand.NotifyCanExecuteChanged();

    public void ApplyServerUrl()
    {
        try
        {
            CommitServerUrl();
            _ = CheckUpdateAsync();
        }
        catch (UriFormatException)
        {
        }
    }

    public async Task CheckUpdateAsync()
    {
        _updateCts?.Cancel();
        var cts = new CancellationTokenSource();
        _updateCts = cts;
        var token = cts.Token;
        if (!TryServerBase(out var baseUrl))
        {
            HideUpdate();
            return;
        }

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            using var info = await http.GetAsync(baseUrl + "/update/app/version.json", token);
            if (!info.IsSuccessStatusCode)
            {
                HideUpdate();
                return;
            }

            using var doc = JsonDocument.Parse(await info.Content.ReadAsStringAsync(token));
            var remote = doc.RootElement.GetProperty("version").GetInt32();
            var file = doc.RootElement.GetProperty("file").GetString() ?? "";
            if (!int.TryParse(AppInfo.BuildString, out var local) || remote <= local || !IsSafeFileName(file))
            {
                HideUpdate();
                return;
            }

            ShowUpdate(0, "正在下载更新 0%");
            using var response = await http.GetAsync(
                baseUrl + "/update/app/" + Uri.EscapeDataString(file),
                HttpCompletionOption.ResponseHeadersRead,
                token);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? -1;
            var path = Path.Combine(FileSystem.CacheDirectory, file);
            await using (var input = await response.Content.ReadAsStreamAsync(token))
            await using (var output = File.Create(path))
            {
                var buffer = new byte[81920];
                long read = 0;
                int count;
                while ((count = await input.ReadAsync(buffer, token)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, count), token);
                    read += count;
                    if (total > 0)
                    {
                        var progress = (double)read / total;
                        ShowUpdate(progress, $"正在下载更新 {(int)(progress * 100)}%");
                    }
                }
            }

            if (token.IsCancellationRequested)
                return;
            ShowUpdate(1, "下载完成，请安装");
            try
            {
                await MainThread.InvokeOnMainThreadAsync(() => ApkInstaller.Install(path));
            }
            catch
            {
                if (!token.IsCancellationRequested)
                {
                    HideUpdate();
                    MainThread.BeginInvokeOnMainThread(() => ErrorMessage = "无法打开安装界面");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            if (!token.IsCancellationRequested)
            {
                HideUpdate();
                MainThread.BeginInvokeOnMainThread(() => ErrorMessage = "更新下载失败");
            }
        }
    }

    private bool TryServerBase(out string baseUrl)
    {
        baseUrl = "";
        var url = (ServerUrl ?? "").Trim().TrimEnd('/');
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return false;
        baseUrl = url;
        return true;
    }

    private static bool IsSafeFileName(string file) =>
        file.Length > 0
        && file == Path.GetFileName(file)
        && file.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    private void HideUpdate() => MainThread.BeginInvokeOnMainThread(() => IsUpdating = false);

    private void ShowUpdate(double progress, string status) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateProgress = progress;
            UpdateStatus = status;
            IsUpdating = true;
        });

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        if (IsUpdating)
            return;
        ErrorMessage = null;
        string? failure = null;
        try
        {
            if (string.IsNullOrWhiteSpace(ServerUrl))
                throw new InvalidOperationException("请填写服务器地址");
            CommitServerUrl();
            IsBusy = true;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var result = await api.LoginLeaderAsync(EmployeeNo, Password, cts.Token);
            if (!result.Roles.Contains(RoleNames.Leader, StringComparer.OrdinalIgnoreCase)
                && !result.Roles.Contains(RoleNames.Admin, StringComparer.OrdinalIgnoreCase))
                failure = "无班长端权限";
            else if (result.LineGroups.Count == 0)
                failure = "未分配线别组范围";
            else
            {
                api.SetToken(result.Token);
                session.ApplyLogin(result);
                await Shell.Current.GoToAsync("//CreateTaskPage");
            }
        }
        catch (Exception ex)
        {
            failure = Describe(ex);
        }
        finally
        {
            IsBusy = false;
        }

        if (failure is null)
            return;
        ErrorMessage = failure;
        if (Shell.Current is not null)
            await Shell.Current.DisplayAlertAsync("登录失败", failure, "确定");
    }

    private void CommitServerUrl()
    {
        var url = (ServerUrl ?? "").Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidOperationException("请填写服务器地址");
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new UriFormatException();
        if (!string.Equals(ServerUrl, url, StringComparison.Ordinal))
            ServerUrl = url;
        ApiSettings.Save(url);
        api.BaseUrl = url;
    }

    private static string Describe(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is UriFormatException)
                return "服务器地址无效，请以 http:// 开头";
            if (current is TimeoutException or OperationCanceledException)
                return "连接服务器超时";
            if (current is HttpRequestException)
                return "无法连接服务器";
        }

        if (ex is InvalidOperationException && !string.IsNullOrWhiteSpace(ex.Message))
            return ex.Message;

        string? message = null;
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (!string.IsNullOrWhiteSpace(current.Message))
                message = current.Message;
        }

        return message ?? "登录失败";
    }
}
