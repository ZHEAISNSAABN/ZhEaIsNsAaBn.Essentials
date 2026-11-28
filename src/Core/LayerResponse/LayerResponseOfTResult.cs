#region Usings
using System.Collections;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The result of a fallible operation that returns a value: success with <see cref="Result"/>, or failure with
/// <see cref="LayerResponse.Errors"/>. <c>return value;</c>, <c>return error;</c> and <c>return ex;</c> all convert implicitly.
/// </summary>
/// <typeparam name="TResult">The value type.</typeparam>
public class LayerResponse< TResult > : LayerResponse
{
    /// <summary>Creates a response from one error.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error"><see cref="Error.None"/> on success; a real error on failure.</param>
    /// <param name="result">The value, if any.</param>
    /// <exception cref="InvalidOperationException">Success with a real error, or failure with <see cref="Error.None"/>.</exception>
    protected LayerResponse( bool isSuccess, Error error, TResult? result = default ) : base( isSuccess, error ) => Result = result;

    /// <summary>Creates a response from a list of errors.</summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="errors">Empty or <see langword="null"/> on success; at least one real error on failure.</param>
    /// <param name="result">The value, if any.</param>
    /// <exception cref="InvalidOperationException">Success with errors, or failure with no real error.</exception>
    protected LayerResponse( bool isSuccess, List<Error>? errors, TResult? result = default ) : base( isSuccess, errors ) => Result = result;


    /// <summary>The value. <see langword="default"/> on failure unless one was supplied.</summary>
    public TResult? Result { get; }

    /// <summary>Whether the operation failed, or succeeded with a <see langword="default"/> value or an empty collection.</summary>
    public bool IsFailureOrEmpty => IsFailure || Equals( Result, default( TResult ) ) || Result is ICollection { Count: 0 };


    /// <summary>Creates a failed response.</summary>
    /// <param name="error">The error.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponse<TResult> Failure( Error error, TResult? result = default ) => new( false, error, result );

    /// <summary>Creates a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponse<TResult> Failure( List<Error> errors, TResult? result = default ) => new( false, errors, result );

    /// <summary>Creates a failed response with the errors of another response.</summary>
    /// <param name="layerResponse">The failed response to copy errors from.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponse<TResult> Failure( LayerResponse layerResponse, TResult? result = default )
        => new( false, layerResponse.Errors, result );

    /// <summary>Creates a failed response with the errors of another typed response.</summary>
    /// <typeparam name="TOtherResult">The value type of the source response.</typeparam>
    /// <param name="layerResponse">The failed response to copy errors from.</param>
    /// <param name="result">An optional value to return with the failure.</param>
    /// <returns>A failed response.</returns>
    public static LayerResponse<TResult> Failure< TOtherResult >( LayerResponse<TOtherResult> layerResponse, TResult? result = default )
        => new( false, layerResponse.Errors, result );

    /// <summary>Creates a successful response.</summary>
    /// <param name="result">The value.</param>
    /// <returns>A successful response.</returns>
    public static LayerResponse<TResult> Success( TResult? result = default ) => new( true, Error.None, result );

    /// <summary>Copies the outcome into a <see cref="LayerResponse{TResult}"/> of another type, with no value.</summary>
    /// <typeparam name="TResult2">The value type of the new response.</typeparam>
    /// <param name="result">The response to copy.</param>
    /// <returns>Success, or failure with the same errors.</returns>
    public static new LayerResponse<TResult2> ToLayerResponse< TResult2 >( LayerResponse result )
        => result.IsSuccess ? LayerResponse<TResult2>.Success() : LayerResponse<TResult2>.Failure( result.Errors );

    /// <summary>Copies the outcome into a plain <see cref="LayerResponse"/>.</summary>
    /// <param name="result">The response to copy.</param>
    /// <returns>Success, or failure with the same errors.</returns>
    public static LayerResponse ToLayerResponse( LayerResponse result )
        => result.IsSuccess ? LayerResponse.Success() : LayerResponse.Failure( result.Errors );


    /// <summary>Wraps a value as a successful response.</summary>
    /// <param name="result">The value.</param>
    public static implicit operator LayerResponse<TResult>( TResult? result ) => Success( result );

    /// <summary>Gets the value.</summary>
    /// <param name="result">The response.</param>
    public static implicit operator TResult( LayerResponse<TResult> result ) => result.Result!;

    /// <summary>Wraps an error as a failed response.</summary>
    /// <param name="error">The error.</param>
    public static implicit operator LayerResponse<TResult>( Error error ) => Failure( error );

    /// <summary>Wraps errors as a failed response.</summary>
    /// <param name="errors">The errors; at least one.</param>
    public static implicit operator LayerResponse<TResult>( List<Error> errors ) => Failure( errors );

    /// <summary>Wraps an exception as a failed response with <see cref="Error.Unknown"/>.</summary>
    /// <param name="exception">The exception.</param>
    public static implicit operator LayerResponse<TResult>( Exception exception ) => Failure( Error.Unknown( exception ) );

    /// <summary>Gets the first error, or <see cref="Error.None"/> on success.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator Error( LayerResponse<TResult> response ) => response.Errors.FirstOrDefault() ?? Error.None;

    /// <summary>Gets the errors.</summary>
    /// <param name="response">The response.</param>
    public static implicit operator List<Error>( LayerResponse<TResult> response ) => response.Errors;
}
