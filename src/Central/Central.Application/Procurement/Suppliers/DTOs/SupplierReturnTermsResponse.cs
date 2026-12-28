using Central.Domain.Procurement.Enums;
using Central.Domain.Procurement.Suppliers;

namespace Central.Application.Procurement.Suppliers.DTOs;

/// <summary>One recorded version of the return terms.</summary>
public sealed record SupplierReturnTermsResponse(
    Guid Id,
    int Version,
    IReadOnlyList<SupplierReturnReason> AcceptedReasons,
    int? ReturnWindowDays,
    string? GoodsConditionRequirements,
    string? PackagingRequirements,
    string? ExpiryRequirements,
    SupplierReturnTransportCostResponsibility? TransportCostResponsibility,
    SupplierReturnCompensationMethod? CompensationMethod,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    DateTime RecordedAtUtc,
    Guid RecordedByUserId);
