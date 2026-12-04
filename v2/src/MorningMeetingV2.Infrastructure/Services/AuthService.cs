using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MorningMeetingV2.Application;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.Options;
using MorningMeetingV2.Application.ViewModels;
using MorningMeetingV2.Domain.Entities;
using MorningMeetingV2.Domain.Enums;
using SqlSugar;

namespace MorningMeetingV2.Infrastructure.Services;

public class AuthService(ISqlSugarClient db, IOptions<JwtOptions> jwtOptions) : IAuthService
{
    public async Task<LoginResultVm> LoginAsync(LoginRequestVm request, CancellationToken ct = default)
    {
        return request.LoginType switch
        {
            LoginType.Person => await LoginPersonAsync(request, ct),
            LoginType.LineGroup => await LoginLineGroupAsync(request, ct),
            LoginType.Admin => await LoginAdminAsync(request, ct),
            _ => throw new BusinessException("不支持的登录类型。", "invalid_login_type")
        };
    }

    private async Task<LoginResultVm> LoginPersonAsync(LoginRequestVm request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.EmployeeNo))
            throw new BusinessException("请输入工号。", "employee_required");

        var user = (await db.Queryable<MmAppUser>()
            .Where(u => u.EmployeeNo == request.EmployeeNo && u.IsActive)
            .Take(1)
            .ToListAsync()).FirstOrDefault();

        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            throw new BusinessException("工号或密码错误。", "invalid_credentials");

        var scopes = await db.Queryable<MmUserLineGroupScope, MmLineGroup>((s, g) => s.LineGroupId == g.Id)
            .Where((s, g) => s.UserId == user.Id && g.IsActive)
            .Select((s, g) => new LineGroupScopeVm { Id = g.Id, Code = g.Code, Name = g.Name })
            .ToListAsync();

        var roles = await db.Queryable<MmUserRole>().Where(r => r.UserId == user.Id).Select(r => r.Role).ToListAsync();

        return BuildToken(user.Id, user.DisplayName, LoginType.Person, roles, scopes, null);
    }

    private async Task<LoginResultVm> LoginAdminAsync(LoginRequestVm request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.EmployeeNo))
            throw new BusinessException("请输入用户名。", "employee_required");

        var user = (await db.Queryable<MmAppUser>()
            .Where(u => u.EmployeeNo == request.EmployeeNo && u.IsActive)
            .Take(1)
            .ToListAsync()).FirstOrDefault();

        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            throw new BusinessException("用户名或密码错误。", "invalid_credentials");

        var roles = await db.Queryable<MmUserRole>().Where(r => r.UserId == user.Id).Select(r => r.Role).ToListAsync();
        if (!roles.Contains(RoleNames.Admin))
            throw new BusinessException("无管理员权限。", "not_admin");

        return BuildToken(user.Id, user.DisplayName, LoginType.Admin, roles, [], null);
    }

    private async Task<LoginResultVm> LoginLineGroupAsync(LoginRequestVm request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.LoginName))
            throw new BusinessException("请输入组账号。", "login_name_required");

        var account = (await db.Queryable<MmLineGroupAccount>()
            .Where(a => a.LoginName == request.LoginName && a.IsActive)
            .Take(1)
            .ToListAsync()).FirstOrDefault();

        if (account is null || !PasswordHasher.Verify(request.Password, account.PasswordHash))
            throw new BusinessException("账号或密码错误。", "invalid_credentials");

        var group = await db.Queryable<MmLineGroup>().InSingleAsync(account.LineGroupId);
        var scopes = new List<LineGroupScopeVm>
        {
            new() { Id = group.Id, Code = group.Code, Name = group.Name }
        };

        return BuildToken(null, group.Name, LoginType.LineGroup, ["Display"], scopes, group.Id);
    }

    private LoginResultVm BuildToken(
        long? userId,
        string displayName,
        LoginType loginType,
        List<string> roles,
        List<LineGroupScopeVm> scopes,
        long? fixedLineGroupId)
    {
        var opts = jwtOptions.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId?.ToString() ?? "0"),
            new("login_type", loginType.ToString()),
            new(JwtRegisteredClaimNames.Name, displayName)
        };
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));
        if (fixedLineGroupId.HasValue)
            claims.Add(new Claim("line_group_id", fixedLineGroupId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opts.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(opts.ExpireMinutes);
        var token = new JwtSecurityToken(opts.Issuer, opts.Audience, claims, expires: expires, signingCredentials: creds);

        return new LoginResultVm
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            LoginType = loginType,
            DisplayName = displayName,
            UserId = userId,
            LineGroupId = fixedLineGroupId,
            LineGroups = scopes,
            Roles = roles
        };
    }
}
