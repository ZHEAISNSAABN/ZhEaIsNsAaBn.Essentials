namespace ZhEaIsNsAaBn.Domain;

/// <summary>Marks the property that holds when the row was last updated (the role of <see cref="IBaseTrackableEntity.UpdatedDate"/>).</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class UpdatedDateAttribute : Attribute;
