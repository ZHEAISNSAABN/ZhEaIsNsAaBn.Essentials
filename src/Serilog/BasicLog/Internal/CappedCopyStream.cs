namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Write-through response stream: every byte goes to the real response stream unchanged, and the
/// first <c>cap</c> bytes are copied aside for the audit capture. Streaming responses keep
/// streaming; capture memory stays bounded by the cap.
/// </summary>
[ SuppressMessage( "Usage", "CA2213:Disposable fields should be disposed",
                   Justification = "The inner stream is the real response stream; it is restored and owned by the host, never disposed here." ) ]
internal sealed class CappedCopyStream : Stream
{
    private readonly Stream       _inner;
    private readonly MemoryStream _copy = new();
    private readonly int          _cap;


    public CappedCopyStream( Stream inner, int cap )
    {
        _inner = inner;
        _cap   = cap;
    }


    /// <summary>Whether the response exceeded the capture cap.</summary>
    public bool Truncated { get; private set; }

    /// <summary>The copied bytes (at most the cap).</summary>
    public byte[] CapturedBytes() => _copy.ToArray();


    public override bool CanRead  => false;
    public override bool CanSeek  => false;
    public override bool CanWrite => true;
    public override long Length   => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }


    public override void Write( byte[] buffer, int offset, int count )
    {
        Copy( buffer.AsSpan( offset, count ) );
        _inner.Write( buffer, offset, count );
    }

    public override void Write( ReadOnlySpan<byte> buffer )
    {
        Copy( buffer );
        _inner.Write( buffer );
    }

    public override async Task WriteAsync( byte[] buffer, int offset, int count, CancellationToken cancellationToken )
    {
        Copy( buffer.AsSpan( offset, count ) );
        await _inner.WriteAsync( buffer.AsMemory( offset, count ), cancellationToken ).ConfigureAwait( false );
    }

    public override async ValueTask WriteAsync( ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default )
    {
        Copy( buffer.Span );
        await _inner.WriteAsync( buffer, cancellationToken ).ConfigureAwait( false );
    }


    private void Copy( ReadOnlySpan<byte> buffer )
    {
        var room = _cap - (int) _copy.Length;

        if ( room <= 0 )
        {
            Truncated = true;

            return;
        }

        if ( buffer.Length > room )
        {
            Truncated = true;
            buffer    = buffer[ ..room ];
        }

        _copy.Write( buffer );
    }


    public override void Flush() => _inner.Flush();

    public override Task FlushAsync( CancellationToken cancellationToken ) => _inner.FlushAsync( cancellationToken );

    public override int Read( byte[] buffer, int offset, int count ) => throw new NotSupportedException();

    public override long Seek( long offset, SeekOrigin origin ) => throw new NotSupportedException();

    public override void SetLength( long value ) => throw new NotSupportedException();


    protected override void Dispose( bool disposing )
    {
        if ( disposing )
        {
            _copy.Dispose();
        }

        base.Dispose( disposing );
    }
}
