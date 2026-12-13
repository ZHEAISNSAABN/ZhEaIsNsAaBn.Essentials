namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds the key of the user who created the row (the role of <see cref="IBaseTransactionEntity{TId}.CreatedById"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class CreatedByIdAttribute : Attribute;
