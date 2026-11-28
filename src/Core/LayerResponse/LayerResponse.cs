namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The result of a fallible operation with no value: either success, or failure with one or more <see cref="Error"/>s
/// (STYLE_GUIDE §3). Return an <see cref="Error"/> or a list of them directly; implicit conversions build the response.
/// </summary>
public class LayerResponse
{
    /// <summary>Creates a response from one error.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error"><see cref="Error.None"/> on success; a real error on failure.</param>
    /// <exception cref="InvalidOperationException">Success with a real error, or failure with <see cref="Error.None"/>.</exception>
    protected LayerResponse( bool isSuccess, Error error )
    {
        if ( isSuccess && error != Error.None ) { throw new InvalidOperationException( "A successful response can't carry an error." ); }


        if ( !isSuccess && error == Error.None ) { throw new InvalidOperationException( "A failed response needs an error." ); }


        IsSuccess = isSuccess;
        Errors    = isSuccess ? [] : [ error ];
    }

    /// <summary>Creates a response from a list of errors.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errors">Empty or <see langword="null"/> on success; at least one real error on failure.</param>
    /// <exception cref="InvalidOperationException">Success with errors, or failure with no real error.</exception>
    protected LayerResponse( bool isSuccess, List<Error>? errors = null )
    {
        if ( isSuccess && errors?.Count > 0 ) { throw new InvalidOperationException( "A successful response can't carry errors." ); }


        if ( !isSuccess && ( errors is null || errors.Count == 0 || errors.Exists( e => e == Error.None ) ) )
        {
            throw new InvalidOperationException( "A failed response needs at least one real error." );
        }


        IsSuccess = isSuccess;
        Errors    = errors ?? [];
    }


    /// <summary>The errors. Empty on success.</summary>
    public List<Error> Errors { get; }

    /// <summary>Whether the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>Whether the operation failed.</summary>
    public bool IsFailure => !IsSuccess;


    /// <summary>Creates a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponse Failure( Error error ) => new( false, error );

    /// <summary>Creates a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponse Failure( List<Error> errors ) => new( false, errors );

    /// <summary>Creates a successful response.</summary>
    /// <returns>A successful response.</returns>
    public static LayerResponse Success() => new( true, Error.None );

    /// <summary>Copies the outcome into a <see cref="LayerResponse{TResult}"/> with no value.</summary>
    /// <typeparam name="TResult">The value type of the new response.</typeparam>
    /// <param name="result">The response to copy.</param>
    /// <returns>Success, or failure with the same errors.</returns>
    public static LayerResponse<TResult> ToLayerResponse< TResult >( LayerResponse result )
        => result.IsSuccess ? LayerResponse<TResult>.Success() : LayerResponse<TResult>.Failure( result.Errors );


    /// <summary>Wraps an error as a failed response.</summary>
    /// <param name="error">The error.</param>
    public static implicit operator LayerResponse( Error error ) => Failure( error );

    /// <summary>Wraps errors as a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    public static implicit operator LayerResponse( List<Error> errors ) => Failure( errors );

    /// <summary>Gets the first error, or <see cref="Error.None"/> on success.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator Error( LayerResponse response ) => response.Errors.FirstOrDefault() ?? Error.None;

    /// <summary>Gets the errors.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator List<Error>( LayerResponse response ) => response.Errors;
}
