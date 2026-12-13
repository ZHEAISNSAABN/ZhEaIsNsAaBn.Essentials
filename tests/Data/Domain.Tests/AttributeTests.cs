using System.Reflection;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.Domain.Tests;

/// <summary>Role attributes: discovery by reflection, usage rules, inheritance.</summary>
[ TestFixture ]
public sealed class AttributeTests
{
    [ Test ]
    public void LegacyEntity_RolesAreDiscoverableByAttribute()
    {
        Assert.That( RoleProperty<SoftDeleteFlagAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.Removed ) ) );
        Assert.That( RoleProperty<CreatedDateAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.InsertedAt ) ) );
        Assert.That( RoleProperty<UpdatedDateAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.ModifiedAt ) ) );
        Assert.That( RoleProperty<CreatedByIdAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.InsertedBy ) ) );
        Assert.That( RoleProperty<CreatedByUserAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.InsertedByName ) ) );
        Assert.That( RoleProperty<UpdatedByIdAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.ModifiedBy ) ) );
        Assert.That( RoleProperty<UpdatedByUserAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.ModifiedByName ) ) );
        Assert.That( RoleProperty<DeletedDateAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.RemovedAt ) ) );
        Assert.That( RoleProperty<DeletedByIdAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.RemovedBy ) ) );
        Assert.That( RoleProperty<DeletedByUserAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.RemovedByName ) ) );
        Assert.That( RoleProperty<SeedIgnoreAttribute>( typeof( LegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.LocalNote ) ) );
    }


    [ Test ]
    public void RoleAttributes_AreInheritedByDerivedEntities()
    {
        Assert.That( RoleProperty<SoftDeleteFlagAttribute>( typeof( DerivedLegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.Removed ) ) );
        Assert.That( RoleProperty<SeedIgnoreAttribute>( typeof( DerivedLegacyClaim ) ),
                     Is.EqualTo( nameof( LegacyClaim.LocalNote ) ) );
    }


    [ Test ]
    public void RoleAttributes_TargetPropertiesOnly_SingleUse_Inherited()
    {
        Type[] attributes =
        [
            typeof( SoftDeleteFlagAttribute ), typeof( CreatedDateAttribute ),
            typeof( UpdatedDateAttribute ),    typeof( CreatedByIdAttribute ),
            typeof( CreatedByUserAttribute ),  typeof( UpdatedByIdAttribute ),
            typeof( UpdatedByUserAttribute ),  typeof( DeletedDateAttribute ),
            typeof( DeletedByIdAttribute ),    typeof( DeletedByUserAttribute ),
            typeof( SeedIgnoreAttribute ),
        ];

        foreach ( var attribute in attributes )
        {
            var usage = attribute.GetCustomAttribute<AttributeUsageAttribute>();

            Assert.That( usage, Is.Not.Null, attribute.Name );
            Assert.That( usage!.ValidOn, Is.EqualTo( AttributeTargets.Property ), attribute.Name );
            Assert.That( usage.AllowMultiple, Is.False, attribute.Name );
            Assert.That( usage.Inherited, Is.True, attribute.Name );
            Assert.That( attribute.IsSealed, Is.True, attribute.Name );
            Assert.That( Activator.CreateInstance( attribute ), Is.InstanceOf<Attribute>(),
                         attribute.Name );
        }
    }


    [ Test ]
    public void ContractEntity_NeedsNoRoleAttributes()
    {
        var marked = typeof( Claim ).GetProperties()
                                    .Where( p => p.GetCustomAttributes()
                                                  .Any( a => string.Equals(
                                                             a.GetType().Namespace,
                                                             typeof( SoftDeleteFlagAttribute )
                                                                 .Namespace,
                                                             StringComparison.Ordinal ) ) );

        Assert.That( marked, Is.Empty );
    }


    private static string? RoleProperty<TAttribute>( Type entity )
        where TAttribute : Attribute =>
        entity.GetProperties()
              .SingleOrDefault( p => Attribute.IsDefined( p, typeof( TAttribute ), inherit: true ) )
              ?.Name;
}
