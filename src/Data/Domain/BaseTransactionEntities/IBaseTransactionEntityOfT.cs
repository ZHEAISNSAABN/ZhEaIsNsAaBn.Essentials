#region Usings
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ZhEaIsNsAaBn.Domain;

/// <summary>Audit fields: who created and who last updated the row.</summary>
/// <typeparam name="TId">The user key type. Must be a value type.</typeparam>
/// <remarks>Implement it together with <see cref="IBaseEntity{TId}"/>; it doesn't include the key or timestamps.</remarks>
public interface IBaseTransactionEntity< TId >
    where TId : struct, IEquatable<TId>
{
    /// <summary>Key of the user who created the row. Always set.</summary>
    [ Column( Order = 101 ) ]
    TId CreatedById { get; set; }

    /// <summary>Name of the user who created the row. Always set.</summary>
    [ Column( Order = 102 ) ]
    string CreatedByUser { get; set; }

    /// <summary>Name of the user who last updated the row; <see langword="null"/> until the first update.</summary>
    [ Column( Order = 106 ) ]
    string? UpdatedByUser { get; set; }

    /// <summary>Key of the user who last updated the row; <see langword="null"/> until the first update.</summary>
    [ Column( Order = 107 ) ]
    TId? UpdatedById { get; set; }
}
