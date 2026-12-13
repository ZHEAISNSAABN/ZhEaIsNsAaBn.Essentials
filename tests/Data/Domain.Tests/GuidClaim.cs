namespace ZhEaIsNsAaBn.Domain.Tests;

/// <summary>An entity implementing every contract with <see cref="Guid"/> keys.</summary>
public sealed class GuidClaim
    : IBaseGuidEntity, IBaseTransactionGuidEntity, IDeletableGuidEntity, IStatusGuidEntity
{
    public Guid      Id                { get; set; }
    public DateTime  CreatedDate       { get; set; }
    public DateTime? UpdatedDate       { get; set; }
    public Guid      CreatedById       { get; set; }
    public string    CreatedByUser     { get; set; } = "";
    public string?   UpdatedByUser     { get; set; }
    public Guid?     UpdatedById       { get; set; }
    public bool      IsDeleted         { get; set; }
    public DateTime? DeletedDate       { get; set; }
    public Guid?     DeletedById       { get; set; }
    public string?   DeletedByUser     { get; set; }
    public Guid?     StatusId          { get; set; }
    public DateTime? StatusDate        { get; set; }
    public string?   StatusReasonCode  { get; set; }
    public string?   OtherStatusReason { get; set; }
    public string?   StatusUser        { get; set; }
}
