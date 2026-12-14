namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Which enrichers have been selected, by the default set or by enrichment verbs. Selections union;
/// each enricher applies at most once.
/// </summary>
[ Flags ]
internal enum BasicLogEnrichments
{
    None            = 0,
    LogContext      = 1,
    MachineName     = 2,
    ThreadId        = 4,
    ProcessId       = 8,
    EnvironmentName = 16,
    ServiceName     = 32,
    ServiceVersion  = 64,
    Trace           = 128,

    /// <summary>The default enrichment set: everything except process id.</summary>
    Default = LogContext | MachineName | ThreadId | EnvironmentName | ServiceName | ServiceVersion | Trace,
}
