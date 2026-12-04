using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Entities;
using DomainTaskStatus = MorningMeetingV2.Domain.Enums.TaskStatus;
using SqlSugar;

namespace MorningMeetingV2.Infrastructure.Services;

public partial class MasterDataService(ISqlSugarClient db) : IMasterDataService
{
    public async Task<List<LineVm>> ListLinesAsync(CancellationToken ct = default) =>
        await db.Queryable<MmLine>().OrderBy(l => l.SortOrder).Select(l => new LineVm
        {
            Id = l.Id,
            Code = l.Code,
            Name = l.Name,
            IsActive = l.IsActive,
            SortOrder = l.SortOrder
        }).ToListAsync();

    public async Task<List<LineGroupVm>> ListLineGroupsAsync(CancellationToken ct = default) =>
        await db.Queryable<MmLineGroup>().OrderBy(g => g.SortOrder).Select(g => new LineGroupVm
        {
            Id = g.Id,
            Code = g.Code,
            Name = g.Name,
            IsActive = g.IsActive,
            SortOrder = g.SortOrder
        }).ToListAsync();

    public async Task SaveLinesAsync(List<LineVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmLine
                {
                    Code = row.Code,
                    Name = row.Name,
                    IsActive = row.IsActive,
                    SortOrder = row.SortOrder,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmLine>()
                    .SetColumns(l => new MmLine { Code = row.Code, Name = row.Name, IsActive = row.IsActive, SortOrder = row.SortOrder })
                    .Where(l => l.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task SaveLineGroupsAsync(List<LineGroupVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmLineGroup
                {
                    Code = row.Code,
                    Name = row.Name,
                    IsActive = row.IsActive,
                    SortOrder = row.SortOrder,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmLineGroup>()
                    .SetColumns(g => new MmLineGroup { Code = row.Code, Name = row.Name, IsActive = row.IsActive, SortOrder = row.SortOrder })
                    .Where(g => g.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task<List<MonthlyTargetVm>> ListMonthlyTargetsAsync(CancellationToken ct = default)
    {
        var rows = await db.Queryable<MmLineGroupMonthlyTarget>()
            .Where(t => t.TemplateId != null && t.TemplateId > 0)
            .OrderBy(t => t.Year)
            .OrderBy(t => t.Month)
            .ToListAsync();
        return rows.Select(t => new MonthlyTargetVm
        {
            Id = t.Id,
            LineGroupId = t.LineGroupId,
            TemplateId = t.TemplateId ?? 0,
            Year = t.Year,
            Month = t.Month,
            TargetCount = t.TargetCount,
            Remark = t.Remark
        }).ToList();
    }

    public async Task SaveMonthlyTargetsAsync(List<MonthlyTargetVm> rows, CancellationToken ct = default)
    {
        var templateIds = rows.Where(r => r.TemplateId > 0).Select(r => r.TemplateId).Distinct().ToList();
        var publicIds = templateIds.Count == 0
            ? []
            : await db.Queryable<MmTemplate>()
                .Where(t => t.IsPublic && t.IsActive && templateIds.Contains(t.Id))
                .Select(t => t.Id)
                .ToListAsync();
        var seen = new HashSet<string>();
        foreach (var row in rows)
        {
            if (row.TemplateId <= 0 || !publicIds.Contains(row.TemplateId))
                throw new BusinessException("请选择会议类型。", "meeting_type_required");
            if (row.Year < 2000 || row.Year > 2100)
                throw new BusinessException("年份无效。", "invalid_year");
            if (row.Month < 1 || row.Month > 12)
                throw new BusinessException("月份无效。", "invalid_month");
            if (row.TargetCount < 0)
                throw new BusinessException("目标数不能小于 0。", "invalid_target");
            if (!seen.Add(row.TemplateId + ":" + row.Year + ":" + row.Month))
                throw new BusinessException("同一会议类型的年月目标不能重复。", "duplicate_target");
        }

        var existing = await db.Queryable<MmLineGroupMonthlyTarget>()
            .Where(t => t.TemplateId != null && t.TemplateId > 0)
            .ToListAsync();
        foreach (var row in rows)
        {
            if (existing.Any(e => e.Id != row.Id && e.TemplateId == row.TemplateId && e.Year == row.Year && e.Month == row.Month))
                throw new BusinessException("同一会议类型的年月目标不能重复。", "duplicate_target");
        }

        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmLineGroupMonthlyTarget
                {
                    LineGroupId = 0,
                    TemplateId = row.TemplateId,
                    Year = row.Year,
                    Month = row.Month,
                    TargetCount = row.TargetCount,
                    Remark = row.Remark
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmLineGroupMonthlyTarget>()
                    .SetColumns(t => new MmLineGroupMonthlyTarget
                    {
                        TemplateId = row.TemplateId,
                        Year = row.Year,
                        Month = row.Month,
                        TargetCount = row.TargetCount,
                        Remark = row.Remark
                    })
                    .Where(t => t.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task<List<StatsMonthVm>> GetMonthlyStatsAsync(StatsQueryVm query, CancellationToken ct = default)
    {
        if (query.Year < 2000 || query.Year > 2100)
            throw new BusinessException("年份无效。", "invalid_year");
        if (query.Month < 1 || query.Month > 12)
            throw new BusinessException("月份无效。", "invalid_month");

        var lineGroupIds = query.LineGroupIds ?? [];
        var templateIds = query.TemplateIds ?? [];
        var groups = await db.Queryable<MmLineGroup>()
            .Where(g => g.IsActive)
            .OrderBy(g => g.SortOrder)
            .ToListAsync();
        if (lineGroupIds.Count > 0)
            groups = groups.Where(g => lineGroupIds.Contains(g.Id)).ToList();

        var templates = await db.Queryable<MmTemplate>()
            .Where(t => t.IsPublic && t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync();
        if (templateIds.Count > 0)
            templates = templates.Where(t => templateIds.Contains(t.Id)).ToList();

        var targets = await db.Queryable<MmLineGroupMonthlyTarget>()
            .Where(t => t.Year == query.Year && t.Month == query.Month && t.TemplateId != null && t.TemplateId > 0)
            .ToListAsync();
        var targetMap = targets
            .GroupBy(t => t.TemplateId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.TargetCount));

        var from = new DateTime(query.Year, query.Month, 1);
        var to = from.AddMonths(1);
        var taskQuery = db.Queryable<MmTask>()
            .Where(t => t.TaskDate >= from && t.TaskDate < to && t.TemplateId != null);
        if (lineGroupIds.Count > 0)
            taskQuery = taskQuery.Where(t => lineGroupIds.Contains(t.LineGroupId));
        var tasks = await taskQuery.Select(t => new
        {
            t.LineGroupId,
            t.TemplateId,
            t.Status
        }).ToListAsync();

        var usedIds = tasks.Where(t => t.TemplateId is > 0).Select(t => t.TemplateId!.Value).Distinct().ToList();
        var used = usedIds.Count == 0
            ? []
            : await db.Queryable<MmTemplate>().Where(t => usedIds.Contains(t.Id)).ToListAsync();
        var publicOf = used.ToDictionary(
            t => t.Id,
            t => t.SourcePublicTemplateId is > 0 ? t.SourcePublicTemplateId.Value : t.IsPublic ? t.Id : 0L);

        var completedMap = new Dictionary<(long GroupId, long TemplateId), int>();
        var inProgressMap = new Dictionary<(long GroupId, long TemplateId), int>();
        foreach (var task in tasks)
        {
            if (task.TemplateId is not > 0 || !publicOf.TryGetValue(task.TemplateId.Value, out var publicId) || publicId <= 0)
                continue;
            if (templateIds.Count > 0 && !templateIds.Contains(publicId))
                continue;
            var key = (task.LineGroupId, publicId);
            if (task.Status == DomainTaskStatus.Completed)
                completedMap[key] = completedMap.GetValueOrDefault(key) + 1;
            else if (task.Status == DomainTaskStatus.InProgress)
                inProgressMap[key] = inProgressMap.GetValueOrDefault(key) + 1;
        }

        var rows = new List<StatsMonthVm>();
        foreach (var group in groups)
        {
            foreach (var template in templates)
            {
                targetMap.TryGetValue(template.Id, out var targetCount);
                var key = (group.Id, template.Id);
                completedMap.TryGetValue(key, out var actualCount);
                inProgressMap.TryGetValue(key, out var inProgressCount);
                if (targetCount <= 0 && actualCount <= 0 && inProgressCount <= 0)
                    continue;
                rows.Add(new StatsMonthVm
                {
                    LineGroupId = group.Id,
                    LineGroupName = group.Name,
                    TemplateId = template.Id,
                    TemplateName = template.Name,
                    Year = query.Year,
                    Month = query.Month,
                    TargetCount = targetCount,
                    ActualCount = actualCount,
                    InProgressCount = inProgressCount
                });
            }
        }

        return rows;
    }

    public async Task DeleteLinesAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        if (await db.Queryable<MmLineGroupLine>().AnyAsync(x => ids.Contains(x.LineId)))
            throw new BusinessException("线别仍被组-线关系引用，无法删除");
        await db.Deleteable<MmLine>().In(ids).ExecuteCommandAsync();
    }

    public async Task DeleteLineGroupsAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        if (await db.Queryable<MmLineGroupLine>().AnyAsync(x => ids.Contains(x.LineGroupId)))
            throw new BusinessException("线别组仍被组-线关系引用，无法删除");
        if (await db.Queryable<MmTask>().AnyAsync(x => ids.Contains(x.LineGroupId)))
            throw new BusinessException("线别组仍被任务引用，无法删除");
        if (await db.Queryable<MmLineGroupMonthlyTarget>().AnyAsync(x => ids.Contains(x.LineGroupId)))
            throw new BusinessException("线别组仍被任务目标引用，无法删除");
        if (await db.Queryable<MmLineGroupAccount>().AnyAsync(x => ids.Contains(x.LineGroupId)))
            throw new BusinessException("线别组仍被大屏账号引用，无法删除");
        if (await db.Queryable<MmUserLineGroupScope>().AnyAsync(x => ids.Contains(x.LineGroupId)))
            throw new BusinessException("线别组仍被用户范围引用，无法删除");
        await db.Deleteable<MmLineGroup>().In(ids).ExecuteCommandAsync();
    }

    public async Task DeleteMonthlyTargetsAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count > 0)
            await db.Deleteable<MmLineGroupMonthlyTarget>().In(ids).ExecuteCommandAsync();
    }
}
