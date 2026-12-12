# ZhEaIsNsAaBn.Domain

Entity contracts for .NET: base, audit, soft-delete and status interfaces with value-type keys, plus role attributes for entities that do not implement the interfaces. Contracts and attributes only - zero dependencies, no EF Core, no ASP.NET Core - so any layer (domain, data access, query catalogs) can reference the same shapes without dragging a framework along.

## Key features

- **Base entities** - `IBaseEntity` / `IBaseGuidEntity` / `IBaseEntity<TId>`: a value-type key plus creation/update timestamps (`IBaseTrackableEntity`).
- **Audit fields** - `IBaseTransactionEntity` / `IBaseTransactionGuidEntity` / `IBaseTransactionEntity<TId>`: who created the row and who last updated it (key and name).
- **Soft delete** - `IDeletableEntity` / `IDeletableGuidEntity` / `IDeletableEntity<TId>`: `IsDeleted` with when/by-whom stamps, so a row is marked deleted instead of removed.
- **Status** - `IStatusEntity` / `IStatusGuidEntity` / `IStatusEntity<TId>`: current status key, when it was set, reason code, free-text reason, and who set it.
- **Role attributes** - `[SoftDeleteFlag]`, `[CreatedDate]`, `[UpdatedDate]`, `[CreatedById]`, `[CreatedByUser]`, `[UpdatedById]`, `[UpdatedByUser]`, `[DeletedDate]`, `[DeletedById]`, `[DeletedByUser]`, `[SeedIgnore]`: mark the same roles on entities that cannot implement the interfaces, so tooling (query catalogs, seeders, auditing) can discover them by reflection instead of guessing column names.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.Domain
```

Targets .NET 8 and .NET 10. Depends on nothing but .NET itself.

## How to use

Implement the contracts that fit the entity; combine them freely:

```csharp
public sealed class Claim
    : IBaseEntity, IBaseTransactionEntity, IDeletableEntity, IStatusEntity
{
    public int Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }

    public int CreatedById { get; set; }
    public string CreatedByUser { get; set; } = "";
    public string? UpdatedByUser { get; set; }
    public int? UpdatedById { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedDate { get; set; }
    public int? DeletedById { get; set; }
    public string? DeletedByUser { get; set; }

    public int? StatusId { get; set; }
    public DateTime? StatusDate { get; set; }
    public string? StatusReasonCode { get; set; }
    public string? OtherStatusReason { get; set; }
    public string? StatusUser { get; set; }
}
```

An entity that cannot implement the interfaces (a generated type, a legacy shape) marks the same roles with attributes instead:

```csharp
public sealed class LegacyClaim
{
    [SoftDeleteFlag]
    public bool Removed { get; set; }

    [CreatedDate]
    public DateTime InsertedAt { get; set; }

    [SeedIgnore]
    public string? LocalNote { get; set; }
}
```

## What this package is not

It ships no persistence code: no EF Core model configuration, no auditing interceptor, no query filters. Stamping `CreatedDate`/`UpdatedDate`, applying a soft-delete query filter, and excluding `[SeedIgnore]` properties from seed data are the consuming infrastructure's job - the contracts and attributes are the shared vocabulary those tools read. An EF Core companion (auditing interceptor, model conventions) is a possible future split package, not part of this one.

## Versioning

First publish is 0.9.0, like every package in the Essentials family: the contracts descend from `ZhEaIsNsAaBn.Libraries.V1`, but they have no public consumer yet, so 1.0.0 waits until they have survived real use.
