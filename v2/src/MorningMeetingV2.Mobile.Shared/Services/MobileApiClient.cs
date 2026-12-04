using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Mobile.Shared.Services;

public class MobileApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private string _baseUrl = "";

    public string BaseUrl
    {
        get => _baseUrl;
        set => _baseUrl = (value ?? "").Trim().TrimEnd('/');
    }

    private Uri Absolute(string path) => new(_baseUrl + "/" + path.TrimStart('/'));

    public void SetToken(string? token)
    {
        http.DefaultRequestHeaders.Authorization = token is null
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<LoginResultVm> LoginLeaderAsync(string employeeNo, string password, CancellationToken ct = default) =>
        await PostAsync<LoginResultVm>("api/auth/login", new LoginRequestVm
        {
            LoginType = LoginType.Person,
            EmployeeNo = employeeNo,
            Password = password
        }, ct) ?? throw new InvalidOperationException("登录失败");

    public async Task<double?> GetProjectButtonMaxWidthAsync(CancellationToken ct = default)
    {
        var response = await http.GetAsync(Absolute("api/client-ui"), ct);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResult<ClientUiVm>>(JsonOptions, ct);
        if (envelope is null || !envelope.Success)
            return null;
        return envelope.Data?.ProjectButtonMaxWidth;
    }

    public Task<List<TemplateVm>> ListActiveTemplatesAsync(CancellationToken ct = default) =>
        PostAsync<List<TemplateVm>>("api/Leader/templates/list-active", new { }, ct)!;

    public Task<CreateTaskResponseVm> CreateTaskAsync(CreateTaskRequestVm request, CancellationToken ct = default) =>
        PostAsync<CreateTaskResponseVm>("api/Tasks/create", request, ct)!;

    public Task<TaskPreviewVm> GetTaskPreviewAsync(long taskId, CancellationToken ct = default) =>
        PostAsync<TaskPreviewVm>("api/Tasks/get", new IdRequestVm { Id = taskId }, ct)!;

    public Task<List<TaskListItemVm>> QueryTasksAsync(TaskQueryVm query, CancellationToken ct = default) =>
        PostAsync<List<TaskListItemVm>>("api/Tasks/query", query, ct)!;

    public Task DeleteTaskAsync(long taskId, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Tasks/delete", new IdRequestVm { Id = taskId }, ct)!;

    public Task SetOnDisplayAsync(long taskId, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Tasks/set-on-display", new SetOnDisplayRequestVm { TaskId = taskId }, ct)!;

    public Task SetReviewAsync(long taskId, DateOnly reviewDate, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Tasks/set-review", new SetReviewRequestVm { TaskId = taskId, ReviewDate = reviewDate }, ct)!;

    public Task CompleteTrainingAsync(long taskId, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Tasks/complete-training", new CompleteTrainingRequestVm { TaskId = taskId }, ct)!;

    public Task CompleteWithPhotoAsync(long taskId, List<string> relativePaths, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Tasks/complete-with-photo", new CompletePhotoRequestVm
        {
            TaskId = taskId,
            RelativePaths = relativePaths
        }, ct)!;

    public async Task<UploadResultVm> UploadFileAsync(string filePath, CancellationToken ct = default)
    {
        await using var fs = File.OpenRead(filePath);
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(fs), "file", Path.GetFileName(filePath));
        var response = await http.PostAsync(Absolute("api/Upload/file"), content, ct);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResult<UploadResultVm>>(JsonOptions, ct);
        if (envelope is null || !envelope.Success)
            throw new InvalidOperationException(envelope?.Message ?? "上传失败");
        return envelope.Data ?? throw new InvalidOperationException("上传失败");
    }

    private async Task<T?> PostAsync<T>(string path, object body, CancellationToken ct)
    {
        var response = await http.PostAsJsonAsync(Absolute(path), body, ct);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResult<T>>(JsonOptions, ct);
        if (envelope is null || !envelope.Success)
            throw new InvalidOperationException(envelope?.Message ?? "请求失败");
        return envelope.Data;
    }
}
