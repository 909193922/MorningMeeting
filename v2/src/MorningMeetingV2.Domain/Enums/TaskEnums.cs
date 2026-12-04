namespace MorningMeetingV2.Domain.Enums;

public enum TaskStatus : byte
{
    InProgress = 0,
    Completed = 1
}

public enum CompletionKind : byte
{
    Photo = 1,
    Training = 2
}

public enum ProjectDisplayKind : byte
{
    Image = 0,
    Text = 1
}

public enum LoginType
{
    Person,
    LineGroup,
    Admin
}

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Leader = "Leader";
}
