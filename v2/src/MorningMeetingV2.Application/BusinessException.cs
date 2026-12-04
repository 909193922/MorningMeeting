namespace MorningMeetingV2.Application;

public class BusinessException(string message, string? code = null) : Exception(message)
{
    public string? Code { get; } = code;
}
