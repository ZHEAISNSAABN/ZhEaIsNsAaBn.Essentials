#region Usings
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ZhEaIsNsAaBn.Domain;

/// <summary>An entity with a value-type key and creation/update timestamps.</summary>
/// <typeparam name="TId">The key type, e.g. <see cref="int"/>, <see cref="long"/> or <see cref="Guid"/>. Must be a value type.</typeparam>
public interface IBaseEntity< TId > : IBaseTrackableEntity
    where TId : struct, IEquatable<TId>
{
    /// <summary>The primary key.</summary>
    [ Column( Order = 1 ) ]
    TId Id { get; set; }
}
