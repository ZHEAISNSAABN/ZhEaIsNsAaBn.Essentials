#region Usings
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// One request's audit capture: reads and sanitizes the request body, opens the store entry
/// (directly or through the buffered writer), wraps the response stream, and closes the entry at
/// the end. Every store failure is caught and logged - auditing never breaks the request.
/// </summary>
[ SuppressMessage( "Design", "CA1001:Types that own disposable fields should be disposable",
                   Justification = "The response copy stream is disposed in CompleteAsync, which the middleware always calls in its finally block." ) ]
internal sealed class RequestLogCapture
{
    private readonly HttpContext       _context;
    private readonly RequestLogOptions _options;
    private readonly HashSet<string>   _sensitiveNames;
    private readonly ILogger           _logger;
    private          Stream?           _originalResponseBody;
    private          CappedCopyStream? _responseCopy;


    private RequestLogCapture( HttpContext context, RequestLogOptions options, HashSet<string> sensitiveNames, ILogger logger )
    {
        _context        = context;
        _options        = options;
        _sensitiveNames = sensitiveNames;
        _logger         = logger;
    }


    /// <summary>The id cell shared with the scoped context and the completion.</summary>
    public LogIdHolder Holder { get; } = new();


    /// <summary>
    /// Starts capture for a request: buffers and sanitizes the request body, inserts the entry,
    /// and wraps the response stream. Returns the session to complete after the pipeline runs.
    /// </summary>
    public static async Task<RequestLogCapture> BeginAsync( HttpContext context, string transId, string? traceId,
                                                            RequestLogOptions options, HashSet<string> sensitiveNames,
                                                            ILogger logger )
    {
        var capture = new RequestLogCapture( context, options, sensitiveNames, logger );
        var entry   = await capture.BuildEntryAsync( transId, traceId ).ConfigureAwait( false );

        await capture.InsertAsync( entry ).ConfigureAwait( false );

        if ( options.CaptureResponseBody )
        {
            capture._originalResponseBody = context.Response.Body;
            capture._responseCopy         = new CappedCopyStream( capture._originalResponseBody, options.MaxBodyBytes );
            context.Response.Body         = capture._responseCopy;
        }

        return capture;
    }


    /// <summary>Closes the entry with the outcome; restores the response stream first.</summary>
    public async Task CompleteAsync( long elapsedMilliseconds, Exception? exception )
    {
        string? responseBody = null;

        if ( _responseCopy is not null && _originalResponseBody is not null )
        {
            _context.Response.Body = _originalResponseBody;
            responseBody           = Decode( _responseCopy.CapturedBytes(), _responseCopy.Truncated );
            responseBody           = JsonBodySanitizer.Sanitize( responseBody,
                                                                 _options.ResponseBodyTypeResolver?.Invoke( _context ),
                                                                 _sensitiveNames );
            await _responseCopy.DisposeAsync().ConfigureAwait( false );
        }

        var completion = new RequestLogCompletion
        {
            CompletedAt         = DateTimeOffset.UtcNow,
            ElapsedMilliseconds = elapsedMilliseconds,
            StatusCode          = _context.Response.StatusCode,
            ResponseBody        = responseBody,
            ExceptionType       = exception?.GetType().FullName,
            ExceptionMessage    = exception?.Message,
            ExceptionStackTrace = exception?.StackTrace,
        };

        await CompleteStoreAsync( completion ).ConfigureAwait( false );
    }


    private async Task<RequestLogEntry> BuildEntryAsync( string transId, string? traceId )
    {
        var request = _context.Request;

        return new RequestLogEntry
        {
            StartedAt      = DateTimeOffset.UtcNow,
            Method         = request.Method,
            Path           = request.Path.Value ?? string.Empty,
            RouteTemplate  = ( _context.GetEndpoint() as RouteEndpoint )?.RoutePattern.RawText,
            QueryString    = request.QueryString.Value ?? string.Empty,
            CallerIp       = _context.Connection.RemoteIpAddress?.ToString(),
            TransId        = transId,
            TraceId        = traceId,
            RequestHeaders = JsonBodySanitizer.SanitizeHeaders( request.Headers, _sensitiveNames ),
            RequestBody    = await ReadRequestBodyAsync().ConfigureAwait( false ),
            ContentType    = request.ContentType,
        };
    }


    private async Task<string?> ReadRequestBodyAsync()
    {
        if ( !_options.CaptureRequestBody )
        {
            return null;
        }

        var request = _context.Request;

        request.EnableBuffering();

        var buffer = new byte[ _options.MaxBodyBytes + 1 ];
        var read   = 0;
        int chunk;

        while ( read < buffer.Length
                && ( chunk = await request.Body.ReadAsync( buffer.AsMemory( read ), _context.RequestAborted )
                                          .ConfigureAwait( false ) ) > 0 )
        {
            read += chunk;
        }

        request.Body.Position = 0;

        if ( read == 0 )
        {
            return null;
        }

        var truncated = read > _options.MaxBodyBytes;
        var body      = Decode( buffer.AsSpan( 0, Math.Min( read, _options.MaxBodyBytes ) ).ToArray(), truncated );

        return JsonBodySanitizer.Sanitize( body, _options.RequestBodyTypeResolver?.Invoke( _context ), _sensitiveNames );
    }


    private static string Decode( byte[] bytes, bool truncated )
    {
        var text = Encoding.UTF8.GetString( bytes );

        return truncated ? text + "\n...[truncated]" : text;
    }


    [ SuppressMessage( "Design", "CA1031:Do not catch general exception types",
                       Justification = "Store failures must never break the request; they are logged and capture continues without an entry." ) ]
    private async Task InsertAsync( RequestLogEntry entry )
    {
        try
        {
            if ( _options.Buffered )
            {
                Writer().EnqueueInsert( entry, Holder );
            }
            else
            {
                var store = _context.RequestServices.GetRequiredService<IRequestLogStore>();

                Holder.Id = await store.InsertAsync( entry, _context.RequestAborted ).ConfigureAwait( false );
            }
        }
        catch ( Exception exception )
        {
            _logger.LogError( exception, "Request-audit insert failed; the request itself was not affected." );
        }
    }


    [ SuppressMessage( "Design", "CA1031:Do not catch general exception types",
                       Justification = "Store failures must never break the request; they are logged and the response proceeds." ) ]
    private async Task CompleteStoreAsync( RequestLogCompletion completion )
    {
        try
        {
            if ( _options.Buffered )
            {
                Writer().EnqueueComplete( Holder, completion );
            }
            else if ( Holder.Id is { } id )
            {
                var store = _context.RequestServices.GetRequiredService<IRequestLogStore>();

                await store.CompleteAsync( id, completion, CancellationToken.None ).ConfigureAwait( false );
            }
        }
        catch ( Exception exception )
        {
            _logger.LogError( exception, "Request-audit completion failed; the request itself was not affected." );
        }
    }


    private BufferedRequestLogWriter Writer() =>
        _context.RequestServices.GetRequiredService<BufferedRequestLogWriter>();
}
