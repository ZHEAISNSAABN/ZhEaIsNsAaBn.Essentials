#region Usings
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The result of a fallible operation that returns a value: success with <see cref="Result"/>, or failure with
/// <see cref="LayerResponse.Errors"/>. <c>return value;</c>, <c>return error;</c> and <c>return ex;</c> all convert implicitly.
/// Read the value with <see cref="TryGetResult"/> or by deconstructing, so a failure is never silently read as a value.
/// </summary>
/// <remarks>
/// There is no implicit conversion from a response to its value. <c>0</c> and <see langword="false"/> are real answers, not empty
/// results; <see cref="IsFailureOrEmpty"/> covers failure plus <see langword="null"/>, empty-string and
/// empty-collection successes.
/// </remarks>
/// <example>
/// <code>
/// LayerResponse&lt;Order&gt; GetOrder( int id )
/// {
///     var order = _orders.Find( id );
///     return order is null ? CommonErrors.NotFound : order;
/// }
///
/// if ( GetOrder( 42 ).TryGetResult( out var found ) ) { Console.WriteLine( found.Id ); }
/// </code>
/// </example>
/// <typeparam name="TResult">The value type.</typeparam>
public class LayerResponse< TResult > : LayerResponse
{
    /// <summary>Creates a response from one error.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error"><see cref="Error.None"/> on success; a real error on failure.</param>
    /// <param name="result">The value, if any.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Success with a real error, or failure with <see cref="Error.None"/>.</exception>
    protected LayerResponse( bool isSuccess, Error error, TResult? result = default ) : base( isSuccess, error ) => Result = result;

    /// <summary>Creates a response from a list of errors. The list is copied; later changes to it do not affect the response.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errors">Empty or <see langword="null"/> on success; at least one real error on failure.</param>
    /// <param name="result">The value, if any.</param>
    /// <exception cref="ArgumentNullException">Failure with <paramref name="errors"/> <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="errors"/> contains a <see langword="null"/> error.</exception>
    /// <exception cref="InvalidOperationException">Success with errors, or failure with no real error.</exception>
    [ JsonConstructor ]
    protected LayerResponse( bool isSuccess, IReadOnlyList<Error>? errors, TResult? result = default ) : base( isSuccess, errors ) => Result = result;


    /// <summary>The value. <see langword="null"/> on failure unless one was supplied.</summary>
    public TResult? Result { get; }

    /// <summary>
    /// Whether the operation failed, or succeeded with no value: <see langword="null"/>, an empty string, or an empty
    /// collection or sequence. A default value such as <c>0</c> or <see langword="false"/> is a real answer and does not count as
    /// empty. May enumerate an <see cref="IEnumerable"/> result once, but never executes an <see cref="IQueryable"/>
    /// (a queryable counts as not empty). Not serialized, so writing a response never runs this check.
    /// </summary>
    [ JsonIgnore ]
    public bool IsFailureOrEmpty => IsFailure || Result is null || IsEmptyValue( Result );

    private static bool IsEmptyValue( TResult result ) =>
        result is string { Length: 0 } or ICollection { Count: 0 } ||
        ( result is IEnumerable sequence && sequence is not IQueryable && !sequence.Cast<object>().Any() );


    /// <summary>Tries to get the value, so a failure is never silently read as a value.</summary>
    /// <param name="result">The value on success; on failure, any value supplied with the failure (usually <see langword="null"/>).</param>
    /// <returns><see langword="true"/> on success; <see langword="false"/> on failure.</returns>
    public bool TryGetResult( [ MaybeNullWhen( false ) ] out TResult result )
    {
        result = Result!;
        return IsSuccess;
    }

    /// <summary>Splits the response into outcome, value and errors, so all three are handled together.</summary>
    /// <param name="isSuccess">Receives <see cref="LayerResponse.IsSuccess"/>.</param>
    /// <param name="result">Receives <see cref="Result"/>.</param>
    /// <param name="errors">Receives <see cref="LayerResponse.Errors"/>.</param>
    public void Deconstruct( out bool isSuccess, out TResult? result, out IReadOnlyList<Error> errors )
    {
        isSuccess = IsSuccess;
        result    = Result;
        errors    = Errors;
    }


