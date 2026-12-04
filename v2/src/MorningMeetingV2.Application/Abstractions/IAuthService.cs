using MorningMeetingV2.Application.ViewModels;

namespace MorningMeetingV2.Application.Abstractions;

public interface IAuthService
{
    Task<LoginResultVm> LoginAsync(LoginRequestVm request, CancellationToken ct = default);
}
