using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pricing.Enums;

/// <summary>
/// النتيجة المحلية لصرف قسيمة ترويج أو عكسها.
/// </summary>
public enum RedemptionStatus : byte { Applied = 1, Reversed = 2, Rejected = 3 }
