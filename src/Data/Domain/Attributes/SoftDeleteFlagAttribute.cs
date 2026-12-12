namespace ZhEaIsNsAaBn.Domain;

/// <summary>
/// Marks the <see cref="bool"/> soft-delete flag of an entity that doesn't implement <see cref="IDeletableEntity{TId}"/>
/// (the role of <see cref="IDeletableEntity{TId}.IsDeleted"/>). <see langword="true"/> means deleted.
/// </summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class SoftDeleteFlagAttribute : Attribute;
