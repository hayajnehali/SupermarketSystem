using Supermarket.BuildingBlocks.Identity;

namespace Supermarket.Infrastructure.Shared.Execution;

/// <summary>
/// فاعل ثابت للعمليات التي ينفّذها النظام نفسه دون موظف مسجّل دخوله، مثل المزامنة في الخلفية.
/// </summary>
public sealed class ServiceActor(Guid serviceId) : ICurrentActor
{
    public Guid? UserId => serviceId;
    public Guid? EmployeeId => null;
    public Guid? BranchId => null;
    public string? DeviceId => null;
    public bool IsAuthenticated => true;
}
