# Changelog

## 0.9.0

First release. Contracts and attributes only, ported from `ZhEaIsNsAaBn.Libraries.V1` (`src/Data/ZhEaIsNsAaBn.Domain`); targets `net8.0` and `net10.0`, zero dependencies.

- Base entity contracts: `IBaseEntity`, `IBaseGuidEntity`, `IBaseEntity<TId>` (value-type key plus `IBaseTrackableEntity` creation/update timestamps).
- Audit contracts: `IBaseTransactionEntity`, `IBaseTransactionGuidEntity`, `IBaseTransactionEntity<TId>` (created-by / updated-by key and name).
- Soft-delete contracts: `IDeletableEntity`, `IDeletableGuidEntity`, `IDeletableEntity<TId>` (`IsDeleted` with deleted date/by stamps).
- Status contracts: `IStatusEntity`, `IStatusGuidEntity`, `IStatusEntity<TId>` (status key, date, reason code, free-text reason, user).
- Role attributes for entities that do not implement the interfaces: `[SoftDeleteFlag]`, `[CreatedDate]`, `[UpdatedDate]`, `[CreatedById]`, `[CreatedByUser]`, `[UpdatedById]`, `[UpdatedByUser]`, `[DeletedDate]`, `[DeletedById]`, `[DeletedByUser]`, and `[SeedIgnore]` for seed-data exclusion.
- Deliberately excluded: the EF Core auditing interceptor from Libraries.V1. This package stays dependency-free so consumers can reference it without EF Core; an EF companion is a possible future split.
- Version starts at 0.9.0 (Essentials family rule), not Libraries.V1's 1.0.0: no public consumer yet.
