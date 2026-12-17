using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online;

/// <summary>
/// أنواع الشروط المعتمدة لتطبيق التوصيل المجاني.
/// </summary>
public enum FreeDeliveryConditionType : byte { MinimumOrderAmount = 1, Campaign = 2, ProductCategory = 3, SpecificProduct = 4 }

/// <summary>
/// قاعدة أجرة توصيل مؤرخة لمنطقة واحدة.
/// </summary>
public sealed class DeliveryFeeRule : EntityBase
{
    private DeliveryFeeRule() { }
    public decimal FeeAmount { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    internal static DeliveryFeeRule Create(decimal amount, DateTime from, DateTime? to)
    { if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount)); Utc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); return new() { FeeAmount = amount, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = true }; }
    internal void Close(DateTime to) { if (!IsActive) throw new InvalidOperationException("Fee rule is inactive."); Utc(to); if (to <= EffectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(to)); EffectiveToUtc = to; IsActive = false; }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// قاعدة مركزية فعالة لتوصيل مجاني بقيمة أو حملة أو منتج.
/// </summary>
public sealed class FreeDeliveryRule : EntityBase
{
    private FreeDeliveryRule() { }
    public string RuleCode { get; private set; } = string.Empty;
    public Guid? DeliveryAreaId { get; private set; }
    public FreeDeliveryConditionType ConditionType { get; private set; }
    public string ConditionPayload { get; private set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    internal static FreeDeliveryRule Create(string code, Guid? areaId, FreeDeliveryConditionType type, string payload, DateTime from, DateTime to)
    { Required(code, 60, nameof(code)); if (areaId == Guid.Empty) throw new ArgumentException("Optional area identity cannot be empty.", nameof(areaId)); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); ArgumentException.ThrowIfNullOrWhiteSpace(payload); if (payload.Length > 8192) throw new ArgumentOutOfRangeException(nameof(payload)); using var json = System.Text.Json.JsonDocument.Parse(payload); if (json.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object || !json.RootElement.TryGetProperty("schemaVersion", out var version) || version.GetInt32() != 1 || !json.RootElement.TryGetProperty("conditionType", out var condition) || condition.GetInt32() != (byte)type) throw new ArgumentException("Payload must be a schema-version-1 object matching its condition type.", nameof(payload)); Utc(from); Utc(to); if (to <= from) throw new ArgumentOutOfRangeException(nameof(to)); return new() { RuleCode = code, DeliveryAreaId = areaId, ConditionType = type, ConditionPayload = payload, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = true }; }
    internal void Deactivate() { if (!IsActive) throw new InvalidOperationException("Rule is already inactive."); IsActive = false; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// منطقة توصيل تابعة لمدينة وتملك تاريخ أجورها الخاص.
/// </summary>
public sealed class DeliveryArea : EntityBase
{
    private readonly List<DeliveryFeeRule> _feeRules = [];
    private DeliveryArea() { }
    public string AreaCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<DeliveryFeeRule> FeeRules => _feeRules.AsReadOnly();
    internal static DeliveryArea Create(string code, string name, bool active) { Required(code, 50, nameof(code)); Required(name, 120, nameof(name)); return new() { AreaCode = code, Name = name, IsActive = active }; }
    internal DeliveryFeeRule AddFeeRule(decimal amount, DateTime from, DateTime? to) { if (_feeRules.Any(x => x.IsActive && (!x.EffectiveToUtc.HasValue || x.EffectiveToUtc > from) && (!to.HasValue || x.EffectiveFromUtc < to))) throw new InvalidOperationException("Effective delivery fee periods cannot overlap."); var rule = DeliveryFeeRule.Create(amount, from, to); _feeRules.Add(rule); return rule; }
    internal void Deactivate() { IsActive = false; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
}

/// <summary>
/// جذر مدينة توصيل مركزية يملك مناطقها ورسومها وقواعد التوصيل المجاني.
/// </summary>
public sealed class DeliveryCity : AggregateRoot
{
    private readonly List<DeliveryArea> _areas = [];
    private readonly List<FreeDeliveryRule> _freeDeliveryRules = [];
    private DeliveryCity() { }
    public string CityCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<DeliveryArea> Areas => _areas.AsReadOnly();
    public IReadOnlyCollection<FreeDeliveryRule> FreeDeliveryRules => _freeDeliveryRules.AsReadOnly();
    public static DeliveryCity Create(string code, string name) { Required(code, 40, nameof(code)); Required(name, 120, nameof(name)); return new() { CityCode = code, Name = name, IsActive = true }; }
    public DeliveryArea AddArea(string code, string name) { EnsureActive(); if (_areas.Any(x => x.AreaCode == code)) throw new InvalidOperationException("Area code must be unique within a city."); var area = DeliveryArea.Create(code, name, true); _areas.Add(area); return area; }
    public DeliveryFeeRule AddFeeRule(Guid areaId, decimal amount, DateTime from, DateTime? to = null) => Area(areaId).AddFeeRule(amount, from, to);
    public FreeDeliveryRule AddFreeDeliveryRule(string code, Guid? areaId, FreeDeliveryConditionType type, string payload, DateTime from, DateTime to)
    { EnsureActive(); if (areaId.HasValue) _ = Area(areaId.Value); if (_freeDeliveryRules.Any(x => x.RuleCode == code)) throw new InvalidOperationException("Free-delivery rule code must be unique in the city."); var rule = FreeDeliveryRule.Create(code, areaId, type, payload, from, to); _freeDeliveryRules.Add(rule); return rule; }
    public void Deactivate() { EnsureActive(); IsActive = false; foreach (var area in _areas) area.Deactivate(); }
    private DeliveryArea Area(Guid id) => _areas.SingleOrDefault(x => x.Id == id) ?? throw new ArgumentException("Area does not belong to this city.", nameof(id));
    private void EnsureActive() { if (!IsActive) throw new InvalidOperationException("Inactive city cannot be changed."); }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
}

/// <summary>
/// سياسة متجر إلكتروني مركزية قابلة للإصدار دون قواعد تنفيذية اعتباطية.
/// </summary>
public sealed class OnlineStorePolicy : AggregateRoot
{
    private OnlineStorePolicy() { }
    public string PolicyCode { get; private set; } = string.Empty;
    public string PolicyPayload { get; private set; } = string.Empty;
    public int Version { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    public static OnlineStorePolicy Publish(string code, string json, int version, DateTime from, DateTime? to)
    { Required(code, 60, nameof(code)); ArgumentException.ThrowIfNullOrWhiteSpace(json); using var document = System.Text.Json.JsonDocument.Parse(json); if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object || json.Length > 8192) throw new ArgumentException("Policy must be a bounded JSON object.", nameof(json)); if (version <= 0) throw new ArgumentOutOfRangeException(nameof(version)); Utc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); return new() { PolicyCode = code, PolicyPayload = json, Version = version, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = true }; }
    public void Deactivate() { if (!IsActive) throw new InvalidOperationException("Policy is already inactive."); IsActive = false; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
