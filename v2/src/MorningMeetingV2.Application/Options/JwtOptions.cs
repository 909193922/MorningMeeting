namespace MorningMeetingV2.Application.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = "MorningMeetingV2-Dev-Secret-Key-Min32Chars!";
    public string Issuer { get; set; } = "MorningMeetingV2";
    public string Audience { get; set; } = "MorningMeetingV2";
    public int ExpireMinutes { get; set; } = 480;
}
