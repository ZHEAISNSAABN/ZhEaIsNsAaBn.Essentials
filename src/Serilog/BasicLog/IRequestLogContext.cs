namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Per-request audit facts for application code: the correlation id and, once the store confirms
/// the insert, the audit entry id. Scoped; resolve it in endpoints or services. In buffered mode
/// <see cref="LogId"/> may still be <see langword="null"/> while the request runs - it is set when
/// the background writer confirms the insert. Nothing is written back into request DTOs.
/// </summary>
public interface IRequestLogContext
{
    /// <summary>
    /// The audit entry id returned by <see cref="IRequestLogStore.InsertAsync"/>, or
    /// <see langword="null"/> when no store is registered, the insert has not been confirmed yet
    /// (buffered mode), or the insert failed.
    /// </summary>
    Guid? LogId { get; }

    /// <summary>
    /// The request correlation id (inbound <c>X-Request-Id</c> or generated), or
    /// <see langword="null"/> before the request-logging middleware ran.
    /// </summary>
    string? TransId { get; }
}
