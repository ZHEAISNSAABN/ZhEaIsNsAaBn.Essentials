namespace ZhEaIsNsAaBn.Domain.Tests;

/// <summary>An entity that cannot implement the interfaces: roles are marked with attributes.</summary>
public class LegacyClaim
{
    [ SoftDeleteFlag ]
    public bool Removed { get; set; }

    [ CreatedDate ]
    public DateTime InsertedAt { get; set; }

    [ UpdatedDate ]
    public DateTime? ModifiedAt { get; set; }

    [ CreatedById ]
    public int InsertedBy { get; set; }

    [ CreatedByUser ]
    public string InsertedByName { get; set; } = "";

    [ UpdatedById ]
    public int? ModifiedBy { get; set; }

    [ UpdatedByUser ]
    public string? ModifiedByName { get; set; }

    [ DeletedDate ]
    public DateTime? RemovedAt { get; set; }

    [ DeletedById ]
    public int? RemovedBy { get; set; }

    [ DeletedByUser ]
    public string? RemovedByName { get; set; }

    [ SeedIgnore ]
    public string? LocalNote { get; set; }
}
