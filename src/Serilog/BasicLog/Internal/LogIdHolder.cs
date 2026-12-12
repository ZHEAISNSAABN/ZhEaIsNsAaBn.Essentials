namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Shared cell for the audit entry id: the insert (direct or buffered writer) fills it, the
/// completion and the scoped <see cref="IRequestLogContext"/> read it. This is how a buffered
/// completion finds the id its insert produced while both stay in queue order.
/// </summary>
internal sealed class LogIdHolder
{
    /// <summary>The store id once the insert is confirmed; <see langword="null"/> before that or after a failed insert.</summary>
    public Guid? Id { get; set; }
}
