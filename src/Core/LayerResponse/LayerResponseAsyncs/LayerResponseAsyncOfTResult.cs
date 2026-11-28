namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// A <see cref="LayerResponse{TResult}"/> for long-running work that can also be <see cref="IsPaused">paused</see>.
/// A pause with no errors counts as success; a pause with errors counts as failure.
/// </summary>
/// <typeparam name="TResult">The value type.</typeparam>
public class LayerResponseAsync< TResult > : LayerResponse<TResult>
{
    /// <summary>Creates a response from one error.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error"><see cref="Error.None"/> on success; a real error on failure.</param>
    /// <param name="result">The value, if any.</param>
    /// <exception cref="InvalidOperationException">Success with a real error, or failure with <see cref="Error.None"/>.</exception>
    protected LayerResponseAsync( bool isSuccess, Error error, TResult? result = default ) : base( isSuccess, error, result ) { }

    /// <summary>Creates a response from a list of errors.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errors">Empty or <see langword="null"/> on success; at least one real error on failure.</param>
    /// <param name="result">The value, if any.</param>
    /// <exception cref="InvalidOperationException">Success with errors, or failure with no real error.</exception>
    protected LayerResponseAsync( bool isSuccess, List<Error>? errors, TResult? result = default ) : base( isSuccess, errors, result ) { }


    /// <summary>Whether the work was paused rather than finished.</summary>
    public bool IsPaused { get; protected internal set; }


    /// <summary>Creates a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static new LayerResponseAsync<TResult> Failure( Error error, TResult? result = default ) => new( false, error, result );

    /// <summary>Creates a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static new LayerResponseAsync<TResult> Failure( List<Error> errors, TResult? result = default ) => new( false, errors, result );

    /// <summary>Creates a failed response with the errors of another response.</summary>
    /// <param name="layerResponse">The failed response to copy errors from.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponseAsync<TResult> Failure( LayerResponseAsync layerResponse, TResult? result = default )
        => new( false, layerResponse.Errors, result );

    /// <summary>Creates a failed response with the errors of another typed response.</summary>
    /// <typeparam name="TOtherResult">The value type of the source response.</typeparam>
    /// <param name="layerResponse">The failed response to copy errors from.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponseAsync<TResult> Failure< TOtherResult >( LayerResponseAsync<TOtherResult> layerResponse, TResult? result = default )
        => new( false, layerResponse.Errors, result );

    /// <summary>Creates a paused response. It is a failure if <paramref name="errors"/> has any errors.</summary>
    /// <param name="errors">Errors that caused the pause, if any.</param>
    /// <param name="result">The value so far, if any.</param>
    /// <returns>A paused response.</returns>
    public static LayerResponseAsync<TResult> Pause( List<Error>? errors, TResult? result )
        => new( errors is not { Count: > 0 }, errors, result ) { IsPaused = true };

    /// <summary>Creates a paused response with no value.</summary>
    /// <param name="errors">Errors that caused the pause, if any.</param>
    /// <returns>A paused response.</returns>
    public static LayerResponseAsync<TResult> Pause( List<Error>? errors ) => Pause( errors, default );

    /// <summary>Creates a paused failure with no value.</summary>
    /// <param name="error">The error that caused the pause.</param>
    /// <returns>A paused, failed response.</returns>
    public static LayerResponseAsync<TResult> Pause( Error error ) => Pause( [ error ], default );

    /// <summary>Creates a paused failure with a value.</summary>
    /// <param name="error">The error that caused the pause.</param>
    /// <param name="result">The value so far.</param>
    /// <returns>A paused, failed response.</returns>
    public static LayerResponseAsync<TResult> Pause( Error error, TResult? result ) => Pause( [ error ], result );

    /// <summary>Creates a paused response with a value and no errors.</summary>
    /// <param name="result">The value so far.</param>
    /// <returns>A paused, successful response.</returns>
    public static LayerResponseAsync<TResult> Pause( TResult? result ) => Pause( errors: null, result );

    /// <summary>Creates a paused response with no value and no errors.</summary>
    /// <returns>A paused, successful response.</returns>
    public static LayerResponseAsync<TResult> Pause() => Pause( errors: null, result: default );

    /// <summary>Creates a successful response.</summary>
    /// <param name="result">The value.</param>
    /// <returns>A successful response.</returns>
    public static new LayerResponseAsync<TResult> Success( TResult? result = default ) => new( true, Error.None, result );

    /// <summary>Copies the outcome into a plain <see cref="LayerResponse"/>. A pause counts as success.</summary>
    /// <param name="result">The response to copy.</param>
    /// <returns>Success, or failure with the same errors.</returns>
    public static LayerResponse ToLayerResponse( LayerResponseAsync result )
        => result.IsSuccess || result.IsPaused ? LayerResponse.Success() : LayerResponse.Failure( result.Errors );

    /// <summary>Copies the outcome, including a pause, into a <see cref="LayerResponseAsync{TResult}"/> of another type, with no value.</summary>
    /// <typeparam name="TResult2">The value type of the new response.</typeparam>
    /// <param name="result">The response to copy.</param>
    /// <returns>The same pause, success or failure.</returns>
    public static LayerResponseAsync<TResult2> ToLayerResponseAsync< TResult2 >( LayerResponseAsync<TResult> result )
    {
        if ( result.IsPaused ) { return LayerResponseAsync<TResult2>.Pause( result.Errors ); }


        return result.IsFailure ? LayerResponseAsync<TResult2>.Failure( result.Errors ) : LayerResponseAsync<TResult2>.Success();
    }

    /// <summary>Copies the outcome, including a pause, into a <see cref="LayerResponseAsync"/>.</summary>
    /// <param name="result">The response to copy.</param>
    /// <returns>The same pause, success or failure.</returns>
    public static LayerResponseAsync ToLayerResponseAsync( LayerResponseAsync<TResult> result )
    {
        if ( result.IsPaused ) { return LayerResponseAsync.Pause( result.Errors ); }


        return result.IsFailure ? LayerResponseAsync.Failure( result.Errors ) : LayerResponseAsync.Success();
    }


    /// <summary>Wraps a value as a successful response.</summary>
    /// <param name="result">The value.</param>
    public static implicit operator LayerResponseAsync<TResult>( TResult? result ) => Success( result );

    /// <summary>Gets the value.</summary>
    /// <param name="result">The response.</param>
    public static implicit operator TResult( LayerResponseAsync<TResult> result ) => result.Result!;

    /// <summary>Wraps an error as a failed response.</summary>
    /// <param name="error">The error.</param>
    public static implicit operator LayerResponseAsync<TResult>( Error error ) => Failure( error );

    /// <summary>Wraps errors as a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    public static implicit operator LayerResponseAsync<TResult>( List<Error> errors ) => Failure( errors );

    /// <summary>Wraps an exception as a failed response with <see cref="Error.Unknown"/>.</summary>
    /// <param name="exception">The exception.</param>
    public static implicit operator LayerResponseAsync<TResult>( Exception exception ) => Failure( Error.Unknown( exception ) );

    /// <summary>Gets the first error, or <see cref="Error.None"/> if there is none.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator Error( LayerResponseAsync<TResult> response ) => response.Errors.FirstOrDefault() ?? Error.None;

    /// <summary>Gets the errors.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator List<Error>( LayerResponseAsync<TResult> response ) => response.Errors;
}
