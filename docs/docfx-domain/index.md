# ZhEaIsNsAaBn.Domain

Entity contracts for .NET: base, audit, soft-delete and status interfaces with value-type keys, plus role attributes for entities that do not implement the interfaces. Contracts and attributes only - zero dependencies, no EF Core, no ASP.NET Core.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.Domain
```

Targets .NET 8 and .NET 10. Depends on nothing but .NET itself.

## Quick start

```csharp
public sealed class Claim
    : IBaseEntity, IBaseTransactionEntity, IDeletableEntity, IStatusEntity
{
    public int Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    // audit, soft-delete and status members...
}
```

An entity that cannot implement the interfaces marks the same roles with attributes (`[SoftDeleteFlag]`, `[CreatedDate]`, `[SeedIgnore]`, ...), so tooling discovers them by reflection instead of guessing column names.

See [Getting started](getting-started.md) for the contract catalog, the attribute roles, and what this package deliberately does not ship.
