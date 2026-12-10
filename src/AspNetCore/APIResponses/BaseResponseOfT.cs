namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary><see cref="BaseResponse"/> with a <see cref="Data"/> payload.</summary>
/// <typeparam name="T">The payload type.</typeparam>
public class BaseResponse< T > : BaseResponse
{
    /// <summary>The payload.</summary>
    public T? Data { get; set; }


    /// <summary>A 400 response with <paramref name="errors"/>.</summary>
    /// <param name="errors">The errors.</param>
    /// <returns>The response.</returns>
    public static new BaseResponse<T> BadRequest( IReadOnlyList<Error> errors ) => new() { Status = (int) HttpStatusCode.BadRequest, Errors = [ ..errors ] };

    /// <summary>A 400 response with <paramref name="errors"/> and a payload.</summary>
    /// <param name="data">The payload.</param>
    /// <param name="errors">The errors.</param>
    /// <returns>The response.</returns>
    public static BaseResponse<T> BadRequest( T data, IReadOnlyList<Error> errors ) => new() { Status = (int) HttpStatusCode.BadRequest, Errors = [ ..errors ], Data = data };

    /// <summary>
    /// A 400 response carrying the validation <paramref name="errors"/>, or 200 when there are none. Validation failures are
    /// ordinary errors: code = the field name (or <c>ValidationFailed</c>), category <c>Validation</c>.
    /// </summary>
    /// <param name="errors">The validation errors; <see cref="Error.None"/> entries are ignored.</param>
    /// <returns>The response.</returns>
    public static new BaseResponse<T> FromValidation( IEnumerable<Error>? errors )
    {
        var real = errors?.Where( e => e is not null && e != Error.None ).ToList() ?? [];

        return real.Count > 0
                   ? new BaseResponse<T> { Status = (int) HttpStatusCode.BadRequest, Errors = real }
                   : new BaseResponse<T> { Status = (int) HttpStatusCode.OK };
    }

    /// <summary>A 200 response with <paramref name="data"/>.</summary>
    /// <param name="data">The payload.</param>
    /// <returns>The response.</returns>
    public static BaseResponse<T> Ok( T data ) => new() { Status = (int) HttpStatusCode.OK, Data = data };

    /// <summary>
    /// 200 with the result on success (also when the result is <c>0</c>, <see langword="false"/>, <see langword="null"/> or an empty
    /// list); on failure the errors and the result, with the status mapped from the first error (see <see cref="APIResponsesSettings"/>).
    /// </summary>
    /// <param name="response">The layer result.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static explicit operator BaseResponse<T>( LayerResponse<T> response ) => FromLayerResponse( response );

    /// <summary>Named alternate for the explicit conversion from <see cref="LayerResponse{T}"/> (CA2225).</summary>
    /// <param name="response">The layer result.</param>
    /// <returns>The response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static BaseResponse<T> FromLayerResponse( LayerResponse<T> response )
    {
        ArgumentNullException.ThrowIfNull( response );

        if ( response.IsSuccess ) { return new BaseResponse<T> { Status = (int) HttpStatusCode.OK, Data = response.Result }; }


        var failed = FromErrors<BaseResponse<T>>( response.Errors );
        failed.Data = response.Result;


        return failed;
    }

    /// <summary>A failed response with one error; status mapped from it (see <see cref="APIResponsesSettings"/>).</summary>
    /// <param name="error">The error.</param>
    public static implicit operator BaseResponse<T>( Error error ) => FromError( error );

    /// <summary>Named alternate for the implicit conversion from <see cref="Error"/> (CA2225).</summary>
    /// <param name="error">The error.</param>
    /// <returns>The response.</returns>
    public static new BaseResponse<T> FromError( Error error ) => FromErrors<BaseResponse<T>>( [ error ] );

    /// <summary>200 with the payload.</summary>
    /// <param name="result">The payload.</param>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Usage", "CA2225:Operator overloads have named alternates", Justification = "The named alternate is FromValue; CA2225 only accepts FromT/ToBaseResponse names for a generic payload." ) ]
    public static implicit operator BaseResponse<T>( T? result ) => FromValue( result );

    /// <summary>Named alternate for the implicit conversion from the payload: a 200 response carrying it.</summary>
    /// <param name="result">The payload.</param>
    /// <returns>The response.</returns>
    public static BaseResponse<T> FromValue( T? result ) => new() { Status = (int) HttpStatusCode.OK, Data = result };

    /// <summary>The payload.</summary>
    /// <param name="result">The response.</param>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Usage", "CA2225:Operator overloads have named alternates", Justification = "The named alternate is the Data property; CA2225 only accepts ToT/FromBaseResponse names for a generic payload." ) ]
    public static implicit operator T?( BaseResponse<T> result ) => result is null ? default : result.Data;
}
