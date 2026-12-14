namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// The request outcome handed to <see cref="IRequestLogStore.CompleteAsync"/> when a request ends.
/// The response body is already stripped and redacted like the request body.
/// </summary>
public sealed record RequestLogCompletion
{
    /// <summary>When the request completed (UTC).</summary>
    public DateTimeOffset CompletedAt { get; init; }

    /// <summary>How long the request took, in milliseconds.</summary>
    public long ElapsedMilliseconds { get; init; }

    /// <summary>HTTP status code sent to the caller.</summary>
    public int StatusCode { get; init; }

    /// <summary>
    /// Captured response body, stripped and redacted, truncated at
    /// <see cref="RequestLogOptions.MaxBodyBytes"/>. <see langword="null"/> when body capture is off
    /// or the response had no body.
    /// </summary>
    public string? ResponseBody { get; init; }

    /// <summary>Full type name of the exception that escaped the pipeline, or <see langword="null"/> on success.</summary>
    public string? ExceptionType { get; init; }

    /// <summary>Exception message, or <see langword="null"/> on success.</summary>
    public string? ExceptionMessage { get; init; }

    /// <summary>Exception stack trace, or <see langword="null"/> on success.</summary>
    public string? ExceptionStackTrace { get; init; }
}
