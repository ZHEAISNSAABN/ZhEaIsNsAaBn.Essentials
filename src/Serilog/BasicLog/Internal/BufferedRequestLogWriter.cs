#region Usings
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Background writer for buffered request-audit writes: a bounded channel with a single reader, so
/// an insert and its completion execute in enqueue order and store latency stays off the request
/// path. When the queue is full the oldest write is dropped and counted in a warning log - a slow
/// store degrades audit completeness, never request latency or memory. On shutdown the queue is
/// completed and drained. Store failures are caught and logged; they never break a request.
/// </summary>
[ SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection (IHostedService registration in AddRequestLogStore)." ) ]
internal sealed class BufferedRequestLogWriter : BackgroundService
{
    private readonly Channel<WorkItem>        _channel;
    private readonly IServiceScopeFactory     _scopeFactory;
    private readonly ILogger<BufferedRequestLogWriter> _logger;
#if NET9_0_OR_GREATER
    private readonly Lock                     _enqueueGate = new();
#else
    private readonly object                   _enqueueGate = new();
#endif
    private          long                     _dropped;


    public BufferedRequestLogWriter( RequestLogOptions options, IServiceScopeFactory scopeFactory,
                                     ILogger<BufferedRequestLogWriter> logger )
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
        _channel      = Channel.CreateBounded<WorkItem>( new BoundedChannelOptions( Math.Max( 1, options.ChannelCapacity ) )
        {
            SingleReader = true,
            FullMode     = BoundedChannelFullMode.Wait,
        } );
    }


    /// <summary>Queues an insert; <paramref name="holder"/> receives the store id when it runs.</summary>
    public void EnqueueInsert( RequestLogEntry entry, LogIdHolder holder ) =>
        Enqueue( new WorkItem( entry, null, holder ) );

    /// <summary>Queues a completion for the insert that filled <paramref name="holder"/>.</summary>
    public void EnqueueComplete( LogIdHolder holder, RequestLogCompletion completion ) =>
        Enqueue( new WorkItem( null, completion, holder ) );


    private void Enqueue( WorkItem item )
    {
        lock ( _enqueueGate )
        {
            if ( _channel.Writer.TryWrite( item ) )
            {
                return;
            }

            // Full: drop the oldest queued write so the newest audit facts survive.
            if ( _channel.Reader.TryRead( out _ ) )
            {
                var dropped = Interlocked.Increment( ref _dropped );

                if ( dropped == 1 || dropped % 100 == 0 )
                {
                    _logger.LogWarning( "Request-audit queue full: dropped {DroppedCount} oldest write(s) so far. " +
                                        "The store is slower than the request rate; raise ChannelCapacity or speed up the store.",
                                        dropped );
                }
            }

            _channel.Writer.TryWrite( item );
        }
    }


    protected override async Task ExecuteAsync( CancellationToken stoppingToken )
    {
        await foreach ( var item in _channel.Reader.ReadAllAsync( stoppingToken ).ConfigureAwait( false ) )
        {
            await ExecuteItemAsync( item ).ConfigureAwait( false );
        }
    }


    public override async Task StopAsync( CancellationToken cancellationToken )
    {
        // Complete the queue, then let the base class wait for the drain (bounded by the host
        // shutdown timeout carried in cancellationToken).
        _channel.Writer.TryComplete();

        await base.StopAsync( cancellationToken ).ConfigureAwait( false );
    }


    [ SuppressMessage( "Design", "CA1031:Do not catch general exception types",
                       Justification = "Store failures must never break requests or kill the writer; they are logged and the next write proceeds." ) ]
    private async Task ExecuteItemAsync( WorkItem item )
    {
        try
        {
            var scope = _scopeFactory.CreateAsyncScope();

            try
            {
                var store = scope.ServiceProvider.GetRequiredService<IRequestLogStore>();

                if ( item.Entry is not null )
                {
                    item.Holder.Id = await store.InsertAsync( item.Entry, CancellationToken.None ).ConfigureAwait( false );
                }
                else if ( item.Holder.Id is { } id && item.Completion is not null )
                {
                    await store.CompleteAsync( id, item.Completion, CancellationToken.None ).ConfigureAwait( false );
                }
                // A completion whose insert was dropped or failed has no id: nothing to close.
            }
            finally
            {
                await scope.DisposeAsync().ConfigureAwait( false );
            }
        }
        catch ( Exception exception )
        {
            _logger.LogError( exception, "Request-audit store write failed; the request itself was not affected." );
        }
    }


    private sealed record WorkItem( RequestLogEntry? Entry, RequestLogCompletion? Completion, LogIdHolder Holder );
}
