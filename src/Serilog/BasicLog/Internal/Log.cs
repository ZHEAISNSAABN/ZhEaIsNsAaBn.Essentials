#region Usings
using Microsoft.Extensions.Logging;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>Compiled log messages for BasicLog (CA1848).</summary>
internal static partial class Log
{
    [ LoggerMessage( EventId = 1, Level = LogLevel.Warning,
                     Message = "Request-audit queue full: dropped {DroppedCount} oldest write(s) so far. The store is slower than the request rate; raise ChannelCapacity or speed up the store." ) ]
    public static partial void QueueFull( ILogger logger, long droppedCount );

    [ LoggerMessage( EventId = 2, Level = LogLevel.Error,
                     Message = "Request-audit store write failed; the request itself was not affected." ) ]
    public static partial void StoreWriteFailed( ILogger logger, Exception exception );

    [ LoggerMessage( EventId = 3, Level = LogLevel.Error,
                     Message = "Request-audit insert failed; the request itself was not affected." ) ]
    public static partial void InsertFailed( ILogger logger, Exception exception );

    [ LoggerMessage( EventId = 4, Level = LogLevel.Error,
                     Message = "Request-audit completion failed; the request itself was not affected." ) ]
    public static partial void CompletionFailed( ILogger logger, Exception exception );

    [ LoggerMessage( EventId = 5,
                     Message = "HTTP {Method} {RouteTemplate} responded {StatusCode} in {ElapsedMilliseconds} ms" ) ]
    public static partial void RequestCompleted( ILogger logger, LogLevel level, Exception? exception,
                                                 string method, string routeTemplate, int statusCode,
                                                 long elapsedMilliseconds );
}
