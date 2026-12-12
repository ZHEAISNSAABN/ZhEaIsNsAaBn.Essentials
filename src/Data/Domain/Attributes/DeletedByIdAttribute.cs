namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds the key of the user who soft-deleted the row (the role of <see cref="IDeletableEntity{TId}.DeletedById"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class DeletedByIdAttribute : Attribute;
