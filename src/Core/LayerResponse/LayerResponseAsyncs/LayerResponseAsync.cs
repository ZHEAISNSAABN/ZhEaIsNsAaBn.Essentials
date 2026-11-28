namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// A <see cref="LayerResponse"/> for long-running work that can also be <see cref="IsPaused">paused</see>.
/// A pause with no errors counts as success; a pause with errors counts as failure.
/// </summary>
public class LayerResponseAsync : LayerResponse
{
    /// <summary>Creates a response from one error.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error"><see cref="Error.None"/> on success; a real error on failure.</param>
    /// <exception cref="InvalidOperationException">Success with a real error, or failure with <see cref="Error.None"/>.</exception>
    protected LayerResponseAsync( bool isSuccess, Error error ) : base( isSuccess, error ) { }

    /// <summary>Creates a response from a list of errors.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errors">Empty or <see langword="null"/> on success; at least one real error on failure.</param>
    /// <exception cref="InvalidOperationException">Success with errors, or failure with no real error.</exception>
    protected LayerResponseAsync( bool isSuccess, List<Error>? errors = null ) : base( isSuccess, errors ) { }


    /// <summary>Whether the work was paused rather than finished.</summary>
    public bool IsPaused { get; protected internal set; }


    /// <summary>Creates a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <returns>A failed response.</returns>
    public static new LayerResponseAsync Failure( Error error ) => new( false, error );

    /// <summary>Creates a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    /// <returns>A failed response.</returns>
    public static new LayerResponseAsync Failure( List<Error> errors ) => new( false, errors );

    /// <summary>Creates a paused response. It is a failure if <paramref name="errors"/> has any errors.</summary>
    /// <param name="errors">Errors that caused the pause, if any.</param>
    /// <returns>A paused response.</returns>
    public static LayerResponseAsync Pause( List<Error>? errors ) => new( errors is not { Count: > 0 }, errors ) { IsPaused = true };

    /// <summary>Creates a paused failure.</summary>
    /// <param name="error">The error that caused the pause.</param>
    /// <returns>A paused, failed response.</returns>
    public static LayerResponseAsync Pause( Error error ) => Pause( [ error ] );

    /// <summary>Creates a paused response with no errors.</summary>
    /// <returns>A paused, successful response.</returns>
    public static LayerResponseAsync Pause() => Pause( errors: null );

    /// <summary>Creates a successful response.</summary>
    /// <returns>A successful response.</returns>
    public static new LayerResponseAsync Success() => new( true, Error.None );

    /// <summary>Copies the outcome, including a pause, into a <see cref="LayerResponseAsync{TResult}"/> with no value.</summary>
    /// <typeparam name="TResult">The value type of the new response.</typeparam>
    /// <param name="result">The response to copy.</param>
    /// <returns>The same pause, success or failure.</returns>
    public static LayerResponseAsync<TResult> ToLayerResponseAsync< TResult >( LayerResponseAsync result )
    {
        if ( result.IsPaused ) { return LayerResponseAsync<TResult>.Pause( result.Errors ); }


        return result.IsFailure ? LayerResponseAsync<TResult>.Failure( result.Errors ) : LayerResponseAsync<TResult>.Success();
    }


    /// <summary>Wraps an error as a failed response.</summary>
    /// <param name="error">The error.</param>
    public static implicit operator LayerResponseAsync( Error error ) => Failure( error );

    /// <summary>Wraps errors as a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    public static implicit operator LayerResponseAsync( List<Error> errors ) => Failure( errors );

    /// <summary>Gets the first error, or <see cref="Error.None"/> if there is none.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator Error( LayerResponseAsync response ) => response.Errors.FirstOrDefault() ?? Error.None;

    /// <summary>Gets the errors.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator List<Error>( LayerResponseAsync response ) => response.Errors;
}
