# ZhEaIsNsAaBn.LayerResponse

The result type for any .NET app - `LayerResponse` / `LayerResponse<T>` with coded, localizable
`Error` records. Every fallible call returns one: never a bare value, never `null`, never an
exception for an expected failure. No dependencies but .NET itself.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.LayerResponse --version 0.9.0
```

Targets `net8.0` and `net10.0`.

## Quick start

```csharp
using ZhEaIsNsAaBn.Utilities;

LayerResponse<Order> GetOrder(int id)
{
    if (id <= 0)
        return LayerResponse<Order>.Failure(CommonErrors.NotFound("order"));

    return LayerResponse<Order>.Success(new Order(id));
}

var result = GetOrder(42);
if (result.IsSuccess)
    Console.WriteLine(result.Result!.Id);
```

## What to read next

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
[Dev](https://hassanragai.dev/Documentations/LayerResponse/dev/) |
[UAT](https://hassanragai.dev/Documentations/LayerResponse/uat/) |
[Prod](https://hassanragai.dev/Documentations/LayerResponse/prod/) |
[all versions](https://hassanragai.dev/Documentations/versions/).
