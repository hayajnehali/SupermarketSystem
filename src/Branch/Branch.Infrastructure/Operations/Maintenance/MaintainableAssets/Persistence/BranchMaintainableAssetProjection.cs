namespace Branch.Infrastructure.Operations.Maintenance.MaintainableAssets.Persistence;

/// <summary>
/// يسجّل المرجع المحلي للأصل القابل للصيانة في الفرع مع الكود والموقع والحالة.
/// </summary>
public sealed class BranchMaintainableAssetProjection
{
    private BranchMaintainableAssetProjection()
    {
    }

    public Guid MaintainableAssetId { get; private set; }
    public string AssetCode { get; private set; } = string.Empty;
    public Guid BranchId { get; private set; }
    public byte AssetType { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? SerialNumber { get; private set; }
    public string LocationDescription { get; private set; } = string.Empty;
    public byte AssetStatus { get; private set; }
    public DateTime RegisteredAtUtc { get; private set; }
}
