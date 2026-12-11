#region Usings
using System.Collections.ObjectModel;
using System.Runtime.ExceptionServices;
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The result of a fallible operation with no value: either success, or failure with one or more <see cref="Error"/>s
/// (STYLE_GUIDE S3). Return an <see cref="Error"/> or a list of them directly; implicit conversions build the response.
/// </summary>
/// <remarks>
/// Expected failures are errors, not exceptions. The exception conversion never wraps cancellation: an
/// <see cref="OperationCanceledException"/> propagates, so <c>return ex;</c> in a catch block cannot swallow it.
/// </remarks>
/// <example>
/// <code>
/// LayerResponse Save( Customer customer )
/// {
///     if ( string.IsNullOrWhiteSpace( customer.Email ) ) { return CommonErrors.ValidationFailed; }
///
///     _customers.Save( customer );
///     return LayerResponse.Success();
/// }
/// </code>
/// </example>
public class LayerResponse
{
    private static readonly ReadOnlyCollection<Error> _emptyErrors = new( [] );


    /// <summary>Creates a response from one error.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error"><see cref="Error.None"/> on success; a real error on failure.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Success with a real error, or failure with <see cref="Error.None"/>.</exception>
    protected LayerResponse( bool isSuccess, Error error )
    {
        ArgumentNullException.ThrowIfNull( error );


        if ( isSuccess && error != Error.None ) { throw new InvalidOperationException( "A successful response can't carry an error." ); }


        if ( !isSuccess && error == Error.None ) { throw new InvalidOperationException( "A failed response needs an error." ); }


        IsSuccess = isSuccess;
        Errors    = isSuccess ? _emptyErrors : new ReadOnlyCollection<Error>( [ error ] );
    }

    /// <summary>Creates a response from a list of errors. The list is copied; later changes to it do not affect the response.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errors">Empty or <see langword="null"/> on success; at least one real error on failure.</param>
    /// <exception cref="ArgumentNullException">Failure with <paramref name="errors"/> <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="errors"/> contains a <see langword="null"/> error.</exception>
    /// <exception cref="InvalidOperationException">Success with errors, or failure with no real error.</exception>
    [ JsonConstructor ]
    protected LayerResponse( bool isSuccess, IReadOnlyList<Error>? errors = null )
    {
        if ( isSuccess && errors?.Count > 0 ) { throw new InvalidOperationException( "A successful response can't carry errors." ); }


        if ( !isSuccess )
        {
            ArgumentNullException.ThrowIfNull( errors );


            if ( errors.Count == 0 ) { throw new InvalidOperationException( "A failed response needs at least one real error." ); }


            foreach ( var error in errors )
            {
                if ( error is null ) { throw new ArgumentException( "The error list contains a null error.", nameof( errors ) ); }


                if ( error == Error.None ) { throw new InvalidOperationException( "A failed response needs at least one real error." ); }
            }
        }


        IsSuccess = isSuccess;
        Errors    = errors is null || errors.Count == 0 ? _emptyErrors : new ReadOnlyCollection<Error>( [ ..errors ] );
    }


    /// <summary>The errors. Empty on success. Read-only; the response owns its copy.</summary>
    public IReadOnlyList<Error> Errors { get; }

    /// <summary>Whether the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>Whether the operation failed. Not serialized; <see cref="IsSuccess"/> carries the state.</summary>
    [ JsonIgnore ]
    public bool IsFailure => !IsSuccess;


    /// <summary>Creates a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <returns>A failed response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="error"/> is <see cref="Error.None"/>.</exception>
    public static LayerResponse Failure( Error error ) => new( isSuccess: false, error );

    /// <summary>Creates a failed response. The list is copied.</summary>
    /// <param name="errors">The errors; at least one real error.</param>
    /// <returns>A failed response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="errors"/> contains a <see langword="null"/> error.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="errors"/> is empty or contains <see cref="Error.None"/>.</exception>
    public static LayerResponse Failure( IReadOnlyList<Error> errors ) => new( isSuccess: false, errors );

    /// <summary>Creates a successful response.</summary>
    /// <returns>A successful response.</returns>
    public static LayerResponse Success() => new( isSuccess: true, Error.None );

    /// <summary>Copies the outcome into a <see cref="LayerResponse{TResult}"/> with no value.</summary>
    /// <typeparam name="TResult">The value type of the new response.</typeparam>
    /// <param name="result">The response to copy.</param>
    /// <returns>Success, or failure with the same errors.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static LayerResponse<TResult> ToLayerResponse< TResult >( LayerResponse result )
    {
        ArgumentNullException.ThrowIfNull( result );


        return result.IsSuccess ? LayerResponse<TResult>.Success() : LayerResponse<TResult>.Failure( result.Errors );
    }


    /// <summary>Wraps an error as a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="error"/> is <see cref="Error.None"/>.</exception>
    public static implicit operator LayerResponse( Error error ) => Failure( error );

    /// <summary>
    /// Wraps an exception as a failed response with <see cref="Error.Unknown"/>. Cancellation is never wrapped:
    /// an <see cref="OperationCanceledException"/> is rethrown, so <c>return ex;</c> in a catch block cannot stop
    /// cancellation from propagating (STYLE_GUIDE S3, BYPASS ST-ERR-05).
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="exception"/> is an <see cref="OperationCanceledException"/>: it propagates instead of converting.</exception>
    public static implicit operator LayerResponse( Exception exception )
    {
        ArgumentNullException.ThrowIfNull( exception );


        if ( exception is OperationCanceledException )
        {
            ExceptionDispatchInfo.Capture( exception ).Throw();
        }


        return Failure( Error.Unknown( exception ) );
    }

    /// <summary>Gets the first error, or <see cref="Error.None"/> on success.</summary>
    /// <param name="response">The response.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static implicit operator Error( LayerResponse response )
    {
        ArgumentNullException.ThrowIfNull( response );


        return response.Errors.Count > 0 ? response.Errors[ 0 ] : Error.None;
    }

    /// <summary>Named alternate for the implicit conversion to <see cref="Error"/> (CA2225): the first error, or <see cref="Error.None"/> on success.</summary>
    /// <param name="response">The response.</param>
    /// <returns>The first error, or <see cref="Error.None"/> on success.</returns>
    public static Error ToError( LayerResponse response ) => response;
}
