using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.Domain.Tests;

/// <summary>The contract shapes consumers compile and reflect against.</summary>
[ TestFixture ]
public sealed class ContractTests
{
    [ Test ]
    public void IntEntity_ImplementsEveryContract_WithNullableStampsUnset()
    {
        var claim = new Claim { Id = 7 };

        AssertIntContracts( claim, claim, claim, claim, claim );

    }


    [ Test ]
    public void GuidEntity_ImplementsEveryContract_WithGuidKeys()
    {
        var id     = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var claim = new GuidClaim { Id = id, CreatedById = userId };

        AssertGuidContracts( claim, claim, claim, claim, id, userId );
    }


    [ Test ]
    public void GenericContracts_ConstrainKeysToValueTypes()
    {
        Assert.That( typeof( IBaseEntity<> ).GetGenericArguments()[ 0 ]
                                          .GetGenericParameterConstraints(),
                     Has.Member( typeof( IEquatable<> ).MakeGenericType(
                                     typeof( IBaseEntity<> ).GetGenericArguments()[ 0 ] ) ) );
        Assert.That( typeof( IBaseEntity<> ).GetGenericArguments()[ 0 ].GenericParameterAttributes
                         .HasFlag( GenericParameterAttributes.NotNullableValueTypeConstraint ),
                     Is.True );
        Assert.That( typeof( IBaseEntity ).GetInterfaces(), Has.Member( typeof( IBaseEntity<int> ) ) );
        Assert.That( typeof( IBaseGuidEntity ).GetInterfaces(),
                     Has.Member( typeof( IBaseEntity<Guid> ) ) );
        Assert.That( typeof( IBaseEntity<int> ).GetInterfaces(),
                     Has.Member( typeof( IBaseTrackableEntity ) ) );
    }


    [ Test ]
    public void ContractProperties_CarryColumnOrder_ForPersistenceMapping()
    {
        Assert.That( ColumnOrder( typeof( IBaseEntity<int> ), nameof( IBaseEntity<int>.Id ) ),
                     Is.EqualTo( 1 ) );
        Assert.That( ColumnOrder( typeof( IBaseTrackableEntity ),
                                  nameof( IBaseTrackableEntity.CreatedDate ) ),
                     Is.EqualTo( 100 ) );
        Assert.That( ColumnOrder( typeof( IBaseTransactionEntity<int> ),
                                  nameof( IBaseTransactionEntity<int>.CreatedById ) ),
                     Is.EqualTo( 101 ) );
        Assert.That( ColumnOrder( typeof( IDeletableEntity<int> ),
                                  nameof( IDeletableEntity<int>.IsDeleted ) ),
                     Is.EqualTo( 110 ) );
        Assert.That( ColumnOrder( typeof( IDeletableEntity<int> ),
                                  nameof( IDeletableEntity<int>.DeletedByUser ) ),
                     Is.EqualTo( 113 ) );
    }


    [ Test ]
    public void Entity_RoundTripsThroughJson_WithoutContractSurprises()
    {
        var claim = new Claim
        {
            Id          = 3,
            CreatedDate = new DateTime( 2026, 12, 12, 10, 0, 0, DateTimeKind.Utc ),
            IsDeleted   = true,
            DeletedDate = new DateTime( 2026, 12, 12, 11, 0, 0, DateTimeKind.Utc ),
            StatusId    = 2,
        };

        var json  = JsonSerializer.Serialize( claim );
        var again = JsonSerializer.Deserialize<Claim>( json );

        Assert.That( again, Is.Not.Null );
        Assert.That( again!.Id, Is.EqualTo( 3 ) );
        Assert.That( again.IsDeleted, Is.True );
        Assert.That( again.DeletedDate, Is.EqualTo( claim.DeletedDate ) );
        Assert.That( again.StatusId, Is.EqualTo( 2 ) );
        Assert.That( again.UpdatedDate, Is.Null );
    }


    [ SuppressMessage( "Performance", "CA1859:Use concrete types when possible for improved performance",
                       Justification = "The test proves the contract surface through the interfaces; concrete types would prove nothing." ) ]
    private static void AssertIntContracts( IBaseEntity            entity,
                                            IBaseTransactionEntity audit,
                                            IDeletableEntity       deletable,
                                            IStatusEntity          status,
                                            IBaseTrackableEntity   trackable )
    {

        Assert.That( entity.Id, Is.EqualTo( 7 ) );
        Assert.That( trackable.UpdatedDate, Is.Null );
        Assert.That( audit.CreatedByUser, Is.EqualTo( "" ) );
        Assert.That( audit.UpdatedById, Is.Null );
        Assert.That( audit.UpdatedByUser, Is.Null );
        Assert.That( deletable.IsDeleted, Is.False );
        Assert.That( deletable.DeletedDate, Is.Null );
        Assert.That( deletable.DeletedById, Is.Null );
        Assert.That( deletable.DeletedByUser, Is.Null );
        Assert.That( status.StatusId, Is.Null );
        Assert.That( status.StatusDate, Is.Null );
        Assert.That( status.StatusReasonCode, Is.Null );
        Assert.That( status.OtherStatusReason, Is.Null );
        Assert.That( status.StatusUser, Is.Null );
    }


    [ SuppressMessage( "Performance", "CA1859:Use concrete types when possible for improved performance",
                       Justification = "The test proves the contract surface through the interfaces; concrete types would prove nothing." ) ]
    private static void AssertGuidContracts( IBaseGuidEntity            entity,
                                             IBaseTransactionGuidEntity audit,
                                             IDeletableGuidEntity       deletable,
                                             IStatusGuidEntity          status,
                                             Guid                       id,
                                             Guid                       userId )
    {

        Assert.That( entity.Id, Is.EqualTo( id ) );
        Assert.That( audit.CreatedById, Is.EqualTo( userId ) );
        Assert.That( deletable.DeletedById, Is.Null );
        Assert.That( status.StatusId, Is.Null );
    }


    private static int ColumnOrder( Type contract, string property ) =>
        contract.GetProperty( property )!
                .GetCustomAttribute<ColumnAttribute>()!.Order;
}
