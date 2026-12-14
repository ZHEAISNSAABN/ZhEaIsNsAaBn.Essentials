using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>In-memory Serilog sink: every event the app logs, for assertions.</summary>
internal sealed class MemorySink : SerilogCore.ILogEventSink
{
    private readonly List<SerilogEvents.LogEvent> _events = [];
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object                       _gate   = new();
#endif


    public IReadOnlyList<SerilogEvents.LogEvent> Events
    {
        get
        {
            lock ( _gate )
            {
                return [ .._events ];
            }
        }
    }


    public void Emit( SerilogEvents.LogEvent logEvent )
    {
        lock ( _gate )
        {
            _events.Add( logEvent );
        }
    }


    /// <summary>Events whose message template starts with the completion-log prefix.</summary>
    public IReadOnlyList<SerilogEvents.LogEvent> CompletionEvents =>
        Events.Where( logEvent => logEvent.MessageTemplate.Text.StartsWith( "HTTP {Method}", StringComparison.Ordinal ) ).ToList();
}
