namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds when the row was created (the role of <see cref="IBaseTrackableEntity.CreatedDate"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class CreatedDateAttribute : Attribute;
