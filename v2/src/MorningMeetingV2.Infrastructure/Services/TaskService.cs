using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Entities;
using DomainTaskStatus = MorningMeetingV2.Domain.Enums.TaskStatus;
using MorningMeetingV2.Domain.Enums;
using SqlSugar;

namespace MorningMeetingV2.Infrastructure.Services;

public class TaskService(ISqlSugarClient db) : ITaskService
{
    public async Task<long> CreateTaskAsync(long userId, CreateTaskRequestVm request, CancellationToken ct = default)
    {
        var group = await db.Queryable<MmLineGroup>().InSingleAsync(request.LineGroupId);
        if (!group.IsActive)
            throw new BusinessException("线别组不可用。", "line_group_inactive");

        var template = await db.Queryable<MmTemplate>().InSingleAsync(request.TemplateId);
        if (template.OwnerUserId != userId)
            throw new BusinessException("不能使用其他账户的模板。", "template_forbidden");
        if (!template.IsActive)
            throw new BusinessException("模板不可用。", "template_inactive");

        await TemplateExpiry.PurgeAsync(db, template.Id);
        var templateProjects = await db.Queryable<MmTemplateProject>()
            .Where(tp => tp.TemplateId == request.TemplateId && tp.IsEnabled)
            .OrderBy(tp => tp.SortOrder)
            .ToListAsync();

        if (templateProjects.Count == 0)
            throw new BusinessException("模板未包含可用项目。", "template_empty");

        var taskDate = request.TaskDate.ToDateTime(TimeOnly.MinValue);
        var creator = await db.Queryable<MmAppUser>().InSingleAsync(userId);
        var taskId = await db.Insertable(new MmTask
        {
            LineGroupId = request.LineGroupId,
            LineGroupName = group.Name,
            TaskDate = taskDate,
            TemplateId = request.TemplateId,
            TemplateName = template.Name,
            CreatedByUserId = userId,
            CreatedByName = creator.DisplayName,
            Status = DomainTaskStatus.InProgress,
            IsOnDisplay = false,
            CreatedAt = DateTime.UtcNow
        }).ExecuteReturnBigIdentityAsync();

        foreach (var tp in templateProjects)
        {
            var project = await db.Queryable<MmProject>().InSingleAsync(tp.ProjectId);
            var taskProjectId = await db.Insertable(new MmTaskProject
            {
                TaskId = taskId,
                SourceProjectId = project.Id,
                Name = project.Name,
                SortOrder = tp.SortOrder,
                DisplayKind = project.DisplayKind,
                ContentHtml = project.ContentHtml
            }).ExecuteReturnBigIdentityAsync();

            var images = new List<(string Path, string? FileName, int Sort)>();

            var projectImages = await db.Queryable<MmProjectImage>()
                .Where(i => i.ProjectId == project.Id)
                .OrderBy(i => i.SortOrder)
                .ToListAsync();
            foreach (var img in projectImages)
                images.Add((img.RelativePath, img.FileName, img.SortOrder));

            var templateImages = await db.Queryable<MmTemplateProjectImage>()
                .Where(i => i.TemplateProjectId == tp.Id)
                .OrderBy(i => i.SortOrder)
                .ToListAsync();
            var baseSort = projectImages.Count;
            foreach (var img in templateImages)
                images.Add((img.RelativePath, img.FileName, baseSort + img.SortOrder));

            foreach (var img in images.OrderBy(x => x.Sort))
            {
                await db.Insertable(new MmTaskProjectImage
                {
                    TaskProjectId = taskProjectId,
                    RelativePath = img.Path,
                    FileName = img.FileName,
                    SortOrder = img.Sort
                }).ExecuteCommandAsync();
            }
        }

        return taskId;
    }

    public async Task<TaskPreviewVm> GetTaskPreviewAsync(long taskId, string? publicBaseUrl, CancellationToken ct = default)
    {
        var task = await db.Queryable<MmTask>().InSingleAsync(taskId);
        var projects = await db.Queryable<MmTaskProject>().Where(p => p.TaskId == taskId).OrderBy(p => p.SortOrder).ToListAsync();
        var lineGroupName = task.LineGroupName;
        if (string.IsNullOrWhiteSpace(lineGroupName))
        {
            var group = (await db.Queryable<MmLineGroup>().Where(g => g.Id == task.LineGroupId).Take(1).ToListAsync()).FirstOrDefault();
            lineGroupName = group?.Name ?? "";
        }

        var vm = new TaskPreviewVm
        {
            TaskId = taskId,
            TaskDate = DateOnly.FromDateTime(task.TaskDate),
            MappedDate = task.MappedDate is null ? null : DateOnly.FromDateTime(task.MappedDate.Value),
            LineGroupName = lineGroupName,
            Status = task.Status,
            IsOnDisplay = task.IsOnDisplay,
            Projects = []
        };

        foreach (var p in projects)
        {
            var imgs = await db.Queryable<MmTaskProjectImage>()
                .Where(i => i.TaskProjectId == p.Id)
                .OrderBy(i => i.SortOrder)
                .ToListAsync();
            vm.Projects.Add(new TaskPreviewProjectVm
            {
                Name = p.Name,
                SortOrder = p.SortOrder,
                DisplayKind = p.DisplayKind,
                ContentHtml = p.ContentHtml,
                ImageUrls = imgs.Select(i => ToUrl(publicBaseUrl, i.RelativePath)).ToList()
            });
        }

        return vm;
    }

