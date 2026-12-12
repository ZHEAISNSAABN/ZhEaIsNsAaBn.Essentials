# Getting started

## The contracts

| Contract | Shape |
|---|---|
| `IBaseEntity` / `IBaseGuidEntity` / `IBaseEntity<TId>` | Value-type key (`Id`) plus `IBaseTrackableEntity` timestamps (`CreatedDate`, nullable `UpdatedDate`) |
| `IBaseTransactionEntity` / `IBaseTransactionGuidEntity` / `IBaseTransactionEntity<TId>` | Audit: `CreatedById` + `CreatedByUser` (always set), nullable `UpdatedById` + `UpdatedByUser` |
| `IDeletableEntity` / `IDeletableGuidEntity` / `IDeletableEntity<TId>` | Soft delete: `IsDeleted`, nullable `DeletedDate` / `DeletedById` / `DeletedByUser` |
| `IStatusEntity` / `IStatusGuidEntity` / `IStatusEntity<TId>` | Status: nullable `StatusId`, `StatusDate`, `StatusReasonCode`, `OtherStatusReason`, `StatusUser` |

Keys are value types (`struct, IEquatable<TId>`): `int` and `Guid` shortcuts ship beside the generic form. Combine contracts freely - a typical entity implements base + transaction + deletable + status. Contract properties carry `[Column(Order = ...)]` so persistence mapping keeps audit columns in a stable order (key first, audit block last).

## Role attributes

For entities that cannot implement the interfaces - generated types, legacy shapes - the same roles are attributes on properties:

| Attribute | Role |
|---|---|
| `[SoftDeleteFlag]` | The `bool` soft-delete flag (`true` means deleted) |
| `[CreatedDate]` / `[UpdatedDate]` | Creation / last-update timestamps |
| `[CreatedById]` / `[CreatedByUser]` | Who created the row (key / name) |
| `[UpdatedById]` / `[UpdatedByUser]` | Who last updated the row (key / name) |
| `[DeletedDate]` / `[DeletedById]` / `[DeletedByUser]` | When and by whom the row was soft-deleted |
| `[SeedIgnore]` | Excluded from seed data: never exported, compared, or written by a seeder |

Attributes target properties only, single use, inherited - a derived entity keeps its base type's role marks. Query catalogs, seeders and auditing tools read the interface first and the attribute second; explicit configuration in the consuming tool overrides both. Nothing here guesses column names.

## What this package is not

No persistence code ships in this package: no EF Core configuration, no auditing interceptor stamping `CreatedDate`, no soft-delete query filter, no seeder. Those belong to the consuming infrastructure (an EF Core companion is a possible future split). The contracts and attributes are the shared vocabulary those tools read - which is why the package depends on nothing but .NET and can be referenced from any layer.
