using MorningMeetingV2.Application;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Entities;
using SqlSugar;

namespace MorningMeetingV2.Infrastructure.Services;

public partial class MasterDataService
{
    public async Task<List<LineGroupLineVm>> ListLineGroupLinesAsync(CancellationToken ct = default) =>
        await db.Queryable<MmLineGroupLine>().Select(x => new LineGroupLineVm
        {
            Id = x.Id,
            LineGroupId = x.LineGroupId,
            LineId = x.LineId
        }).ToListAsync();

    public async Task SaveLineGroupLinesAsync(List<LineGroupLineVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmLineGroupLine
                {
                    LineGroupId = row.LineGroupId,
                    LineId = row.LineId
                }).ExecuteCommandAsync();
            }
        }
    }

    public async Task DeleteLineGroupLinesAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count > 0)
            await db.Deleteable<MmLineGroupLine>().In(ids).ExecuteCommandAsync();
    }

    public async Task<List<UserAdminVm>> ListUsersAsync(CancellationToken ct = default)
    {
        var users = await db.Queryable<MmAppUser>().OrderBy(u => u.EmployeeNo).ToListAsync();
        var result = new List<UserAdminVm>();
        foreach (var u in users)
        {
            var roles = await db.Queryable<MmUserRole>().Where(r => r.UserId == u.Id).Select(r => r.Role).ToListAsync();
            var groupIds = await db.Queryable<MmUserLineGroupScope>().Where(s => s.UserId == u.Id).Select(s => s.LineGroupId).ToListAsync();
            result.Add(new UserAdminVm
            {
                Id = u.Id,
                EmployeeNo = u.EmployeeNo,
                DisplayName = u.DisplayName,
                IsActive = u.IsActive,
                Roles = roles,
                LineGroupIds = groupIds
            });
        }
        return result;
    }

    public async Task SaveUsersAsync(List<UserAdminVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            long userId;
            if (row.Id == 0)
            {
                userId = await db.Insertable(new MmAppUser
                {
                    EmployeeNo = row.EmployeeNo,
                    DisplayName = row.DisplayName,
                    PasswordHash = PasswordHasher.Hash(string.IsNullOrWhiteSpace(row.NewPassword) ? "ChangeMe123!" : row.NewPassword),
                    IsActive = row.IsActive,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteReturnBigIdentityAsync();
            }
            else
            {
                userId = row.Id;
                var update = db.Updateable<MmAppUser>()
                    .SetColumns(u => new MmAppUser
                    {
                        EmployeeNo = row.EmployeeNo,
                        DisplayName = row.DisplayName,
                        IsActive = row.IsActive
                    })
                    .Where(u => u.Id == row.Id);
                if (!string.IsNullOrWhiteSpace(row.NewPassword))
                    await db.Updateable<MmAppUser>()
                        .SetColumns(u => u.PasswordHash == PasswordHasher.Hash(row.NewPassword!))
                        .Where(u => u.Id == row.Id)
                        .ExecuteCommandAsync();
                await update.ExecuteCommandAsync();
            }

            await db.Deleteable<MmUserRole>().Where(r => r.UserId == userId).ExecuteCommandAsync();
            foreach (var role in row.Roles.Distinct())
                await db.Insertable(new MmUserRole { UserId = userId, Role = role }).ExecuteCommandAsync();

            await db.Deleteable<MmUserLineGroupScope>().Where(s => s.UserId == userId).ExecuteCommandAsync();
            foreach (var gid in row.LineGroupIds.Distinct())
                await db.Insertable(new MmUserLineGroupScope { UserId = userId, LineGroupId = gid }).ExecuteCommandAsync();
        }
    }

    public async Task<List<LineGroupAccountVm>> ListLineGroupAccountsAsync(CancellationToken ct = default) =>
        await db.Queryable<MmLineGroupAccount>().Select(a => new LineGroupAccountVm
        {
            Id = a.Id,
            LoginName = a.LoginName,
            LineGroupId = a.LineGroupId,
            IsActive = a.IsActive
        }).ToListAsync();

    public async Task SaveLineGroupAccountsAsync(List<LineGroupAccountVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmLineGroupAccount
                {
                    LoginName = row.LoginName,
                    PasswordHash = PasswordHasher.Hash(string.IsNullOrWhiteSpace(row.NewPassword) ? "ChangeMe123!" : row.NewPassword),
                    LineGroupId = row.LineGroupId,
                    IsActive = row.IsActive,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmLineGroupAccount>()
                    .SetColumns(a => new MmLineGroupAccount
                    {
                        LoginName = row.LoginName,
                        LineGroupId = row.LineGroupId,
                        IsActive = row.IsActive
                    })
                    .Where(a => a.Id == row.Id)
                    .ExecuteCommandAsync();
                if (!string.IsNullOrWhiteSpace(row.NewPassword))
                    await db.Updateable<MmLineGroupAccount>()
                        .SetColumns(a => a.PasswordHash == PasswordHasher.Hash(row.NewPassword!))
                        .Where(a => a.Id == row.Id)
                        .ExecuteCommandAsync();
            }
        }
    }

    public async Task<List<ProjectVm>> ListProjectsAsync(CancellationToken ct = default) =>
        await db.Queryable<MmProject>().OrderBy(p => p.SortOrder).Select(p => new ProjectVm
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            IsPublic = p.IsPublic,
            IsActive = p.IsActive,
            DisplayKind = p.DisplayKind,
            ExpiresOn = p.ExpiresOn,
            SortOrder = p.SortOrder,
            Remark = p.Remark,
            ContentHtml = p.ContentHtml
        }).ToListAsync();

    public async Task SaveProjectsAsync(List<ProjectVm> rows, CancellationToken ct = default)
    {
        var updateIds = rows.Where(r => r.Id != 0).Select(r => r.Id).Distinct().ToList();
        var previousActive = updateIds.Count == 0
            ? new Dictionary<long, bool>()
            : (await db.Queryable<MmProject>().Where(p => updateIds.Contains(p.Id)).ToListAsync())
                .ToDictionary(p => p.Id, p => p.IsActive);
        foreach (var row in rows)
        {
            var expiresOn = row.ExpiresOn?.Date;
            if (row.Id == 0)
            {
                await db.Insertable(new MmProject
                {
                    Code = row.Code,
                    Name = row.Name,
                    IsPublic = row.IsPublic,
                    IsActive = row.IsActive,
                    DisplayKind = row.DisplayKind,
                    ExpiresOn = expiresOn,
                    SortOrder = row.SortOrder,
                    Remark = row.Remark,
                    ContentHtml = row.ContentHtml,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmProject>()
                    .SetColumns(p => new MmProject
                    {
                        Code = row.Code,
                        Name = row.Name,
                        IsPublic = row.IsPublic,
                        IsActive = row.IsActive,
                        DisplayKind = row.DisplayKind,
                        ExpiresOn = expiresOn,
                        SortOrder = row.SortOrder,
                        Remark = row.Remark,
                        ContentHtml = row.ContentHtml
                    })
                    .Where(p => p.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }

        foreach (var row in rows)
        {
            if (row.Id == 0 || !previousActive.TryGetValue(row.Id, out var wasActive) || wasActive == row.IsActive)
                continue;
            await SyncProjectEnabledToPersonalTemplatesAsync(row.Id, row.IsActive);
        }
    }

    public async Task SaveProjectContentAsync(long projectId, string? contentHtml, CancellationToken ct = default)
    {
        var updated = await db.Updateable<MmProject>()
            .SetColumns(p => p.ContentHtml == contentHtml)
            .Where(p => p.Id == projectId)
            .ExecuteCommandAsync();
        if (updated == 0)
            throw new BusinessException("项目不存在。", "project_not_found");
    }

    public async Task<List<ProjectImageVm>> ListProjectImagesAsync(long projectId, CancellationToken ct = default) =>
        await db.Queryable<MmProjectImage>().Where(i => i.ProjectId == projectId).OrderBy(i => i.SortOrder)
            .Select(i => new ProjectImageVm
            {
                Id = i.Id,
                ProjectId = i.ProjectId,
                RelativePath = i.RelativePath,
                FileName = i.FileName,
                SortOrder = i.SortOrder
            }).ToListAsync();

    public async Task SaveProjectImagesAsync(List<ProjectImageVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmProjectImage
                {
                    ProjectId = row.ProjectId,
                    RelativePath = row.RelativePath,
                    FileName = row.FileName,
                    SortOrder = row.SortOrder,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmProjectImage>()
                    .SetColumns(i => new MmProjectImage
                    {
                        RelativePath = row.RelativePath,
                        FileName = row.FileName,
                        SortOrder = row.SortOrder
                    })
                    .Where(i => i.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task DeleteProjectImagesAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count > 0)
            await db.Deleteable<MmProjectImage>().In(ids).ExecuteCommandAsync();
    }

    public async Task<List<ProjectVm>> ListSelectableProjectsAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        return await db.Queryable<MmProject>()
            .Where(p => p.IsActive && (p.ExpiresOn == null || p.ExpiresOn >= today))
            .OrderBy(p => p.SortOrder)
            .Select(p => new ProjectVm
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                IsPublic = p.IsPublic,
                IsActive = p.IsActive,
                DisplayKind = p.DisplayKind,
                ExpiresOn = p.ExpiresOn,
                SortOrder = p.SortOrder,
                Remark = p.Remark,
                ContentHtml = p.ContentHtml
            }).ToListAsync();
    }

    public async Task<List<TemplateVm>> ListTemplatesAsync(long userId, CancellationToken ct = default) =>
        await db.Queryable<MmTemplate>().Where(t => t.OwnerUserId == userId && !t.IsPublic).OrderBy(t => t.Name).Select(t => new TemplateVm
        {
            Id = t.Id,
            Name = t.Name,
            IsActive = t.IsActive,
            IsPublic = t.IsPublic,
            Version = t.Version,
            Remark = t.Remark,
            SourcePublicTemplateId = t.SourcePublicTemplateId
        }).ToListAsync();

    public Task<List<TemplateVm>> ListActiveTemplatesAsync(long userId, CancellationToken ct = default) =>
        db.Queryable<MmTemplate>().Where(t => t.IsActive && t.OwnerUserId == userId && !t.IsPublic).OrderBy(t => t.Name)
            .Select(t => new TemplateVm
            {
                Id = t.Id,
                Name = t.Name,
                IsActive = t.IsActive,
                IsPublic = t.IsPublic,
                Version = t.Version,
                Remark = t.Remark,
                SourcePublicTemplateId = t.SourcePublicTemplateId
            }).ToListAsync();

    public async Task SaveTemplatesAsync(long userId, List<TemplateVm> rows, CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            if (row.Id == 0)
                await CreatePersonalTemplateAsync(userId, row);
            else
            {
                await RequireTemplateAsync(userId, row.Id);
                var current = await db.Queryable<MmTemplate>().InSingleAsync(row.Id);
                if (current.SourcePublicTemplateId is > 0)
                {
                    await db.Updateable<MmTemplate>()
                        .SetColumns(t => new MmTemplate
                        {
                            IsActive = row.IsActive,
                            Version = row.Version,
                            Remark = row.Remark
                        })
                        .Where(t => t.Id == row.Id && t.OwnerUserId == userId && !t.IsPublic)
                        .ExecuteCommandAsync();
                }
                else
                {
                    await db.Updateable<MmTemplate>()
                        .SetColumns(t => new MmTemplate
                        {
                            Name = row.Name,
                            IsActive = row.IsActive,
                            Version = row.Version,
                            Remark = row.Remark
                        })
                        .Where(t => t.Id == row.Id && t.OwnerUserId == userId && !t.IsPublic)
                        .ExecuteCommandAsync();
                }
            }
        }
    }

    private async Task CreatePersonalTemplateAsync(long userId, TemplateVm row)
    {
        if (row.SourcePublicTemplateId is not > 0)
            throw new BusinessException("请选择公共模板。", "public_template_required");
        var sources = await db.Queryable<MmTemplate>()
            .Where(t => t.Id == row.SourcePublicTemplateId && t.IsPublic && t.IsActive)
            .Take(1)
            .ToListAsync();
        if (sources.Count == 0)
            throw new BusinessException("请先在公共模板中维护。", "public_template_required");
        var source = sources[0];
        var sourceProjects = await db.Queryable<MmTemplateProject>().Where(tp => tp.TemplateId == source.Id).ToListAsync();
        var posted = row.Projects ?? [];
        if (!SameProjectIds(sourceProjects.Select(p => p.ProjectId), posted.Select(p => p.ProjectId)))
            throw new BusinessException("项目清单与公共模板不一致。", "template_projects_locked");

        var templateId = await db.Insertable(new MmTemplate
        {
            Name = source.Name,
            IsActive = row.IsActive,
            IsPublic = false,
            Version = row.Version,
            Remark = row.Remark,
            OwnerUserId = userId,
            SourcePublicTemplateId = source.Id,
            CreatedAt = DateTime.UtcNow
        }).ExecuteReturnBigIdentityAsync();
        foreach (var project in posted)
        {
            await db.Insertable(new MmTemplateProject
            {
                TemplateId = templateId,
                ProjectId = project.ProjectId,
                SortOrder = project.SortOrder,
                IsEnabled = project.IsEnabled
            }).ExecuteCommandAsync();
        }
    }

    public async Task<List<TemplateProjectVm>> ListTemplateProjectsAsync(long userId, long templateId, CancellationToken ct = default)
    {
        await RequireTemplateAsync(userId, templateId);
        await TemplateExpiry.PurgeAsync(db, templateId);
        return await db.Queryable<MmTemplateProject>().Where(tp => tp.TemplateId == templateId).OrderBy(tp => tp.SortOrder)
            .Select(tp => new TemplateProjectVm
            {
                Id = tp.Id,
                TemplateId = tp.TemplateId,
                ProjectId = tp.ProjectId,
                SortOrder = tp.SortOrder,
                IsEnabled = tp.IsEnabled
            }).ToListAsync();
    }

    public async Task SaveTemplateProjectsAsync(long userId, List<TemplateProjectVm> rows, CancellationToken ct = default)
    {
        var templateIds = rows.Select(r => r.TemplateId).Distinct().ToList();
        foreach (var templateId in templateIds)
            await RequireTemplateAsync(userId, templateId);
        await RejectLockedMembershipChangesAsync(rows);
        await TemplateExpiry.PurgeAsync(db);
        var today = DateTime.Today;
        var expiredIds = await db.Queryable<MmProject>()
            .Where(p => p.ExpiresOn != null && p.ExpiresOn < today)
            .Select(p => p.Id)
            .ToListAsync();
        foreach (var row in rows)
        {
            if (expiredIds.Contains(row.ProjectId))
                throw new BusinessException("项目已过期，不能加入模板。", "project_expired");
        }

        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                if (await db.Queryable<MmTemplateProject>().AnyAsync(tp => tp.TemplateId == row.TemplateId && tp.ProjectId == row.ProjectId))
                    throw new BusinessException("项目已在模板中。", "template_project_duplicate");
                await db.Insertable(new MmTemplateProject
                {
                    TemplateId = row.TemplateId,
                    ProjectId = row.ProjectId,
                    SortOrder = row.SortOrder,
                    IsEnabled = row.IsEnabled
                }).ExecuteCommandAsync();
            }
            else
            {
                if (await db.Queryable<MmTemplateProject>().AnyAsync(tp => tp.TemplateId == row.TemplateId && tp.ProjectId == row.ProjectId && tp.Id != row.Id))
                    throw new BusinessException("项目已在模板中。", "template_project_duplicate");
                await db.Updateable<MmTemplateProject>()
                    .SetColumns(tp => new MmTemplateProject
                    {
                        ProjectId = row.ProjectId,
                        SortOrder = row.SortOrder,
                        IsEnabled = row.IsEnabled
                    })
                    .Where(tp => tp.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task DeleteTemplateProjectsAsync(long userId, List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        var rows = await db.Queryable<MmTemplateProject>().Where(tp => ids.Contains(tp.Id)).ToListAsync();
        foreach (var templateId in rows.Select(r => r.TemplateId).Distinct())
        {
            await RequireTemplateAsync(userId, templateId);
            var template = await db.Queryable<MmTemplate>().InSingleAsync(templateId);
            if (template.SourcePublicTemplateId is > 0)
            {
                var publicIds = await db.Queryable<MmTemplateProject>()
                    .Where(tp => tp.TemplateId == template.SourcePublicTemplateId)
                    .Select(tp => tp.ProjectId)
                    .ToListAsync();
                if (rows.Any(r => r.TemplateId == templateId && publicIds.Contains(r.ProjectId)))
                    throw new BusinessException("公共模板中的项目不能删除。", "template_projects_locked");
            }
        }
        await db.Deleteable<MmTemplateProjectImage>().Where(i => ids.Contains(i.TemplateProjectId)).ExecuteCommandAsync();
        await db.Deleteable<MmTemplateProject>().In(ids).ExecuteCommandAsync();
    }

    public async Task DeleteProjectsAsync(List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        if (await db.Queryable<MmTemplateProject>().AnyAsync(x => ids.Contains(x.ProjectId)))
            throw new BusinessException("项目仍被模板引用，无法删除");
        await db.Updateable<MmTaskProject>()
            .SetColumns(p => p.SourceProjectId == null)
            .Where(p => p.SourceProjectId != null && ids.Contains(p.SourceProjectId.Value))
            .ExecuteCommandAsync();
        await db.Deleteable<MmProjectImage>().Where(i => ids.Contains(i.ProjectId)).ExecuteCommandAsync();
        await db.Deleteable<MmProject>().In(ids).ExecuteCommandAsync();
    }

    public async Task DeleteTemplatesAsync(long userId, List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        foreach (var id in ids)
            await RequireTemplateAsync(userId, id);

        await db.Updateable<MmTask>()
            .SetColumns(t => t.TemplateId == null)
            .Where(t => t.TemplateId != null && ids.Contains(t.TemplateId.Value))
            .ExecuteCommandAsync();

        var tpIds = await db.Queryable<MmTemplateProject>().Where(tp => ids.Contains(tp.TemplateId)).Select(tp => tp.Id).ToListAsync();
        if (tpIds.Count > 0)
        {
            await db.Deleteable<MmTemplateProjectImage>().Where(i => tpIds.Contains(i.TemplateProjectId)).ExecuteCommandAsync();
            await db.Deleteable<MmTemplateProject>().In(tpIds).ExecuteCommandAsync();
        }

        await db.Deleteable<MmTemplate>().In(ids).ExecuteCommandAsync();
    }

    public async Task<List<TemplateProjectImageVm>> ListTemplateProjectImagesAsync(long userId, long templateProjectId, CancellationToken ct = default)
    {
        await RequireTemplateProjectAsync(userId, templateProjectId);
        return await db.Queryable<MmTemplateProjectImage>().Where(i => i.TemplateProjectId == templateProjectId).OrderBy(i => i.SortOrder)
            .Select(i => new TemplateProjectImageVm
            {
                Id = i.Id,
                TemplateProjectId = i.TemplateProjectId,
                RelativePath = i.RelativePath,
                FileName = i.FileName,
                SortOrder = i.SortOrder
            }).ToListAsync();
    }

    public async Task SaveTemplateProjectImagesAsync(long userId, List<TemplateProjectImageVm> rows, CancellationToken ct = default)
    {
        foreach (var templateProjectId in rows.Select(r => r.TemplateProjectId).Distinct())
            await RequireTemplateProjectAsync(userId, templateProjectId);
        foreach (var row in rows)
        {
            if (row.Id == 0)
            {
                await db.Insertable(new MmTemplateProjectImage
                {
                    TemplateProjectId = row.TemplateProjectId,
                    RelativePath = row.RelativePath,
                    FileName = row.FileName,
                    SortOrder = row.SortOrder,
                    CreatedAt = DateTime.UtcNow
                }).ExecuteCommandAsync();
            }
            else
            {
                await db.Updateable<MmTemplateProjectImage>()
                    .SetColumns(i => new MmTemplateProjectImage
                    {
                        RelativePath = row.RelativePath,
                        FileName = row.FileName,
                        SortOrder = row.SortOrder
                    })
                    .Where(i => i.Id == row.Id)
                    .ExecuteCommandAsync();
            }
        }
    }

    public async Task DeleteTemplateProjectImagesAsync(long userId, List<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return;
        var rows = await db.Queryable<MmTemplateProjectImage>().Where(i => ids.Contains(i.Id)).ToListAsync();
        foreach (var templateProjectId in rows.Select(r => r.TemplateProjectId).Distinct())
            await RequireTemplateProjectAsync(userId, templateProjectId);
        await db.Deleteable<MmTemplateProjectImage>().In(ids).ExecuteCommandAsync();
    }

    public async Task<TaskPreviewVm> GetTemplatePreviewAsync(long userId, TemplatePreviewRequestVm request, string? publicBaseUrl, CancellationToken ct = default)
    {
        await RequireTemplateAsync(userId, request.TemplateId);
        await TemplateExpiry.PurgeAsync(db, request.TemplateId);
        var templateProjects = await db.Queryable<MmTemplateProject>()
            .Where(tp => tp.TemplateId == request.TemplateId && tp.IsEnabled)
            .OrderBy(tp => tp.SortOrder)
            .ToListAsync();

        var vm = new TaskPreviewVm
        {
            TaskId = 0,
            TaskDate = request.SampleTaskDate ?? DateOnly.FromDateTime(DateTime.Today),
            LineGroupName = string.IsNullOrWhiteSpace(request.LineGroupName) ? "线别组" : request.LineGroupName,
            Projects = []
        };

        foreach (var tp in templateProjects)
        {
            var project = await db.Queryable<MmProject>().InSingleAsync(tp.ProjectId);
            var urls = new List<string>();

            var projectImages = await db.Queryable<MmProjectImage>()
                .Where(i => i.ProjectId == project.Id)
                .OrderBy(i => i.SortOrder)
                .ToListAsync();
            foreach (var img in projectImages)
                urls.Add(MediaUrlHelper.ToUrl(publicBaseUrl, img.RelativePath));

            var templateImages = await db.Queryable<MmTemplateProjectImage>()
                .Where(i => i.TemplateProjectId == tp.Id)
                .OrderBy(i => i.SortOrder)
                .ToListAsync();
            foreach (var img in templateImages)
                urls.Add(MediaUrlHelper.ToUrl(publicBaseUrl, img.RelativePath));

            vm.Projects.Add(new TaskPreviewProjectVm
            {
                Name = project.Name,
                SortOrder = tp.SortOrder,
                DisplayKind = project.DisplayKind,
                ContentHtml = project.ContentHtml,
                ImageUrls = urls
            });
        }

        return vm;
    }

    private async Task RequireTemplateAsync(long userId, long templateId)
    {
        var template = await db.Queryable<MmTemplate>().InSingleAsync(templateId);
        if (template.IsPublic)
            throw new BusinessException("公共模板请在公共模板维护中修改。", "template_forbidden");
        if (template.OwnerUserId != userId)
            throw new BusinessException("不能操作其他账户的模板。", "template_forbidden");
    }

    private async Task RejectLockedMembershipChangesAsync(List<TemplateProjectVm> rows)
    {
        foreach (var templateId in rows.Select(r => r.TemplateId).Distinct())
        {
            var template = await db.Queryable<MmTemplate>().InSingleAsync(templateId);
            if (template.SourcePublicTemplateId is not > 0)
                continue;
            var publicIds = await db.Queryable<MmTemplateProject>()
                .Where(tp => tp.TemplateId == template.SourcePublicTemplateId)
                .Select(tp => tp.ProjectId)
                .ToListAsync();
            var existing = await db.Queryable<MmTemplateProject>().Where(tp => tp.TemplateId == templateId).ToListAsync();
            foreach (var row in rows.Where(r => r.TemplateId == templateId && r.Id != 0))
            {
                var current = existing.FirstOrDefault(e => e.Id == row.Id);
                if (current is null || !publicIds.Contains(current.ProjectId))
                    continue;
                if (row.ProjectId != current.ProjectId)
                    throw new BusinessException("公共模板中的项目不能更换。", "template_projects_locked");
                row.ProjectId = current.ProjectId;
            }
        }
    }

    private async Task RequireTemplateProjectAsync(long userId, long templateProjectId)
    {
        var row = await db.Queryable<MmTemplateProject>().InSingleAsync(templateProjectId);
        await RequireTemplateAsync(userId, row.TemplateId);
    }
}
