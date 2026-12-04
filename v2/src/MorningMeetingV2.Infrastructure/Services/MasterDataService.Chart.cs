using MorningMeetingV2.Application;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Entities;
using DomainTaskStatus = MorningMeetingV2.Domain.Enums.TaskStatus;

namespace MorningMeetingV2.Infrastructure.Services;

public partial class MasterDataService
{
    public async Task<List<TemplateVm>> ListAllTemplatesAsync(CancellationToken ct = default) =>
        await db.Queryable<MmTemplate>().Where(t => !t.IsPublic).OrderBy(t => t.Name).Select(t => new TemplateVm
        {
            Id = t.Id,
            Name = t.Name,
            IsActive = t.IsActive,
            Version = t.Version,
            Remark = t.Remark
        }).ToListAsync();

    public async Task<ChartStatsVm> GetChartStatsAsync(ChartStatsQueryVm query, CancellationToken ct = default)
    {
        if (query.Year < 2000 || query.Year > 2100)
            throw new BusinessException("年份无效。", "invalid_year");
        if (query.Month < 0 || query.Month > 12)
            throw new BusinessException("月份无效。", "invalid_month");

        var from = new DateTime(query.Year, query.Month == 0 ? 1 : query.Month, 1);
        var to = query.Month == 0 ? from.AddYears(1) : from.AddMonths(1);

        var lineGroupIds = query.LineGroupIds ?? [];
        var templateIds = query.TemplateIds ?? [];
        var groups = await db.Queryable<MmLineGroup>().OrderBy(g => g.SortOrder).ToListAsync();
        var templateRows = await db.Queryable<MmTemplate>().ToListAsync();
        var targets = await db.Queryable<MmLineGroupMonthlyTarget>()
            .Where(t => t.Year == query.Year && t.TemplateId != null && t.TemplateId > 0)
            .ToListAsync();
        if (query.Month > 0)
            targets = targets.Where(t => t.Month == query.Month).ToList();
        if (templateIds.Count > 0)
        {
            var publicIds = templateRows
                .Where(t => templateIds.Contains(t.Id))
                .Select(t => t.SourcePublicTemplateId is > 0 ? t.SourcePublicTemplateId.Value : t.IsPublic ? t.Id : 0)
                .Where(id => id > 0)
                .ToHashSet();
            targets = targets.Where(t => t.TemplateId is > 0 && publicIds.Contains(t.TemplateId.Value)).ToList();
        }

        var taskQuery = db.Queryable<MmTask>().Where(t => t.TaskDate >= from && t.TaskDate < to);
        if (lineGroupIds.Count > 0)
            taskQuery = taskQuery.Where(t => lineGroupIds.Contains(t.LineGroupId));
        if (templateIds.Count > 0)
            taskQuery = taskQuery.Where(t => t.TemplateId != null && templateIds.Contains(t.TemplateId.Value));
        var tasks = await taskQuery.Select(t => new ChartTaskRow
        {
            Id = t.Id,
            LineGroupId = t.LineGroupId,
            LineGroupName = t.LineGroupName,
            TemplateId = t.TemplateId,
            TemplateName = t.TemplateName,
            Status = t.Status,
            TaskDate = t.TaskDate
        }).ToListAsync();

        var completed = tasks.Where(t => t.Status == DomainTaskStatus.Completed).ToList();
        var groupIds = VisibleGroupIds(lineGroupIds, groups, tasks, targets);
        var lineGroups = groupIds.Select(id => new ChartBarVm
        {
            Id = id,
            Label = GroupName(id, groups, tasks),
            Completed = completed.Count(t => t.LineGroupId == id),
            Target = 0
        }).ToList();

        List<ChartBarVm> trend;
        if (query.Month == 0)
        {
            trend = Enumerable.Range(1, 12).Select(month => new ChartBarVm
            {
                Id = month,
                Label = month + "月",
                Completed = completed.Count(t => t.TaskDate.Month == month),
                Target = targets.Where(t => t.Month == month).Sum(t => t.TargetCount)
            }).ToList();
        }
        else
        {
            trend = lineGroups;
        }

        var templates = completed
            .GroupBy(t => t.TemplateId ?? 0)
            .Select(g => new ChartBarVm
            {
                Id = g.Key,
                Label = g.Key == 0
                    ? "未使用会议类型"
                    : MeetingTypeLabel(g.Key, templateRows, g.Select(t => t.TemplateName)),
                Completed = g.Count()
            })
            .OrderByDescending(b => b.Completed)
            .ThenBy(b => b.Label)
            .ToList();

        return new ChartStatsVm
        {
            TargetTotal = targets.Sum(t => t.TargetCount),
            CompletedCount = completed.Count,
            InProgressCount = tasks.Count(t => t.Status == DomainTaskStatus.InProgress),
            TrendByLineGroup = query.Month > 0,
            Trend = trend,
            LineGroups = lineGroups,
            Templates = templates,
            Projects = await CountProjectsAsync(completed)
        };
    }

