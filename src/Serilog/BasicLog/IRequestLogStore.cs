namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// The request-audit storage contract. BasicLog owns the capture (bodies stripped and redacted,
/// correlation ids, timing, exception); the application implements this interface against its own
/// database - BasicLog ships no storage. The lifecycle is two-phase: <see cref="InsertAsync"/> opens
/// the entry at request start (Pending), <see cref="CompleteAsync"/> closes it at request end, so an
/// entry with no completion means the process died mid-request.
/// </summary>
/// <remarks>
/// Implementations may throw: the capture layer catches store failures, logs them, and never lets
/// auditing break the request. The store is resolved per request (scoped) in direct mode and per
/// write (its own scope) in buffered mode.
/// </remarks>
/// <example>
/// <code>
/// public sealed class SqlRequestLogStore( AppDbContext db ) : IRequestLogStore
/// {
///     public async Task&lt;Guid&gt; InsertAsync( RequestLogEntry entry, CancellationToken cancellationToken )
///     {
///         var row = new RequestLogRow { /* map entry fields */ };
///         db.RequestLogs.Add( row );
///         await db.SaveChangesAsync( cancellationToken );
///         return row.Id;
///     }
///
///     public async Task CompleteAsync( Guid id, RequestLogCompletion completion, CancellationToken cancellationToken )
///     {
///         var row = await db.RequestLogs.FindAsync( [ id ], cancellationToken );
///         if ( row is null ) { return; }
///         /* map completion fields, set status */
///         await db.SaveChangesAsync( cancellationToken );
///     }
/// }
/// </code>
/// </example>
public interface IRequestLogStore
{
    /// <summary>Opens the audit entry for a request that just started.</summary>
    /// <param name="entry">The captured request facts (body already stripped and redacted).</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The store's id for the entry, handed back to <see cref="CompleteAsync"/>.</returns>
    Task<Guid> InsertAsync( RequestLogEntry entry, CancellationToken cancellationToken );

    /// <summary>Closes the audit entry opened by <see cref="InsertAsync"/>.</summary>
    /// <param name="id">The id <see cref="InsertAsync"/> returned.</param>
    /// <param name="completion">The captured outcome (status, response body, exception).</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the entry is closed.</returns>
    Task CompleteAsync( Guid id, RequestLogCompletion completion, CancellationToken cancellationToken );
}
