namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// The request facts handed to <see cref="IRequestLogStore.InsertAsync"/> when a request starts.
/// A flat record with no <see cref="HttpContext"/> and no persistence types: the store maps it to
/// its own entity. The body and headers are already stripped (<see cref="LogIgnoreAttribute"/>)
/// and redacted (sensitive names masked as <c>"***"</c>).
/// </summary>
public sealed record RequestLogEntry
{
    /// <summary>When the request started (UTC).</summary>
    public DateTimeOffset StartedAt { get; init; }

    /// <summary>HTTP method, for example <c>POST</c>.</summary>
    public string Method { get; init; } = string.Empty;

    /// <summary>Request path, for example <c>/orders/42</c>.</summary>
    public string Path { get; init; } = string.Empty;

    /// <summary>
    /// Matched route template, for example <c>/orders/{id}</c>, when routing has matched;
    /// <see langword="null"/> when no endpoint matched. Group audit rows by this, not by <see cref="Path"/>.
    /// </summary>
    public string? RouteTemplate { get; init; }

    /// <summary>Query string including the leading <c>?</c>, or empty when there is none.</summary>
    public string QueryString { get; init; } = string.Empty;

    /// <summary>Caller IP address as text, or <see langword="null"/> when unknown.</summary>
    public string? CallerIp { get; init; }

    /// <summary>
    /// Correlation id for the request: the inbound <c>X-Request-Id</c> when supplied, otherwise
    /// generated. The same value is in <c>HttpContext.Items["transId"]</c>, the response
    /// <c>X-Request-Id</c> header, and every log event of the request.
    /// </summary>
    public string TransId { get; init; } = string.Empty;

    /// <summary>W3C trace id of the request activity, or <see langword="null"/> when there is none.</summary>
    public string? TraceId { get; init; }

    /// <summary>Request headers with sensitive values masked as <c>"***"</c>.</summary>
    public IReadOnlyDictionary<string, string> RequestHeaders { get; init; } = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

    /// <summary>
    /// Captured request body, stripped and redacted, truncated at
    /// <see cref="RequestLogOptions.MaxBodyBytes"/>. <see langword="null"/> when body capture is off
    /// or the request had no body.
    /// </summary>
    public string? RequestBody { get; init; }

    /// <summary>Request content type, or <see langword="null"/> when the request sent none.</summary>
    public string? ContentType { get; init; }
}
