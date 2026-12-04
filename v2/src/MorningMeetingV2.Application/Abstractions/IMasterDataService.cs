using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Application.Abstractions;

public interface IMasterDataService
{
    Task<List<LineVm>> ListLinesAsync(CancellationToken ct = default);
    Task<List<LineGroupVm>> ListLineGroupsAsync(CancellationToken ct = default);
    Task SaveLinesAsync(List<LineVm> rows, CancellationToken ct = default);
    Task DeleteLinesAsync(List<long> ids, CancellationToken ct = default);
    Task SaveLineGroupsAsync(List<LineGroupVm> rows, CancellationToken ct = default);
    Task DeleteLineGroupsAsync(List<long> ids, CancellationToken ct = default);
    Task<List<MonthlyTargetVm>> ListMonthlyTargetsAsync(CancellationToken ct = default);
    Task SaveMonthlyTargetsAsync(List<MonthlyTargetVm> rows, CancellationToken ct = default);
    Task DeleteMonthlyTargetsAsync(List<long> ids, CancellationToken ct = default);
    Task<List<StatsMonthVm>> GetMonthlyStatsAsync(StatsQueryVm query, CancellationToken ct = default);
    Task<ChartStatsVm> GetChartStatsAsync(ChartStatsQueryVm query, CancellationToken ct = default);
    Task<List<TemplateVm>> ListAllTemplatesAsync(CancellationToken ct = default);

    Task<List<LineGroupLineVm>> ListLineGroupLinesAsync(CancellationToken ct = default);
    Task SaveLineGroupLinesAsync(List<LineGroupLineVm> rows, CancellationToken ct = default);
    Task DeleteLineGroupLinesAsync(List<long> ids, CancellationToken ct = default);

    Task<List<UserAdminVm>> ListUsersAsync(CancellationToken ct = default);
    Task SaveUsersAsync(List<UserAdminVm> rows, CancellationToken ct = default);

    Task<List<LineGroupAccountVm>> ListLineGroupAccountsAsync(CancellationToken ct = default);
    Task SaveLineGroupAccountsAsync(List<LineGroupAccountVm> rows, CancellationToken ct = default);

    Task<List<ProjectVm>> ListProjectsAsync(CancellationToken ct = default);
    Task SaveProjectsAsync(List<ProjectVm> rows, CancellationToken ct = default);
    Task SaveProjectContentAsync(long projectId, string? contentHtml, CancellationToken ct = default);
    Task DeleteProjectsAsync(List<long> ids, CancellationToken ct = default);

    Task<List<ProjectImageVm>> ListProjectImagesAsync(long projectId, CancellationToken ct = default);
    Task SaveProjectImagesAsync(List<ProjectImageVm> rows, CancellationToken ct = default);
    Task DeleteProjectImagesAsync(List<long> ids, CancellationToken ct = default);

    Task<List<ProjectVm>> ListSelectableProjectsAsync(CancellationToken ct = default);

    Task<List<TemplateVm>> ListTemplatesAsync(long userId, CancellationToken ct = default);
    Task SaveTemplatesAsync(long userId, List<TemplateVm> rows, CancellationToken ct = default);
    Task DeleteTemplatesAsync(long userId, List<long> ids, CancellationToken ct = default);

    Task<List<TemplateProjectVm>> ListTemplateProjectsAsync(long userId, long templateId, CancellationToken ct = default);
    Task SaveTemplateProjectsAsync(long userId, List<TemplateProjectVm> rows, CancellationToken ct = default);
    Task DeleteTemplateProjectsAsync(long userId, List<long> ids, CancellationToken ct = default);

    Task<List<TemplateProjectImageVm>> ListTemplateProjectImagesAsync(long userId, long templateProjectId, CancellationToken ct = default);
    Task SaveTemplateProjectImagesAsync(long userId, List<TemplateProjectImageVm> rows, CancellationToken ct = default);
    Task DeleteTemplateProjectImagesAsync(long userId, List<long> ids, CancellationToken ct = default);

    Task<TaskPreviewVm> GetTemplatePreviewAsync(long userId, TemplatePreviewRequestVm request, string? publicBaseUrl, CancellationToken ct = default);

    Task<List<TemplateVm>> ListActiveTemplatesAsync(long userId, CancellationToken ct = default);

    Task<List<TemplateVm>> ListPublicTemplatesAsync(CancellationToken ct = default);
    Task SavePublicTemplatesAsync(long userId, List<TemplateVm> rows, CancellationToken ct = default);
    Task DeletePublicTemplatesAsync(List<long> ids, CancellationToken ct = default);
    Task<List<PublicTemplateProjectCheckVm>> ListPublicTemplateProjectsAsync(long templateId, CancellationToken ct = default);
    Task SavePublicTemplateProjectsAsync(long templateId, List<long> projectIds, CancellationToken ct = default);
}
