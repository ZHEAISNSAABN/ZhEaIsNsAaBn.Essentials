#region Usings
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Adds <c>TraceId</c> and <c>SpanId</c> from <see cref="Activity.Current"/> when a trace is active,
/// so log events join up with distributed traces without an extra enricher package.
/// </summary>
internal sealed class ActivityEnricher : SerilogCore.ILogEventEnricher
{
    public void Enrich( SerilogEvents.LogEvent logEvent, SerilogCore.ILogEventPropertyFactory propertyFactory )
    {
        var activity = Activity.Current;

        if ( activity is null )
        {
            return;
        }

        logEvent.AddPropertyIfAbsent( propertyFactory.CreateProperty( "TraceId", activity.TraceId.ToString() ) );
        logEvent.AddPropertyIfAbsent( propertyFactory.CreateProperty( "SpanId", activity.SpanId.ToString() ) );
    }
}
