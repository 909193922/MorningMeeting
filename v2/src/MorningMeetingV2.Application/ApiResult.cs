namespace MorningMeetingV2.Application;

public class ApiResult<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? Code { get; set; }
    public T? Data { get; set; }

    public static ApiResult<T> Ok(T data) => new() { Success = true, Data = data };

    public static ApiResult<T> Fail(string message, string? code = null) =>
        new() { Success = false, Message = message, Code = code };
}

public static class ApiResult
{
    public static ApiResult<object> Ok() => ApiResult<object>.Ok(new { });

    public static ApiResult<object> Fail(string message, string? code = null) =>
        ApiResult<object>.Fail(message, code);
}