    public async Task CompleteTrainingAsync(long userId, long taskId, CancellationToken ct = default)
    {
        var task = await db.Queryable<MmTask>().InSingleAsync(taskId);
        EnsureInProgress(task);
        await db.Updateable<MmTask>()
            .SetColumns(t => new MmTask
            {
                Status = DomainTaskStatus.Completed,
                CompletionKind = Domain.Enums.CompletionKind.Training,
                CompletedAt = DateTime.UtcNow
            })
            .Where(t => t.Id == taskId)
            .ExecuteCommandAsync();
    }

    public async Task CompleteWithPhotoAsync(long userId, CompletePhotoRequestVm request, CancellationToken ct = default)
    {
        if (request.RelativePaths.Count == 0)
            throw new BusinessException("请至少上传一张照片。", "photo_required");

        var task = await db.Queryable<MmTask>().InSingleAsync(request.TaskId);
        EnsureInProgress(task);

        foreach (var path in request.RelativePaths)
        {
            await db.Insertable(new MmTaskCompletionPhoto
            {
                TaskId = request.TaskId,
                RelativePath = path,
                FileName = Path.GetFileName(path),
                CreatedAt = DateTime.UtcNow
            }).ExecuteCommandAsync();
        }

        await db.Updateable<MmTask>()
            .SetColumns(t => new MmTask
            {
                Status = DomainTaskStatus.Completed,
                CompletionKind = Domain.Enums.CompletionKind.Photo,
                CompletedAt = DateTime.UtcNow
            })
            .Where(t => t.Id == request.TaskId)
            .ExecuteCommandAsync();
    }

    public async Task SetOnDisplayAsync(long userId, long taskId, CancellationToken ct = default)
    {
        var task = await db.Queryable<MmTask>().InSingleAsync(taskId);
        var taskDate = task.TaskDate.Date;

        await db.Updateable<MmTask>()
            .SetColumns(t => t.IsOnDisplay == false)
            .Where(t => t.LineGroupId == task.LineGroupId && t.TaskDate == taskDate && t.IsOnDisplay)
            .ExecuteCommandAsync();

        await db.Updateable<MmTask>()
            .SetColumns(t => t.IsOnDisplay == true)
            .Where(t => t.Id == taskId)
            .ExecuteCommandAsync();
    }

    public async Task DeleteTaskAsync(long taskId, CancellationToken ct = default)
    {
        var task = await db.Queryable<MmTask>().InSingleAsync(taskId);
        if (task.Status == DomainTaskStatus.Completed)
            throw new BusinessException("已完成的任务不能删除。", "task_completed");

        var projectIds = await db.Queryable<MmTaskProject>()
            .Where(p => p.TaskId == taskId)
            .Select(p => p.Id)
            .ToListAsync();
        if (projectIds.Count > 0)
        {
            await db.Deleteable<MmTaskProjectImage>()
                .Where(i => projectIds.Contains(i.TaskProjectId))
                .ExecuteCommandAsync();
        }

        await db.Deleteable<MmTaskCompletionPhoto>().Where(p => p.TaskId == taskId).ExecuteCommandAsync();
        await db.Deleteable<MmTaskProject>().Where(p => p.TaskId == taskId).ExecuteCommandAsync();
        await db.Deleteable<MmTask>().Where(t => t.Id == taskId).ExecuteCommandAsync();
    }

    public async Task SetReviewAsync(long taskId, DateOnly reviewDate, CancellationToken ct = default)
    {
        var task = await db.Queryable<MmTask>().InSingleAsync(taskId);
        if (DateOnly.FromDateTime(task.TaskDate) == reviewDate)
            return;

        var mapped = reviewDate.ToDateTime(TimeOnly.MinValue);
        await db.Updateable<MmTask>()
            .SetColumns(t => t.MappedDate == mapped)
            .Where(t => t.Id == taskId)
            .ExecuteCommandAsync();
    }

