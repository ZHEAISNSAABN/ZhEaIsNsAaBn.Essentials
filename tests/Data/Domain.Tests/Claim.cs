namespace ZhEaIsNsAaBn.Domain.Tests;

/// <summary>An entity implementing every contract with <see cref="int"/> keys.</summary>
public sealed class Claim : IBaseEntity, IBaseTransactionEntity, IDeletableEntity, IStatusEntity
{
    public int       Id                { get; set; }
    public DateTime  CreatedDate       { get; set; }
    public DateTime? UpdatedDate       { get; set; }
    public int       CreatedById       { get; set; }
    public string    CreatedByUser     { get; set; } = "";
    public string?   UpdatedByUser     { get; set; }
    public int?      UpdatedById       { get; set; }
    public bool      IsDeleted         { get; set; }
    public DateTime? DeletedDate       { get; set; }
    public int?      DeletedById       { get; set; }
    public string?   DeletedByUser     { get; set; }
    public int?      StatusId          { get; set; }
    public DateTime? StatusDate        { get; set; }
    public string?   StatusReasonCode  { get; set; }
    public string?   OtherStatusReason { get; set; }
    public string?   StatusUser        { get; set; }
}
