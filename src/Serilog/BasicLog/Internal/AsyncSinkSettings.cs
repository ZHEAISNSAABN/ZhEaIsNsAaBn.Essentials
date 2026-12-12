#region Usings
using SerilogConfiguration = global::Serilog.Configuration;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>An async-wrapped sink selection from the <c>WithAsyncSink</c> verb.</summary>
/// <param name="Configure">Configures the wrapped sink(s).</param>
/// <param name="BufferSize">Bounded queue capacity.</param>
/// <param name="BlockWhenFull">Whether a full queue blocks the caller instead of dropping.</param>
internal sealed record AsyncSinkSettings( Action<SerilogConfiguration.LoggerSinkConfiguration> Configure,
                                          int BufferSize,
                                          bool BlockWhenFull );
