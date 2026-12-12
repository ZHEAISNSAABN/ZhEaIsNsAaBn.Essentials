#region Usings
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ZhEaIsNsAaBn.Domain;

/// <summary>Soft-delete fields with an <see cref="int"/> user key.</summary>
public interface IDeletableEntity : IDeletableEntity<int>;

/// <summary>Soft-delete fields: the row is marked deleted instead of removed.</summary>
/// <typeparam name="TId">The user key type. Must be a value type.</typeparam>
public interface IDeletableEntity< TId >
    where TId : struct, IEquatable<TId>
{
    /// <summary>Whether the row is deleted.</summary>
    [ Column( Order = 110 ) ]
    bool IsDeleted { get; set; }

    /// <summary>When the row was deleted; <see langword="null"/> if it isn't.</summary>
    [ Column( Order = 111 ) ]
    DateTime? DeletedDate { get; set; }

    /// <summary>Key of the user who deleted the row; <see langword="null"/> if it isn't deleted.</summary>
    [ Column( Order = 112 ) ]
    TId? DeletedById { get; set; }

    /// <summary>Name of the user who deleted the row; <see langword="null"/> if it isn't deleted.</summary>
    [ Column( Order = 113 ) ]
    string? DeletedByUser { get; set; }
}
