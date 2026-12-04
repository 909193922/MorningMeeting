using MorningMeetingV2.Application;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Entities;

namespace MorningMeetingV2.Infrastructure.Services;

public partial class MasterDataService
{
    public async Task<List<TemplateVm>> ListPublicTemplatesAsync(CancellationToken ct = default) =>
        await db.Queryable<MmTemplate>().Where(t => t.IsPublic).OrderBy(t => t.Name).Select(t => new TemplateVm
        {
            Id = t.Id,
            Name = t.Name,
            IsActive = t.IsActive,
            IsPublic = t.IsPublic,
            Version = t.Version,
            Remark = t.Remark
        }).ToListAsync();

    public async Task SavePublicTemplatesAsync(long userId, List<TemplateVm> rows, CancellationToken ct = default)
    {
        var names = new List<string>();
        foreach (var row in rows)
        {
            var name = (row.Name ?? "").Trim();
            if (name.Length == 0)
                throw new BusinessException("请填写模板名称。", "template_name_required");
            names.Add(name);
            row.Name = name;
        }

        if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count)
            throw new BusinessException("公共模板名称已存在。", "template_name_duplicate");

        var ids = rows.Where(r => r.Id != 0).Select(r => r.Id).ToList();
        var existing = await db.Queryable<MmTemplate>().Where(t => t.IsPublic).ToListAsync();
        foreach (var name in names)
        {
            if (existing.Any(t => !ids.Contains(t.Id) && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new BusinessException("公共模板名称已存在。", "template_name_duplicate");
        }

        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmTemplate
                {
                    Name = row.Name,
                    IsActive = row.IsActive,
                    IsPublic = true,
                    Version = row.Version,
                    Remark = row.Remark,
                    OwnerUserId = userId,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await RequirePublicTemplateAsync(row.Id);
                await db.Updateable<MmTemplate>()
                    .SetColumns(t => new MmTemplate
                    {
                        Name = row.Name,
                        IsActive = row.IsActive,
                        Version = row.Version,
                        Remark = row.Remark
                    })
                    .Where(t => t.Id == row.Id && t.IsPublic)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task DeletePublicTemplatesAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        foreach (var id in ids)
            await RequirePublicTemplateAsync(id);

        await db.Updateable<MmTask>()
            .SetColumns(t => t.TemplateId == null)
            .Where(t => t.TemplateId != null && ids.Contains(t.TemplateId.Value))
            .ExecuteCommandAsync();

        var tpIds = await db.Queryable<MmTemplateProject>().Where(tp => ids.Contains(tp.TemplateId)).Select(tp => tp.Id).ToListAsync();
        await DeleteTemplateProjectRowsAsync(tpIds);
        await db.Deleteable<MmTemplate>().In(ids).ExecuteCommandAsync();
    }

    public async Task<List<PublicTemplateProjectCheckVm>> ListPublicTemplateProjectsAsync(long templateId, CancellationToken ct = default)
    {
        await RequirePublicTemplateAsync(templateId);
        var today = DateTime.Today;
        var projects = await db.Queryable<MmProject>()
            .Where(p => p.ExpiresOn == null || p.ExpiresOn >= today)
            .OrderBy(p => p.SortOrder)
            .ToListAsync();
        var checkedIds = await db.Queryable<MmTemplateProject>()
            .Where(tp => tp.TemplateId == templateId)
            .Select(tp => tp.ProjectId)
            .ToListAsync();
        return projects.Select(p => new PublicTemplateProjectCheckVm
        {
            ProjectId = p.Id,
            Code = p.Code,
            Name = p.Name,
            SortOrder = p.SortOrder,
            IsActive = p.IsActive,
            IsChecked = checkedIds.Contains(p.Id)
        }).ToList();
    }

    public async Task SavePublicTemplateProjectsAsync(long templateId, List<long> projectIds, CancellationToken ct = default)
    {
        await RequirePublicTemplateAsync(templateId);
        var ids = projectIds.Distinct().ToList();
        var today = DateTime.Today;
        var projects = await db.Queryable<MmProject>()
            .Where(p => ids.Contains(p.Id) && (p.ExpiresOn == null || p.ExpiresOn >= today))
            .ToListAsync();
        if (projects.Count != ids.Count)
            throw new BusinessException("项目已过期，不能加入模板。", "project_expired");

        var existing = await db.Queryable<MmTemplateProject>().Where(tp => tp.TemplateId == templateId).ToListAsync();
        var removedProjectIds = existing.Where(tp => !ids.Contains(tp.ProjectId)).Select(tp => tp.ProjectId).Distinct().ToList();
        var remove = existing.Where(tp => removedProjectIds.Contains(tp.ProjectId)).Select(tp => tp.Id).ToList();
        await DeleteTemplateProjectRowsAsync(remove);
        foreach (var project in projects)
        {
            if (existing.Any(tp => tp.ProjectId == project.Id))
                continue;
            await db.Insertable(new MmTemplateProject
            {
                TemplateId = templateId,
                ProjectId = project.Id,
                SortOrder = project.SortOrder,
                IsEnabled = project.IsActive
            }).ExecuteCommandAsync();
        }

        await SyncPersonalTemplatesFromPublicAsync(templateId, removedProjectIds);
    }

    private async Task SyncPersonalTemplatesFromPublicAsync(long publicTemplateId, List<long> removedProjectIds)
    {
        var sourceLinks = await db.Queryable<MmTemplateProject>().Where(tp => tp.TemplateId == publicTemplateId).ToListAsync();
        var projectIds = sourceLinks.Select(tp => tp.ProjectId).Distinct().ToList();
        var projects = projectIds.Count == 0
            ? []
            : await db.Queryable<MmProject>().Where(p => projectIds.Contains(p.Id)).ToListAsync();
        var personal = await db.Queryable<MmTemplate>()
            .Where(t => !t.IsPublic && t.SourcePublicTemplateId == publicTemplateId)
            .ToListAsync();
        foreach (var template in personal)
        {
            var links = await db.Queryable<MmTemplateProject>().Where(tp => tp.TemplateId == template.Id).ToListAsync();
            var remove = links.Where(l => removedProjectIds.Contains(l.ProjectId)).Select(l => l.Id).ToList();
            await DeleteTemplateProjectRowsAsync(remove);
            foreach (var project in projects)
            {
                if (links.Any(l => l.ProjectId == project.Id))
                    continue;
                await db.Insertable(new MmTemplateProject
                {
                    TemplateId = template.Id,
                    ProjectId = project.Id,
                    SortOrder = project.SortOrder,
                    IsEnabled = project.IsActive
                }).ExecuteCommandAsync();
            }
        }
    }

    private async Task SyncProjectEnabledToPersonalTemplatesAsync(long projectId, bool isActive)
    {
        var publicIds = await db.Queryable<MmTemplate>().Where(t => t.IsPublic).Select(t => t.Id).ToListAsync();
        if (publicIds.Count == 0)
            return;
        var linkedPublicIds = await db.Queryable<MmTemplateProject>()
            .Where(tp => tp.ProjectId == projectId && publicIds.Contains(tp.TemplateId))
            .Select(tp => tp.TemplateId)
            .ToListAsync();
        if (linkedPublicIds.Count == 0)
            return;
        var personalIds = await db.Queryable<MmTemplate>()
            .Where(t => !t.IsPublic && linkedPublicIds.Contains(t.SourcePublicTemplateId ?? 0))
            .Select(t => t.Id)
            .ToListAsync();
        if (personalIds.Count == 0)
            return;
        await db.Updateable<MmTemplateProject>()
            .SetColumns(tp => tp.IsEnabled == isActive)
            .Where(tp => tp.ProjectId == projectId && personalIds.Contains(tp.TemplateId))
            .ExecuteCommandAsync();
    }

    private async Task RequirePublicTemplateAsync(long templateId)
    {
        var template = await db.Queryable<MmTemplate>().InSingleAsync(templateId);
        if (template is null || !template.IsPublic)
            throw new BusinessException("公共模板不存在。", "public_template_not_found");
    }

    private async Task DeleteTemplateProjectRowsAsync(List<long> templateProjectIds)
    {
        if (templateProjectIds.Count == 0)
            return;
        await db.Deleteable<MmTemplateProjectImage>().Where(i => templateProjectIds.Contains(i.TemplateProjectId)).ExecuteCommandAsync();
        await db.Deleteable<MmTemplateProject>().In(templateProjectIds).ExecuteCommandAsync();
    }

    private static bool SameProjectIds(IEnumerable<long> left, IEnumerable<long> right)
    {
        var a = left.OrderBy(id => id).ToArray();
        var b = right.OrderBy(id => id).ToArray();
        return a.SequenceEqual(b);
    }
}
