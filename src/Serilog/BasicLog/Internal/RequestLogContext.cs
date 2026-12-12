namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>Scoped <see cref="IRequestLogContext"/> filled by the request-logging middleware.</summary>
[ SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection (TryAddScoped in the WithRequestStore verb)." ) ]
internal sealed class RequestLogContext : IRequestLogContext
{
    private LogIdHolder? _holder;


    /// <inheritdoc />
    public Guid? LogId => _holder?.Id;

    /// <inheritdoc />
    public string? TransId { get; private set; }


    /// <summary>Records the correlation id for this request.</summary>
    public void SetTransId( string transId ) => TransId = transId;

    /// <summary>Links the audit entry id cell the capture layer fills.</summary>
    public void SetHolder( LogIdHolder holder ) => _holder = holder;
}
