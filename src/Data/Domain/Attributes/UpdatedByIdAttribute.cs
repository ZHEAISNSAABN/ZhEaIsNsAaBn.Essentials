namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds the key of the user who last updated the row (the role of <see cref="IBaseTransactionEntity{TId}.UpdatedById"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class UpdatedByIdAttribute : Attribute;
