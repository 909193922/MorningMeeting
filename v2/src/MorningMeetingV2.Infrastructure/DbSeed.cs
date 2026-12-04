using MorningMeetingV2.Domain.Entities;
using MorningMeetingV2.Domain.Enums;
using MorningMeetingV2.Infrastructure.Services;
using SqlSugar;

namespace MorningMeetingV2.Infrastructure;

public static class DbSeed
{
    public static async Task SeedIfEmptyAsync(ISqlSugarClient db, CancellationToken ct = default)
    {
        if (await db.Queryable<MmAppUser>().AnyAsync())
            return;

        var adminId = await db.Insertable(new MmAppUser
        {
            EmployeeNo = "admin",
            DisplayName = "系统管理员",
            PasswordHash = PasswordHasher.Hash("admin123"),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        }).ExecuteReturnBigIdentityAsync();

        await db.Insertable(new MmUserRole { UserId = adminId, Role = RoleNames.Admin }).ExecuteCommandAsync();

        var leaderId = await db.Insertable(new MmAppUser
        {
            EmployeeNo = "leader01",
            DisplayName = "示例线长",
            PasswordHash = PasswordHasher.Hash("leader123"),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        }).ExecuteReturnBigIdentityAsync();

        await db.Insertable(new MmUserRole { UserId = leaderId, Role = RoleNames.Leader }).ExecuteCommandAsync();

        var lineId = await db.Insertable(new MmLine
        {
            Code = "L01",
            Name = "产线一",
            IsActive = true,
            SortOrder = 1,
            CreatedAt = DateTime.UtcNow
        }).ExecuteReturnBigIdentityAsync();

        var groupId = await db.Insertable(new MmLineGroup
        {
            Code = "G01",
            Name = "线别组一",
            IsActive = true,
            SortOrder = 1,
            CreatedAt = DateTime.UtcNow
        }).ExecuteReturnBigIdentityAsync();

        await db.Insertable(new MmLineGroupLine { LineGroupId = groupId, LineId = lineId }).ExecuteCommandAsync();
        await db.Insertable(new MmUserLineGroupScope { UserId = leaderId, LineGroupId = groupId }).ExecuteCommandAsync();

        await db.Insertable(new MmLineGroupAccount
        {
            LoginName = "display01",
            PasswordHash = PasswordHasher.Hash("display123"),
            LineGroupId = groupId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        }).ExecuteCommandAsync();
    }
}