    private async Task<List<ChartBarVm>> CountProjectsAsync(List<ChartTaskRow> completed)
    {
        if (completed.Count == 0)
            return [];

        var taskIds = completed.Select(t => t.Id).ToList();
        var rows = await db.Queryable<MmTaskProject>().Where(p => taskIds.Contains(p.TaskId)).ToListAsync();
        var seen = new HashSet<string>();
        var counts = new Dictionary<string, ChartBarVm>();
        foreach (var row in rows)
        {
            var id = row.SourceProjectId ?? 0;
            var name = string.IsNullOrWhiteSpace(row.Name) ? "未命名项目" : row.Name.Trim();
            var key = id > 0 ? "id:" + id : "name:" + name;
            if (!seen.Add(row.TaskId + "|" + key))
                continue;
            if (!counts.TryGetValue(key, out var bar))
            {
                bar = new ChartBarVm { Id = id, Label = name };
                counts[key] = bar;
            }
            bar.Completed++;
        }

        return counts.Values.OrderByDescending(b => b.Completed).ThenBy(b => b.Label).ToList();
    }

    private static string MeetingTypeLabel(long templateId, List<MmTemplate> templates, IEnumerable<string> snapshotNames)
    {
        var template = templates.FirstOrDefault(t => t.Id == templateId);
        if (template is not null)
        {
            var name = string.IsNullOrWhiteSpace(template.Name) ? "未命名模板" : template.Name.Trim();
            return name;
        }

        return FirstText(snapshotNames, "未命名模板");
    }

    private static List<long> VisibleGroupIds(
        List<long> selectedIds,
        List<MmLineGroup> groups,
        List<ChartTaskRow> tasks,
        List<MmLineGroupMonthlyTarget> targets)
    {
        if (selectedIds.Count > 0)
            return selectedIds.Distinct().ToList();

        var ids = groups.Where(g => g.IsActive).Select(g => g.Id).ToList();
        foreach (var id in tasks.Select(t => t.LineGroupId).Concat(targets.Select(t => t.LineGroupId)))
        {
            if (id > 0 && !ids.Contains(id))
                ids.Add(id);
        }
        return ids;
    }

    private static string GroupName(long id, List<MmLineGroup> groups, List<ChartTaskRow> tasks)
    {
        var group = groups.FirstOrDefault(g => g.Id == id);
        if (!string.IsNullOrWhiteSpace(group?.Name))
            return group.Name;
        if (!string.IsNullOrWhiteSpace(group?.Code))
            return group.Code;
        return FirstText(tasks.Where(t => t.LineGroupId == id).Select(t => t.LineGroupName), id.ToString());
    }

    private static string FirstText(IEnumerable<string> values, string fallback)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }
        return fallback;
    }

    private sealed class ChartTaskRow
    {
        public long Id { get; set; }
        public long LineGroupId { get; set; }
        public string LineGroupName { get; set; } = "";
        public long? TemplateId { get; set; }
        public string TemplateName { get; set; } = "";
        public DomainTaskStatus Status { get; set; }
        public DateTime TaskDate { get; set; }
    }
}
