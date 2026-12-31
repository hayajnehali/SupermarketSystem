using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Operations.Maintenance.MaintainableAssets;

/// <summary>
/// أنواع الأصول القابلة للصيانة في الفروع.
/// </summary>
public enum MaintainableAssetType : byte { PosDevice = 1, Printer = 2, Scale = 3, NetworkDevice = 4, Refrigerator = 5, Other = 6 }
/// <summary>
/// حالات الأصل المسجل للصيانة.
/// </summary>
public enum MaintainableAssetStatus : byte { Active = 1, OutOfService = 2, Retired = 3 }

/// <summary>
/// جذر سجل أصل صيانة مركزي مع حالة تفعيله وموقعه في الفرع.
/// </summary>
public sealed class MaintainableAsset : AggregateRoot
{
    private MaintainableAsset() { }
    public Guid BranchId { get; private set; }
    public string AssetCode { get; private set; } = string.Empty;
    public MaintainableAssetType Type { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string LocationDescription { get; private set; } = string.Empty;
    public MaintainableAssetStatus Status { get; private set; }
    public DateTime RegisteredAtUtc { get; private set; }
    public static MaintainableAsset Register(Guid branchId, string code, MaintainableAssetType type, string name, string location, DateTime atUtc)
    { if (branchId == Guid.Empty) throw new ArgumentException("Branch identity is required.", nameof(branchId)); EnsureRequiredText(code, 50, nameof(code)); EnsureRequiredText(name, 150, nameof(name)); EnsureRequiredText(location, 300, nameof(location)); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); EnsureUtc(atUtc); return new() { BranchId = branchId, AssetCode = code, Type = type, Name = name, LocationDescription = location, RegisteredAtUtc = atUtc, Status = MaintainableAssetStatus.Active }; }
    public void SetOutOfService() { if (Status != MaintainableAssetStatus.Active) throw new InvalidOperationException("Only an active asset can be taken out of service."); Status = MaintainableAssetStatus.OutOfService; }
    public void Retire() { if (Status == MaintainableAssetStatus.Retired) throw new InvalidOperationException("Asset is already retired."); Status = MaintainableAssetStatus.Retired; }
    private static void EnsureRequiredText(string s, int max, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
}
