namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds the name of the user who created the row (the role of <see cref="IBaseTransactionEntity{TId}.CreatedByUser"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class CreatedByUserAttribute : Attribute;
