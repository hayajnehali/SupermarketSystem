namespace Branch.Infrastructure.Pos.Fulfillment.Persistence;

/// <summary>
/// يسجّل نسخة مهمة التجهيز المعيّنة للفرع مع نوع المهمة وحالتها.
/// </summary>
public sealed class BranchFulfillmentTaskProjection
{
    private BranchFulfillmentTaskProjection()
    {
    }

    public Guid FulfillmentTaskId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid BranchId { get; private set; }
    public byte TaskType { get; private set; }
    public byte TaskStatus { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
}

/// <summary>
/// يسجّل استثناء تجهيز محلياً بانتظار قرار المراجعة المركزي.
/// </summary>
public sealed class BranchFulfillmentExceptionProjection
{
    private BranchFulfillmentExceptionProjection()
    {
    }

    public Guid FulfillmentExceptionId { get; private set; }
    public Guid FulfillmentTaskId { get; private set; }
    public Guid OrderLineId { get; private set; }
    public byte ExceptionType { get; private set; }
    public decimal AffectedQuantity { get; private set; }
    public Guid ReportedByEmployeeId { get; private set; }
    public DateTime ReportedAtUtc { get; private set; }
    public string? Description { get; private set; }
    public byte ExceptionStatus { get; private set; }
}

/// <summary>
/// يسجّل إسناد مهمة توصيل إلى مندوب مع منسّق الوردية وحالة الإسناد.
/// </summary>
public sealed class BranchDeliveryAssignmentProjection
{
    private BranchDeliveryAssignmentProjection()
    {
    }

    public Guid DeliveryAssignmentId { get; private set; }
    public Guid FulfillmentTaskId { get; private set; }
    public Guid DeliveryShiftCoordinatorId { get; private set; }
    public Guid DeliveryEmployeeId { get; private set; }
    public Guid AssignedByCoordinatorId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public byte AssignmentStatus { get; private set; }
}

/// <summary>
/// يسجّل تسليم طلب الاستلام للعميل بعد التحقق من هويته.
/// </summary>
public sealed class BranchPickupHandoverProjection
{
    private BranchPickupHandoverProjection()
    {
    }

    public Guid PickupHandoverId { get; private set; }
    public Guid FulfillmentTaskId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid HandedOverByEmployeeId { get; private set; }
    public bool CustomerIdentityVerified { get; private set; }
    public byte VerificationMethod { get; private set; }
    public DateTime HandedOverAtUtc { get; private set; }
    public byte HandoverStatus { get; private set; }
    public string? Notes { get; private set; }
}
