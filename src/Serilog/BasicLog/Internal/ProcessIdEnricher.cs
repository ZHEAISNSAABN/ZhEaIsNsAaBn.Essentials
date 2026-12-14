#region Usings
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Adds <c>ProcessId</c> from <see cref="Environment.ProcessId"/>, so events from several processes
/// on one machine stay distinguishable without an extra enricher package.
/// </summary>
internal sealed class ProcessIdEnricher : SerilogCore.ILogEventEnricher
{
    public void Enrich( SerilogEvents.LogEvent logEvent, SerilogCore.ILogEventPropertyFactory propertyFactory ) =>
        logEvent.AddPropertyIfAbsent( propertyFactory.CreateProperty( "ProcessId", Environment.ProcessId ) );
}
