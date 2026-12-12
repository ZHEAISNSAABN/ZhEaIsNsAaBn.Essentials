namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds the name of the user who last updated the row (the role of <see cref="IBaseTransactionEntity{TId}.UpdatedByUser"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class UpdatedByUserAttribute : Attribute;
