namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Options for the request-audit capture (the <c>WithRequestStore</c> builder verb). Capture runs only when a store
/// is registered; without one the request-logging middleware logs metadata only and never buffers bodies.
/// </summary>
public sealed class RequestLogOptions
{
    /// <summary>
    /// Whether store writes run on a background writer (bounded channel, single reader, so an insert
    /// and its completion stay in order) instead of on the request path. Default: <see langword="true"/>,
    /// so store latency never adds to request latency. In buffered mode
    /// <see cref="IRequestLogContext.LogId"/> may still be <see langword="null"/> during the request;
    /// it is set once the writer confirms the insert. Direct mode (<see langword="false"/>) awaits the
    /// store inline - simpler, and the log id is known before the endpoint runs.
    /// </summary>
    public bool Buffered { get; set; } = true;

    /// <summary>
    /// Buffered-writer queue capacity. When full, the oldest queued write is dropped (and counted in a
    /// warning log) so a slow store cannot grow memory without bound. Default: 1024.
    /// </summary>
    public int ChannelCapacity { get; set; } = 1024;

    /// <summary>
    /// Maximum request/response body size captured, in bytes. Longer bodies are truncated and marked.
    /// Default: 65536 (64 KB).
    /// </summary>
    public int MaxBodyBytes { get; set; } = 64 * 1024;

    /// <summary>Whether the request body is captured. Default: <see langword="true"/>.</summary>
    public bool CaptureRequestBody { get; set; } = true;

    /// <summary>Whether the response body is captured. Default: <see langword="true"/>.</summary>
    public bool CaptureResponseBody { get; set; } = true;

    /// <summary>
    /// Extra sensitive names masked in captured bodies and headers, on top of
    /// <see cref="BasicLogOptions.DefaultSensitiveNames"/> and any names added through
    /// <see cref="BasicLogOptions.SensitiveNames"/> (case-insensitive, any depth).
    /// </summary>
    public IList<string> SensitiveNames { get; } = [];

    /// <summary>
    /// Resolves the request DTO type for an HTTP context, so <see cref="LogIgnoreAttribute"/>
    /// properties can be stripped from the captured JSON body by their serialized names
    /// (<c>JsonPropertyName</c> honoured, case-insensitive). The middleware sees raw JSON and cannot
    /// know the DTO on its own; without a resolver only the sensitive-name redaction applies.
    /// Return <see langword="null"/> for requests with no DTO.
    /// </summary>
    public Func<HttpContext, Type?>? RequestBodyTypeResolver { get; set; }

    /// <summary>
    /// Resolves the response DTO type for an HTTP context, for the same
    /// <see cref="LogIgnoreAttribute"/> stripping as <see cref="RequestBodyTypeResolver"/>.
    /// </summary>
    public Func<HttpContext, Type?>? ResponseBodyTypeResolver { get; set; }
}
