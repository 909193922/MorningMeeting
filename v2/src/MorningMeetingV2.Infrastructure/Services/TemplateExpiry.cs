using MorningMeetingV2.Domain.Entities;
using SqlSugar;

namespace MorningMeetingV2.Infrastructure.Services;

internal static class TemplateExpiry
{
    public static async Task PurgeAsync(ISqlSugarClient db, long? templateId = null)
    {
        var today = DateTime.Today;
        var expiredIds = await db.Queryable<MmProject>()
            .Where(p => p.ExpiresOn != null && p.ExpiresOn < today)
            .Select(p => p.Id)
            .ToListAsync();
        if (expiredIds.Count == 0)
            return;

        var linksQuery = db.Queryable<MmTemplateProject>().Where(tp => expiredIds.Contains(tp.ProjectId));
        if (templateId.HasValue)
            linksQuery = linksQuery.Where(tp => tp.TemplateId == templateId.Value);
        var linkIds = await linksQuery.Select(tp => tp.Id).ToListAsync();
        if (linkIds.Count == 0)
            return;

        await db.Deleteable<MmTemplateProjectImage>().Where(i => linkIds.Contains(i.TemplateProjectId)).ExecuteCommandAsync();
        await db.Deleteable<MmTemplateProject>().In(linkIds).ExecuteCommandAsync();
    }
}