    public async Task<List<TaskListItemVm>> QueryTasksAsync(TaskQueryVm query, CancellationToken ct = default)
    {
        List<long>? userIds = query.UserIds is { Count: > 0 }
            ? query.UserIds
            : query.UserId is long oneUser ? [oneUser] : null;

        List<long>? groupIds = query.LineGroupIds is { Count: > 0 } ? query.LineGroupIds : null;
        if (groupIds is null && query.LineId is long lineId)
            groupIds = await db.Queryable<MmLineGroupLine>().Where(x => x.LineId == lineId).Select(x => x.LineGroupId).ToListAsync();

        List<long>? projectTaskIds = null;
        if (query.ProjectIds is { Count: > 0 } projectIds)
        {
            projectTaskIds = await db.Queryable<MmTaskProject>()
                .Where(p => p.SourceProjectId != null && projectIds.Contains(p.SourceProjectId.Value))
                .Select(p => p.TaskId)
                .Distinct()
                .ToListAsync();
            if (projectTaskIds.Count == 0)
                return [];
        }

        var q = db.Queryable<MmTask>().OrderBy(t => t.CreatedAt, OrderByType.Desc);
        q = ApplyTaskFilters(q, userIds, groupIds, projectTaskIds);

        if (query.DateFrom.HasValue)
        {
            var from = query.DateFrom.Value.ToDateTime(TimeOnly.MinValue);
            q = q.Where(t => t.TaskDate >= from);
        }

        if (query.DateTo.HasValue)
        {
            var toExclusive = query.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            q = q.Where(t => t.TaskDate < toExclusive);
        }

        var tasks = await q.ToListAsync();
        if (query.DateFrom.HasValue || query.DateTo.HasValue)
        {
            var mappedQuery = ApplyTaskFilters(db.Queryable<MmTask>().Where(t => t.MappedDate != null), userIds, groupIds, projectTaskIds);
            if (query.DateFrom.HasValue)
            {
                var from = query.DateFrom.Value.ToDateTime(TimeOnly.MinValue);
                mappedQuery = mappedQuery.Where(t => t.MappedDate != null && t.MappedDate.Value >= from);
            }
            if (query.DateTo.HasValue)
            {
                var toExclusive = query.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                mappedQuery = mappedQuery.Where(t => t.MappedDate != null && t.MappedDate.Value < toExclusive);
            }

            var seen = tasks.Select(t => t.Id).ToHashSet();
            foreach (var row in await mappedQuery.ToListAsync())
            {
                if (seen.Add(row.Id))
                    tasks.Add(row);
            }
            tasks = tasks.OrderByDescending(t => t.CreatedAt).ToList();
        }

        if (tasks.Count == 0)
            return [];

        var missingGroupIds = tasks.Where(t => string.IsNullOrWhiteSpace(t.LineGroupName)).Select(t => t.LineGroupId).Distinct().ToList();
        var missingTemplateIds = tasks.Where(t => string.IsNullOrWhiteSpace(t.TemplateName) && t.TemplateId.HasValue).Select(t => t.TemplateId!.Value).Distinct().ToList();
        var missingUserIds = tasks.Where(t => string.IsNullOrWhiteSpace(t.CreatedByName)).Select(t => t.CreatedByUserId).Distinct().ToList();
        var groups = missingGroupIds.Count == 0
            ? new Dictionary<long, MmLineGroup>()
            : (await db.Queryable<MmLineGroup>().Where(g => missingGroupIds.Contains(g.Id)).ToListAsync()).ToDictionary(g => g.Id);
        var templates = missingTemplateIds.Count == 0
            ? new Dictionary<long, MmTemplate>()
            : (await db.Queryable<MmTemplate>().Where(t => missingTemplateIds.Contains(t.Id)).ToListAsync()).ToDictionary(t => t.Id);
        var users = missingUserIds.Count == 0
            ? new Dictionary<long, MmAppUser>()
            : (await db.Queryable<MmAppUser>().Where(u => missingUserIds.Contains(u.Id)).ToListAsync()).ToDictionary(u => u.Id);

        return tasks.Select(t => new TaskListItemVm
        {
            Id = t.Id,
            LineGroupId = t.LineGroupId,
            LineGroupName = string.IsNullOrWhiteSpace(t.LineGroupName) ? groups.GetValueOrDefault(t.LineGroupId)?.Name ?? "" : t.LineGroupName,
            TaskDate = DateOnly.FromDateTime(t.TaskDate),
            MappedDate = t.MappedDate is null ? null : DateOnly.FromDateTime(t.MappedDate.Value),
            Status = t.Status,
            IsOnDisplay = t.IsOnDisplay,
            TemplateName = string.IsNullOrWhiteSpace(t.TemplateName)
                ? (t.TemplateId.HasValue ? templates.GetValueOrDefault(t.TemplateId.Value)?.Name ?? "" : "")
                : t.TemplateName,
            CreatedByName = string.IsNullOrWhiteSpace(t.CreatedByName) ? users.GetValueOrDefault(t.CreatedByUserId)?.DisplayName ?? "" : t.CreatedByName,
            CreatedAt = t.CreatedAt
        }).ToList();
    }

    private static ISugarQueryable<MmTask> ApplyTaskFilters(
        ISugarQueryable<MmTask> query,
        List<long>? userIds,
        List<long>? groupIds,
        List<long>? projectTaskIds)
    {
        if (userIds is not null)
            query = query.Where(t => userIds.Contains(t.CreatedByUserId));
        if (groupIds is not null)
            query = query.Where(t => groupIds.Contains(t.LineGroupId));
        if (projectTaskIds is not null)
            query = query.Where(t => projectTaskIds.Contains(t.Id));
        return query;
    }

    private static void EnsureInProgress(MmTask task)
    {
        if (task.Status == DomainTaskStatus.Completed)
            throw new BusinessException("任务已完成。", "task_completed");
    }

    private static string ToUrl(string? baseUrl, string relativePath) =>
        MediaUrlHelper.ToUrl(baseUrl, relativePath);
}
