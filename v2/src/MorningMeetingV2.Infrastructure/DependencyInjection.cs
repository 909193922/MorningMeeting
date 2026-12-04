using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MorningMeetingV2.Application.Abstractions;
using MorningMeetingV2.Application.Options;
using MorningMeetingV2.Infrastructure.Services;

namespace MorningMeetingV2.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMorningMeetingV2Infrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSqlSugar(configuration);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IDisplayService, DisplayService>();
        services.AddScoped<IMasterDataService, MasterDataService>();
        services.AddScoped<IUploadStorage, LocalUploadStorage>();
        return services;
    }
}
