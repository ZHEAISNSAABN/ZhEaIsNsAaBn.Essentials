namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>
/// In-memory <see cref="IRequestLogStore"/>: records inserts and completions in call order,
/// optionally throwing to prove store failures never break a request.
/// </summary>
internal sealed class FakeRequestLogStore : IRequestLogStore
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly List<(Guid Id, RequestLogEntry Entry)>       _inserts     = [];
    private readonly List<(Guid Id, RequestLogCompletion Done)>   _completions = [];
    private readonly List<string>                                 _calls       = [];


    /// <summary>When true, every store call throws.</summary>
    public bool ThrowOnWrite { get; set; }

    public IReadOnlyList<(Guid Id, RequestLogEntry Entry)> Inserts
    {
        get { lock ( _gate ) { return [ .._inserts ]; } }
    }

    public IReadOnlyList<(Guid Id, RequestLogCompletion Done)> Completions
    {
        get { lock ( _gate ) { return [ .._completions ]; } }
    }

    /// <summary>Call order across both methods: <c>insert</c> / <c>complete</c>.</summary>
    public IReadOnlyList<string> Calls
    {
        get { lock ( _gate ) { return [ .._calls ]; } }
    }


    public Task<Guid> InsertAsync( RequestLogEntry entry, CancellationToken cancellationToken )
    {
        if ( ThrowOnWrite )
        {
            throw new InvalidOperationException( "store is down" );
        }

        var id = Guid.NewGuid();

        lock ( _gate )
        {
            _inserts.Add( ( id, entry ) );
            _calls.Add( "insert" );
        }

        return Task.FromResult( id );
    }

    public Task CompleteAsync( Guid id, RequestLogCompletion completion, CancellationToken cancellationToken )
    {
        if ( ThrowOnWrite )
        {
            throw new InvalidOperationException( "store is down" );
        }

        lock ( _gate )
        {
            _completions.Add( ( id, completion ) );
            _calls.Add( "complete" );
        }

        return Task.CompletedTask;
    }
}
