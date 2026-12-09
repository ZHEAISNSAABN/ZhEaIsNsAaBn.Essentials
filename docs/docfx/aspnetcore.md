# ASP.NET Core edge

Keep services framework-free: they return `LayerResponse<T>`. The HTTP edge maps codes to status codes and fills `LocalizedMessage` in the request language.

```csharp
app.MapGet( "/orders/{id:int}", ( int id, OrderService service ) =>
{
    var response = service.GetOrder( id );
    if ( response.TryGetResult( out var order ) ) { return Results.Ok( order ); }


    var error = response.Errors[ 0 ];
    var status = error.Code switch
    {
        "ValidationFailed" => StatusCodes.Status400BadRequest,
        "Unauthorized"     => StatusCodes.Status401Unauthorized,
        "Forbidden"        => StatusCodes.Status403Forbidden,
        "NotFound"         => StatusCodes.Status404NotFound,
        "Conflict"         => StatusCodes.Status409Conflict,
        "Unavailable"      => StatusCodes.Status503ServiceUnavailable,
        _                  => StatusCodes.Status500InternalServerError
    };
    return Results.Problem( title: error.Code, statusCode: status );
} );
```

Suggested mapping for the built-in catalog: `ValidationFailed` 400, `Unauthorized` 401, `Forbidden` 403, `NotFound` 404, `Conflict` 409, `Unavailable` 503, `Undocumented`/`Unknown` 500. Cancellation usually ends the request without a response body. The planned `ZhEaIsNsAaBn.AspNetCore.APIResponses` companion will provide this mapping plus `AddErrorLocalization()`.
