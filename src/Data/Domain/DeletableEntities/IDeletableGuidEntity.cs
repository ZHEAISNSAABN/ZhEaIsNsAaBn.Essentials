namespace ZhEaIsNsAaBn.Domain;

/// <summary>Soft-delete fields with a <see cref="Guid"/> user key.</summary>
public interface IDeletableGuidEntity : IDeletableEntity<Guid>;
