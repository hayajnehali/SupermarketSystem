using Central.Domain.Procurement.Enums;
using Central.Domain.Procurement.Suppliers;

namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>Input for the next version of the return terms; every term is optional.</summary>
public sealed record SupplierReturnTermsRequest(
    DateTime EffectiveFromUtc,
    IReadOnlyCollection<SupplierReturnReason>? AcceptedReasons = null,
    int? ReturnWindowDays = null,
    string? GoodsConditionRequirements = null,
    string? PackagingRequirements = null,
    string? ExpiryRequirements = null,
    SupplierReturnTransportCostResponsibility? TransportCostResponsibility = null,
    SupplierReturnCompensationMethod? CompensationMethod = null);
