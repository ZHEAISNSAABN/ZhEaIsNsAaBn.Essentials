#region Usings
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ZhEaIsNsAaBn.Domain;

/// <summary>
/// Creation and update timestamps, stamped on save by the application's auditing infrastructure (for example an EF Core interceptor). This package ships the contract only; it contains no persistence code.
/// </summary>
/// <remarks>Don't implement it on its own: implement <see cref="IBaseEntity{TId}"/>, which includes it.</remarks>
public interface IBaseTrackableEntity
{
    /// <summary>When the row was created.</summary>
    [ Column( Order = 100 ) ]
    DateTime CreatedDate { get; set; }

    /// <summary>When the row was last updated; <see langword="null"/> until the first update.</summary>
    [ Column( Order = 105 ) ]
    DateTime? UpdatedDate { get; set; }
}
