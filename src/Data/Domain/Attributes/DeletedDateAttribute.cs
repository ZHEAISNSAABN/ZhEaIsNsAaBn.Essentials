namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds when the row was soft-deleted (the role of <see cref="IDeletableEntity{TId}.DeletedDate"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class DeletedDateAttribute : Attribute;
