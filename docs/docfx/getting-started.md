# Getting started

LayerResponse is a result pattern for .NET: fallible methods return `LayerResponse` or `LayerResponse<T>` instead of throwing exceptions for expected failures.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.LayerResponse
```

## Return a result

```csharp
using ZhEaIsNsAaBn.Utilities;

LayerResponse<Order> GetOrder( int id )
{
    var order = _orders.Find( id );
    return order is null ? CommonErrors.NotFound : order;
}
```

`return order;` converts to success, `return CommonErrors.NotFound;` converts to failure. Read the value safely:

```csharp
if ( GetOrder( 42 ).TryGetResult( out var found ) )
{
    Console.WriteLine( found.Id );
}
```

There is no implicit conversion from a response to its value, so a failure never silently becomes `default`. `0` and `false` are real answers, not empty results.

## Create your own errors

```csharp
var error = new Error( "OrderAlreadyShipped", "Order {OrderId} has already shipped." )
{
    Arguments = new Dictionary<string, object?> { [ "OrderId" ] = 42 }
};
return LayerResponse.Failure( error );
```

Clients branch on `error.Code`. `error.Message` is English developer text and the last fallback; user text comes from localization.
