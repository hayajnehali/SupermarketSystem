using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Crm.LoyaltyPrograms;

/// <summary>
/// حالات نشر قواعد برنامج الولاء المركزي.
/// </summary>
public enum LoyaltyProgramRuleStatus : byte { Draft = 1, Approved = 2, Active = 3, Superseded = 4, Deactivated = 5 }

/// <summary>
/// جذر قواعد ولاء منشورة بإصدار ثابت وسياسة صلاحية النقاط.
/// </summary>
public sealed class LoyaltyProgramRules : AggregateRoot
{
    private LoyaltyProgramRules() { }
    public int Version { get; private set; }
    public string EarningRulePayload { get; private set; } = string.Empty;
    public string RedemptionRulePayload { get; private set; } = string.Empty;
    public int PointsValidityDays { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public LoyaltyProgramRuleStatus Status { get; private set; }
    public static LoyaltyProgramRules Create(int version, string earningJson, string redemptionJson, int validityDays, DateTime from, DateTime? to = null)
    { if (version <= 0 || validityDays <= 0) throw new ArgumentOutOfRangeException(nameof(version)); ValidatePayload(earningJson, nameof(earningJson)); ValidatePayload(redemptionJson, nameof(redemptionJson)); EnsureUtc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); return new() { Version = version, EarningRulePayload = earningJson, RedemptionRulePayload = redemptionJson, PointsValidityDays = validityDays, EffectiveFromUtc = from, EffectiveToUtc = to, Status = LoyaltyProgramRuleStatus.Draft }; }
    public void Approve() { if (Status != LoyaltyProgramRuleStatus.Draft) throw new InvalidOperationException("Only draft rules can be approved."); Status = LoyaltyProgramRuleStatus.Approved; }
    public void Activate(DateTime atUtc) { if (Status != LoyaltyProgramRuleStatus.Approved) throw new InvalidOperationException("Only approved rules can be activated."); EnsureUtc(atUtc); if (atUtc < EffectiveFromUtc || (EffectiveToUtc.HasValue && atUtc >= EffectiveToUtc)) throw new InvalidOperationException("Rules are outside their effective window."); Status = LoyaltyProgramRuleStatus.Active; }
    public void Supersede() { if (Status != LoyaltyProgramRuleStatus.Active) throw new InvalidOperationException("Only active rules can be superseded."); Status = LoyaltyProgramRuleStatus.Superseded; }
    private static void ValidatePayload(string json, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(json); if (System.Text.Encoding.UTF8.GetByteCount(json) > 8192) throw new ArgumentOutOfRangeException(name); using var document = System.Text.Json.JsonDocument.Parse(json); if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object || !document.RootElement.TryGetProperty("schemaVersion", out var version) || version.GetInt32() != 1) throw new ArgumentException("Rule payload must be a schema-version-1 JSON object.", name); }
    private static void EnsureUtc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
}