    /// <summary>Creates a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="error"/> is <see cref="Error.None"/>.</exception>
    public static LayerResponse<TResult> Failure( Error error, TResult? result = default ) => new( isSuccess: false, error, result );

    /// <summary>Creates a failed response. The list is copied.</summary>
    /// <param name="errors">The errors; at least one real error.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="errors"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="errors"/> contains a <see langword="null"/> error.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="errors"/> is empty or contains <see cref="Error.None"/>.</exception>
    public static LayerResponse<TResult> Failure( IReadOnlyList<Error> errors, TResult? result = default ) => new( isSuccess: false, errors, result );

    /// <summary>Creates a failed response with the errors of another response.</summary>
    /// <param name="layerResponse">The failed response to copy errors from.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layerResponse"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="layerResponse"/> succeeded, so it has no errors to copy.</exception>
    public static LayerResponse<TResult> Failure( LayerResponse layerResponse, TResult? result = default )
    {
        ArgumentNullException.ThrowIfNull( layerResponse );


        return new( isSuccess: false, layerResponse.Errors, result );
    }

    /// <summary>Creates a failed response with the errors of another typed response.</summary>
    /// <typeparam name="TOtherResult">The value type of the source response.</typeparam>
    /// <param name="layerResponse">The failed response to copy errors from.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layerResponse"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="layerResponse"/> succeeded, so it has no errors to copy.</exception>
    public static LayerResponse<TResult> Failure< TOtherResult >( LayerResponse<TOtherResult> layerResponse, TResult? result = default )
    {
        ArgumentNullException.ThrowIfNull( layerResponse );


        return new( isSuccess: false, layerResponse.Errors, result );
    }

    /// <summary>Creates a successful response.</summary>
    /// <param name="result">The value.</param>
    /// <returns>A successful response.</returns>
    public static LayerResponse<TResult> Success( TResult? result = default ) => new( isSuccess: true, Error.None, result );

    /// <summary>Copies the outcome into a plain <see cref="LayerResponse"/>.</summary>
    /// <param name="result">The response to copy.</param>
    /// <returns>Success, or failure with the same errors.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    [ SuppressMessage( "Roslynator", "RCS1158:Static member in generic type should use a type parameter",
        Justification = "ToLayerResponse copies a plain response into the generic one; the factory surface on the generic type is the API (same rationale as the MA0018/CA1000 pin)." ) ]
    public static LayerResponse ToLayerResponse( LayerResponse result )
    {
        ArgumentNullException.ThrowIfNull( result );


        return result.IsSuccess ? LayerResponse.Success() : LayerResponse.Failure( result.Errors );
    }


    /// <summary>Wraps a value as a successful response.</summary>
    /// <param name="result">The value.</param>
    public static implicit operator LayerResponse<TResult>( TResult? result ) => Success( result );

    /// <summary>Wraps an error as a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="error"/> is <see cref="Error.None"/>.</exception>
    public static implicit operator LayerResponse<TResult>( Error error ) => Failure( error );

    /// <summary>
    /// Wraps an exception as a failed response with <see cref="Error.Unknown"/>. Cancellation is never wrapped:
    /// an <see cref="OperationCanceledException"/> is rethrown, so <c>return ex;</c> in a catch block cannot stop
    /// cancellation from propagating (STYLE_GUIDE S3, BYPASS ST-ERR-05).
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="exception"/> is an <see cref="OperationCanceledException"/>: it propagates instead of converting.</exception>
    public static implicit operator LayerResponse<TResult>( Exception exception )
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
    public static implicit operator Error( LayerResponse<TResult> response )
    {
        ArgumentNullException.ThrowIfNull( response );


        return response.Errors.Count > 0 ? response.Errors[ 0 ] : Error.None;
    }

    /// <summary>Named alternate for the implicit conversion to <see cref="Error"/> (CA2225): the first error, or <see cref="Error.None"/> on success.</summary>
    /// <param name="response">The response.</param>
    /// <returns>The first error, or <see cref="Error.None"/> on success.</returns>
    public static Error FromLayerResponse( LayerResponse<TResult> response ) => response;
}
