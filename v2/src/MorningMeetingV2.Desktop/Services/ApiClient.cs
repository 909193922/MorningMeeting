using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Enums;

namespace MorningMeetingV2.Desktop.Services;

public class ApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ApiBusy Busy { get; } = new();

    public string BaseUrl
    {
        get => http.BaseAddress?.ToString().TrimEnd('/') ?? "";
        set => http.BaseAddress = new Uri(value.TrimEnd('/') + "/");
    }

    public void SetToken(string? token)
    {
        http.DefaultRequestHeaders.Authorization = token is null
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<LoginResultVm> LoginAsync(string employeeNo, string password, CancellationToken ct = default) =>
        await PostAsync<LoginResultVm>("api/auth/login", new LoginRequestVm
        {
            LoginType = LoginType.Person,
            EmployeeNo = employeeNo,
            Password = password
        }, ct) ?? throw new InvalidOperationException("登录失败");

    public Task<List<LineVm>> ListLinesAsync(CancellationToken ct = default) =>
        PostAsync<List<LineVm>>("api/Master/lines/list", new { }, ct)!;

    public Task SaveLinesAsync(List<LineVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/lines/save", rows, ct)!;

    public Task DeleteLinesAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/lines/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<LineGroupVm>> ListLineGroupsAsync(CancellationToken ct = default) =>
        PostAsync<List<LineGroupVm>>("api/Master/line-groups/list", new { }, ct)!;

    public Task SaveLineGroupsAsync(List<LineGroupVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/line-groups/save", rows, ct)!;

    public Task DeleteLineGroupsAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/line-groups/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<LineGroupLineVm>> ListLineGroupLinesAsync(CancellationToken ct = default) =>
        PostAsync<List<LineGroupLineVm>>("api/Master/line-group-lines/list", new { }, ct)!;

    public Task SaveLineGroupLinesAsync(List<LineGroupLineVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/line-group-lines/save", rows, ct)!;

    public Task DeleteLineGroupLinesAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/line-group-lines/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<MonthlyTargetVm>> ListMonthlyTargetsAsync(CancellationToken ct = default) =>
        PostAsync<List<MonthlyTargetVm>>("api/Master/monthly-targets/list", new { }, ct)!;

    public Task SaveMonthlyTargetsAsync(List<MonthlyTargetVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/monthly-targets/save", rows, ct)!;

    public Task DeleteMonthlyTargetsAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/monthly-targets/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<StatsMonthVm>> GetMonthlyStatsAsync(StatsQueryVm query, CancellationToken ct = default) =>
        PostAsync<List<StatsMonthVm>>("api/Master/stats/monthly", query, ct)!;

    public Task<ChartStatsVm> GetChartStatsAsync(ChartStatsQueryVm query, CancellationToken ct = default) =>
        PostAsync<ChartStatsVm>("api/Master/stats/chart", query, ct)!;

    public Task<List<TemplateVm>> ListAllTemplatesAsync(CancellationToken ct = default) =>
        PostAsync<List<TemplateVm>>("api/Master/stats/templates", new { }, ct)!;

    public Task<List<ProjectVm>> ListProjectsAsync(CancellationToken ct = default) =>
        PostAsync<List<ProjectVm>>("api/Master/projects/list", new { }, ct)!;

    public Task SaveProjectsAsync(List<ProjectVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/projects/save", rows, ct)!;

    public Task SaveProjectContentAsync(long projectId, string? contentHtml, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/projects/content", new ProjectContentVm
        {
            ProjectId = projectId,
            ContentHtml = contentHtml
        }, ct)!;

    public Task DeleteProjectsAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/projects/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<ProjectVm>> ListSelectableProjectsAsync(CancellationToken ct = default) =>
        PostAsync<List<ProjectVm>>("api/Templates/projects/selectable", new { }, ct)!;

    public Task<List<ProjectImageVm>> ListProjectImagesForTemplateAsync(long projectId, CancellationToken ct = default) =>
        PostAsync<List<ProjectImageVm>>("api/Templates/projects/images", new ProjectIdRequestVm { ProjectId = projectId }, ct)!;

    public Task<List<ProjectImageVm>> ListProjectImagesAsync(long projectId, CancellationToken ct = default) =>
        PostAsync<List<ProjectImageVm>>("api/Master/project-images/list", new ProjectIdRequestVm { ProjectId = projectId }, ct)!;

    public Task SaveProjectImagesAsync(List<ProjectImageVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/project-images/save", rows, ct)!;

    public Task DeleteProjectImagesAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/project-images/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<UserAdminVm>> ListUsersAsync(CancellationToken ct = default) =>
        PostAsync<List<UserAdminVm>>("api/Master/users/list", new { }, ct)!;

    public Task SaveUsersAsync(List<UserAdminVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Master/users/save", rows, ct)!;

    public Task<List<TemplateVm>> ListPublicTemplatesAsync(CancellationToken ct = default) =>
        PostAsync<List<TemplateVm>>("api/Templates/templates/public/list", new { }, ct)!;

    public Task SavePublicTemplatesAsync(List<TemplateVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/templates/public/save", rows, ct)!;

    public Task DeletePublicTemplatesAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/templates/public/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<PublicTemplateProjectCheckVm>> ListPublicTemplateProjectsAsync(long templateId, CancellationToken ct = default) =>
        PostAsync<List<PublicTemplateProjectCheckVm>>("api/Templates/templates/public/projects/list", new IdRequestVm { Id = templateId }, ct)!;

    public Task SavePublicTemplateProjectsAsync(long templateId, List<long> projectIds, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/templates/public/projects/save", new SavePublicTemplateProjectsVm
        {
            TemplateId = templateId,
            ProjectIds = projectIds
        }, ct)!;

    public Task<List<TemplateVm>> ListTemplatesAsync(CancellationToken ct = default) =>
        PostAsync<List<TemplateVm>>("api/Templates/templates/list", new { }, ct)!;

    public Task SaveTemplatesAsync(List<TemplateVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/templates/save", rows, ct)!;

    public Task DeleteTemplatesAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/templates/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<TaskPreviewVm> PreviewTemplateAsync(TemplatePreviewRequestVm request, CancellationToken ct = default) =>
        PostAsync<TaskPreviewVm>("api/Templates/templates/preview", request, ct)!;

    public Task<List<TemplateProjectVm>> ListTemplateProjectsAsync(long templateId, CancellationToken ct = default) =>
        PostAsync<List<TemplateProjectVm>>("api/Templates/template-projects/list", new IdRequestVm { Id = templateId }, ct)!;

    public Task SaveTemplateProjectsAsync(List<TemplateProjectVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/template-projects/save", rows, ct)!;

    public Task DeleteTemplateProjectsAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/template-projects/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public Task<List<TemplateProjectImageVm>> ListTemplateProjectImagesAsync(long templateProjectId, CancellationToken ct = default) =>
        PostAsync<List<TemplateProjectImageVm>>("api/Templates/template-project-images/list", new TemplateProjectIdRequestVm { TemplateProjectId = templateProjectId }, ct)!;

    public Task SaveTemplateProjectImagesAsync(List<TemplateProjectImageVm> rows, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/template-project-images/save", rows, ct)!;

    public Task DeleteTemplateProjectImagesAsync(List<long> ids, CancellationToken ct = default) =>
        PostAsync<EmptyResultVm>("api/Templates/template-project-images/delete", new DeleteIdsRequestVm { Ids = ids }, ct)!;

    public async Task<UploadResultVm> UploadFileAsync(string filePath, CancellationToken ct = default)
    {
        Busy.Enter();
        try
        {
            await using var fs = File.OpenRead(filePath);
            using var content = new MultipartFormDataContent();
            content.Add(new StreamContent(fs), "file", Path.GetFileName(filePath));
            var response = await http.PostAsync("api/Upload/file", content, ct);
            var envelope = await response.Content.ReadFromJsonAsync<ApiResult<UploadResultVm>>(JsonOptions, ct);
            if (envelope is null || !envelope.Success)
                throw new InvalidOperationException(envelope?.Message ?? "上传失败");
            return envelope.Data ?? throw new InvalidOperationException("上传失败");
        }
        finally
        {
            Busy.Exit();
        }
    }

    public Task<List<TaskListItemVm>> QueryTasksAsync(TaskQueryVm query, CancellationToken ct = default) =>
        PostAsync<List<TaskListItemVm>>("api/Tasks/query", query, ct)!;

    public Task<TaskPreviewVm> GetTaskPreviewAsync(long taskId, CancellationToken ct = default) =>
        PostAsync<TaskPreviewVm>("api/Tasks/get", new IdRequestVm { Id = taskId }, ct)!;

    private async Task<T?> PostAsync<T>(string path, object body, CancellationToken ct)
    {
        Busy.Enter();
        try
        {
            var response = await http.PostAsJsonAsync(path, body, ct);
            var envelope = await response.Content.ReadFromJsonAsync<ApiResult<T>>(JsonOptions, ct);
            if (envelope is null || !envelope.Success)
                throw new InvalidOperationException(envelope?.Message ?? "请求失败");
            return envelope.Data;
        }
        finally
        {
            Busy.Exit();
        }
    }
}
