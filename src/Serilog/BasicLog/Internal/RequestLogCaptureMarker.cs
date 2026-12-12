namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Singleton marker registered by the <c>WithRequestStore</c> verb. The middleware checks for it to decide
/// whether body capture is on, without resolving the scoped store from the root provider.
/// </summary>
[ SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection (TryAddSingleton in the WithRequestStore verb)." ) ]
internal sealed class RequestLogCaptureMarker;
