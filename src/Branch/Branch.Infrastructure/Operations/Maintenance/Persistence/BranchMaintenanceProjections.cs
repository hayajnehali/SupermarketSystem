namespace Branch.Infrastructure.Operations.Maintenance.Persistence;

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

/// <summary>
/// يسجّل طلب الصيانة المنشأ في الفرع مع الأصل المرجعي والوصف والأولوية والحالة.
/// </summary>
public sealed class BranchMaintenanceRequestProjection
{
    private BranchMaintenanceRequestProjection()
    {
    }

    public Guid MaintenanceRequestId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public Guid BranchId { get; private set; }
    public Guid? MaintainableAssetId { get; private set; }
    public string AssetDescription { get; private set; } = string.Empty;
    public string LocationDescription { get; private set; } = string.Empty;
    public string FaultDescription { get; private set; } = string.Empty;
    public byte Urgency { get; private set; }
    public byte RequestStatus { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
}

/// <summary>
/// يسجّل بيانات وصف مستند الصيانة المحفوظ في التخزين المحمي مع البصمة والجهة الرافعة.
/// </summary>
public sealed class BranchMaintenanceDocumentProjection
{
    private BranchMaintenanceDocumentProjection()
    {
    }

    public Guid MaintenanceDocumentId { get; private set; }
    public Guid MaintenanceRequestId { get; private set; }
    public byte DocumentType { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public Guid UploadedByUserId { get; private set; }
    public DateTime UploadedAtUtc { get; private set; }
    public byte[] DocumentHash { get; private set; } = [];
}
