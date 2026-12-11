namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>Compiled log messages for the handlers (CA1848).</summary>
internal static partial class Log
{
    [ LoggerMessage( EventId = 1, Level = LogLevel.Error, Message = "JSON deserialization error occurred for request {RequestPath} with method {RequestMethod}. TraceId: {TraceId}" ) ]
    public static partial void JsonError( ILogger logger, Exception exception, PathString requestPath, string requestMethod, string traceId );

    // EventId 2 belonged to the FluentValidation handler of Libraries V1; the database handler of the future EFCore
    // variant owns EventId 3. Both stay reserved so log queries keep their meaning across packages.

    [ LoggerMessage( EventId = 4, Level = LogLevel.Error, Message = "Business logic error occurred for request {RequestPath} with method {RequestMethod}. TraceId: {TraceId}" ) ]
    public static partial void BusinessError( ILogger logger, Exception exception, PathString requestPath, string requestMethod, string traceId );

    [ LoggerMessage( EventId = 5, Level = LogLevel.Error, Message = "External service error occurred for request {RequestPath} with method {RequestMethod}. TraceId: {TraceId}" ) ]
    public static partial void ExternalServiceError( ILogger logger, Exception exception, PathString requestPath, string requestMethod, string traceId );

    [ LoggerMessage( EventId = 6, Level = LogLevel.Error, Message = "Unhandled exception occurred for request {RequestPath} with method {RequestMethod}. TraceId: {TraceId}" ) ]
    public static partial void Unhandled( ILogger logger, Exception exception, PathString requestPath, string requestMethod, string traceId );
}
