# ZhEaIsNsAaBn.LayerResponse

Result pattern for .NET: return success or coded, localizable errors for expected failures instead of throwing
exceptions. `LayerResponse` / `LayerResponse<T>` carry either a value or `Error` records clients branch on by
`Code`. Built-in `CommonErrors` texts ship in English, Arabic, German, Spanish, French and Portuguese. No
dependencies but .NET itself; trim/AOT-friendly.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.LayerResponse
```

Targets `net8.0` and `net10.0`.

## Quick start

```csharp
using ZhEaIsNsAaBn.Utilities;

LayerResponse<Order> GetOrder( int id )
{
    var order = _orders.Find( id );
    return order is null ? CommonErrors.NotFound : order;
}

if ( GetOrder( 42 ).TryGetResult( out var found ) )
{
    Console.WriteLine( found.Id );
}
```

## What to read next

- [Getting started](getting-started.md) - return results, read values safely, create errors
- [ASP.NET Core edge](aspnetcore.md) - map error codes to HTTP status codes
- [Localization](localization.md) - built-in languages, `.resx` sources, placeholders
- [JSON and cancellation](json-and-cancellation.md) - wire contract and cancellation rules
- [Migration](migration.md) - from exceptions, ErrorOr, FluentResults and OneOf
- [FAQ](faq.md) - common questions
- [API reference](api/ZhEaIsNsAaBn.LayerResponse/toc.yml) - every public type, generated from the XML docs
- [Guides](guides/) - the agreed decisions and the style guide this repo is built under
- [Changelog](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/blob/Dev/src/Core/LayerResponse/CHANGELOG.md)
- [NuGet](https://www.nuget.org/packages/ZhEaIsNsAaBn.LayerResponse)
- [Source](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/tree/Dev/src/Core/LayerResponse)

## JSON

`Severity` serializes as a plain string - `"Severity":"High"`, not an object.
`Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`.
`Exception` and `AdditionalData` on an `Error` are never serialized; they are logs only.

## Branches and versions

This page shows the **Prod** API docs. Other branches:
[Dev](https://hassanragai.dev/Documentations/Essentials/LayerResponse/dev/) |
[UAT](https://hassanragai.dev/Documentations/Essentials/LayerResponse/uat/) |
[Prod](https://hassanragai.dev/Documentations/Essentials/LayerResponse/prod/) |
[all versions](https://hassanragai.dev/Documentations/versions/).
