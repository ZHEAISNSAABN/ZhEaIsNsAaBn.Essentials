namespace ZhEaIsNsAaBn.Domain;

/// <summary>Status fields with an <see cref="int"/> status key.</summary>
public interface IStatusEntity : IStatusEntity<int>;

/// <summary>Status fields: the current status, when and why it was set, and by whom.</summary>
/// <typeparam name="TId">The status key type. Must be a value type.</typeparam>
public interface IStatusEntity< TId >
    where TId : struct, IEquatable<TId>
{
    /// <summary>Key of the current status; <see langword="null"/> if none is set.</summary>
    TId? StatusId { get; set; }

    /// <summary>When the status was set.</summary>
    DateTime? StatusDate { get; set; }

    /// <summary>Code of the reason for the status.</summary>
    string? StatusReasonCode { get; set; }

    /// <summary>Free-text reason when no reason code fits.</summary>
    string? OtherStatusReason { get; set; }

    /// <summary>Name of the user who set the status.</summary>
    string? StatusUser { get; set; }
}
