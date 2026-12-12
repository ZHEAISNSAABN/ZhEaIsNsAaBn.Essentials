namespace ZhEaIsNsAaBn.Domain;

/// <summary>Excludes the property from seed data: never exported, never compared, never written by the seeder.</summary>
[ AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true ) ]
public sealed class SeedIgnoreAttribute : Attribute;
