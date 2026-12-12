#region Usings
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SerilogContext = global::Serilog.Context;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Correlation, one request-completion log, and - only when a request-audit store is registered -
/// body capture. Without a store this middleware never buffers bodies: it sets the correlation id
/// (<c>X-Request-Id</c> honoured, else generated; also in <c>HttpContext.Items["transId"]</c> for
/// the APIResponses envelope), pushes <c>TransId</c>/<c>TraceId</c> into the Serilog log context,
/// and logs one completion event (method, route template, status, elapsed; level by outcome).
/// Health-check paths are neither logged nor captured. Place it after <c>UseRouting</c> so the
/// route template is known.
/// </summary>
[ SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by the middleware pipeline (UseMiddleware in UseBasicRequestLogging)." ) ]
internal sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate                    _next;
    private readonly BasicLogOptions                    _options;
    private readonly RequestLogOptions?                 _captureOptions;
    private readonly bool                               _captureEnabled;
    private readonly ILogger<RequestLoggingMiddleware>  _logger;


    public RequestLoggingMiddleware( RequestDelegate next, IServiceProvider services,
                                     ILogger<RequestLoggingMiddleware> logger )
    {
        _next           = next;
        _logger         = logger;
        _options        = services.GetService<BasicLogOptions>() ?? new BasicLogOptions();
        _captureEnabled = services.GetService<RequestLogCaptureMarker>() is not null;
        _captureOptions = _captureEnabled ? services.GetService<RequestLogOptions>() ?? new RequestLogOptions() : null;
    }


    public async Task InvokeAsync( HttpContext context )
    {
        var transId = CorrelationId( context );
        var traceId = TraceId( context );

        context.Items[ "transId" ]              = transId;
        context.Response.Headers[ "X-Request-Id" ] = transId;

        var requestContext = context.RequestServices.GetService<RequestLogContext>();
        requestContext?.SetTransId( transId );

        using var transIdProperty = SerilogContext.LogContext.PushProperty( "TransId", transId );
        using var traceIdProperty = traceId is null ? null : SerilogContext.LogContext.PushProperty( "TraceId", traceId );

        if ( IsHealthCheck( context.Request.Path ) )
        {
            await _next( context ).ConfigureAwait( false );

            return;
        }

        var       stopwatch = Stopwatch.StartNew();
        Exception? failure  = null;
        var       capture   = await BeginCaptureAsync( context, transId, traceId, requestContext ).ConfigureAwait( false );

        try
        {
            await _next( context ).ConfigureAwait( false );
        }
        catch ( Exception exception )
        {
            failure = exception;

            throw;
        }
        finally
        {
            stopwatch.Stop();

            if ( capture is not null )
            {
                await capture.CompleteAsync( stopwatch.ElapsedMilliseconds, failure ).ConfigureAwait( false );
            }

            LogCompletion( context, stopwatch.ElapsedMilliseconds, failure );
        }
    }


    private async Task<RequestLogCapture?> BeginCaptureAsync( HttpContext context, string transId, string? traceId,
                                                              RequestLogContext? requestContext )
    {
        if ( !_captureEnabled || _captureOptions is null )
        {
            return null;
        }

        var sensitiveNames = _options.EffectiveSensitiveNames();
        sensitiveNames.UnionWith( _captureOptions.SensitiveNames );

        var capture = await RequestLogCapture.BeginAsync( context, transId, traceId, _captureOptions,
                                                          sensitiveNames, _logger ).ConfigureAwait( false );

        requestContext?.SetHolder( capture.Holder );

        return capture;
    }


    private void LogCompletion( HttpContext context, long elapsedMilliseconds, Exception? failure )
    {
        var statusCode    = context.Response.StatusCode;
        var routeTemplate = ( context.GetEndpoint() as RouteEndpoint )?.RoutePattern.RawText
                            ?? context.Request.Path.Value
                            ?? string.Empty;
        var level = LogLevel.Information;

        if ( failure is not null || statusCode >= 500 )
        {
            level = LogLevel.Error;
        }
        else if ( statusCode >= 400 )
        {
            level = LogLevel.Warning;
        }

        _logger.Log( level, failure,
                     "HTTP {Method} {RouteTemplate} responded {StatusCode} in {ElapsedMilliseconds} ms",
                     context.Request.Method, routeTemplate, statusCode, elapsedMilliseconds );
    }


    private bool IsHealthCheck( PathString path ) =>
        _options.HealthCheckPaths.Any( healthPath => path.Equals( healthPath, StringComparison.OrdinalIgnoreCase ) );


    /// <summary>Inbound <c>X-Request-Id</c> when it is a sane token, else a generated id.</summary>
    private static string CorrelationId( HttpContext context )
    {
        var inbound = context.Request.Headers[ "X-Request-Id" ].ToString();

        return IsSaneToken( inbound ) ? inbound : Guid.NewGuid().ToString( "N", CultureInfo.InvariantCulture );
    }


    private static bool IsSaneToken( string value ) =>
        value.Length is >= 1 and <= 128 && value.All( character => character is >= '!' and <= '~' );


    /// <summary>Activity trace id, else the trace id from an inbound <c>traceparent</c> header.</summary>
    private static string? TraceId( HttpContext context )
    {
        var activity = Activity.Current;

        if ( activity is not null && activity.TraceId != default )
        {
            return activity.TraceId.ToString();
        }

        var traceparent = context.Request.Headers[ "traceparent" ].ToString();
        var parts       = traceparent.Split( '-' );

        // W3C traceparent trace ids are lowercase hex; anything else is not a valid traceparent.
        return parts.Length == 4 && parts[ 1 ].Length == 32
               && parts[ 1 ].All( character => character is >= '0' and <= '9' or >= 'a' and <= 'f' )
                   ? parts[ 1 ]
                   : null;
    }
}
