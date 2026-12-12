namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds the name of the user who soft-deleted the row (the role of <see cref="IDeletableEntity{TId}.DeletedByUser"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class DeletedByUserAttribute : Attribute;
