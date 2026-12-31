using Supermarket.Domain.Shared.Entities;
using System.Collections.ObjectModel;

namespace Central.Domain.Payments.PaymentProviders;

/// <summary>
/// حالات تفعيل مزود الدفع المركزي.
/// </summary>
public enum PaymentProviderStatus : byte { Pending = 1, Active = 2, Suspended = 3 }
/// <summary>
/// بيئة حساب التاجر لدى مزود الدفع.
/// </summary>
public enum PaymentProviderEnvironment : byte { Sandbox = 1, Production = 2 }

/// <summary>
/// إعداد عام غير سري بإصدار وفترة فعالية لحساب مزود.
/// </summary>
public sealed class PaymentProviderConfiguration : EntityBase
{
    private PaymentProviderConfiguration() { }
    public PaymentProviderEnvironment Environment { get; private set; }
    public string CredentialSecretReference { get; private set; } = string.Empty;
    public string? WebhookSecretReference { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyDictionary<string, string> PublicConfiguration => new ReadOnlyDictionary<string, string>(_publicConfiguration);
    private readonly Dictionary<string, string> _publicConfiguration = new(StringComparer.Ordinal);
    internal static PaymentProviderConfiguration Create(PaymentProviderEnvironment environment, string credentialRef, string? webhookRef, DateTime from, DateTime? to, IEnumerable<KeyValuePair<string, string>> settings)
    { if (!Enum.IsDefined(environment)) throw new ArgumentOutOfRangeException(nameof(environment)); EnsureRequiredText(credentialRef, 300, nameof(credentialRef)); if (webhookRef?.Length > 300) throw new ArgumentOutOfRangeException(nameof(webhookRef)); EnsureUtc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); ArgumentNullException.ThrowIfNull(settings); var result = new PaymentProviderConfiguration { Environment = environment, CredentialSecretReference = credentialRef, WebhookSecretReference = webhookRef, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = to is null }; foreach (var pair in settings) { if (string.IsNullOrWhiteSpace(pair.Key) || pair.Key.Length > 100 || pair.Value is null || pair.Value.Length > 1000) throw new ArgumentException("Public settings must use bounded named string values.", nameof(settings)); if (!result._publicConfiguration.TryAdd(pair.Key, pair.Value)) throw new ArgumentException("Public setting keys must be unique.", nameof(settings)); } return result; }
    internal void Deactivate(DateTime atUtc) { if (!IsActive) throw new InvalidOperationException("Configuration is already inactive."); EnsureUtc(atUtc); if (atUtc <= EffectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); IsActive = false; EffectiveToUtc = atUtc; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// حساب تاجر مستقل ضمن مزود دفع وبيئة واحدة.
/// </summary>
public sealed class PaymentProviderAccount : EntityBase
{
    private readonly List<PaymentProviderConfiguration> _configurations = [];
    private PaymentProviderAccount() { }
    public string AccountCode { get; private set; } = string.Empty;
    public PaymentProviderEnvironment Environment { get; private set; }
    public string? MerchantAccountReference { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<PaymentProviderConfiguration> Configurations => _configurations.AsReadOnly();
    internal static PaymentProviderAccount Create(string code, PaymentProviderEnvironment environment, string? merchantRef)
    { EnsureRequiredText(code, 80, nameof(code)); if (!Enum.IsDefined(environment)) throw new ArgumentOutOfRangeException(nameof(environment)); if (merchantRef?.Length > 150) throw new ArgumentOutOfRangeException(nameof(merchantRef)); return new() { AccountCode = code, Environment = environment, MerchantAccountReference = merchantRef, IsActive = true }; }
    internal PaymentProviderConfiguration AddConfiguration(string credentialRef, string? webhookRef, DateTime from, DateTime? to, IEnumerable<KeyValuePair<string, string>> settings)
    { if (!IsActive) throw new InvalidOperationException("An inactive account cannot be configured."); if (_configurations.Any(x => x.IsActive && (!to.HasValue || x.EffectiveToUtc > from) && (!x.EffectiveToUtc.HasValue || x.EffectiveToUtc > from))) throw new InvalidOperationException("Provider configuration periods cannot overlap."); var item = PaymentProviderConfiguration.Create(Environment, credentialRef, webhookRef, from, to, settings); _configurations.Add(item); return item; }
    internal void Deactivate() { if (!IsActive) throw new InvalidOperationException("Account is already inactive."); IsActive = false; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
}

/// <summary>
/// جذر كتالوج مزود دفع مركزي يملك حسابات التجار وإعداداتها دون تخزين الأسرار.
/// </summary>
public sealed class PaymentProvider : AggregateRoot
{
    private readonly List<PaymentProviderAccount> _accounts = [];
    private readonly HashSet<string> _currencies = new(StringComparer.Ordinal);
    private PaymentProvider() { }
    public string ProviderCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public PaymentProviderStatus Status { get; private set; }
    public IReadOnlyCollection<PaymentProviderAccount> Accounts => _accounts.AsReadOnly();
    public IReadOnlyCollection<string> SupportedCurrencies => _currencies.ToArray();
    public static PaymentProvider Create(string code, string name, Guid actor)
    { EnsureRequiredText(code, 50, nameof(code)); EnsureRequiredText(name, 150, nameof(name)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); return new() { ProviderCode = code, Name = name, Status = PaymentProviderStatus.Pending }; }
    public void Activate(IEnumerable<string> currencies)
    { ArgumentNullException.ThrowIfNull(currencies); var values = currencies.ToArray(); if (values.Any(x => x.Length != 3 || x.Any(c => !char.IsAsciiLetter(c)))) throw new ArgumentException("Currencies must use three ASCII letters.", nameof(currencies)); _currencies.Clear(); foreach (var value in values) if (!_currencies.Add(value.ToUpperInvariant())) throw new ArgumentException("Currencies must be unique.", nameof(currencies)); Status = PaymentProviderStatus.Active; }
    public PaymentProviderAccount AddAccount(string code, PaymentProviderEnvironment environment, string? merchantRef = null)
    { if (Status != PaymentProviderStatus.Active) throw new InvalidOperationException("Provider must be active before adding accounts."); if (_accounts.Any(x => x.AccountCode == code && x.Environment == environment)) throw new InvalidOperationException("Account code must be unique per environment."); var item = PaymentProviderAccount.Create(code, environment, merchantRef); _accounts.Add(item); return item; }
    public PaymentProviderConfiguration ConfigureAccount(Guid accountId, string credentialRef, string? webhookRef, DateTime from, DateTime? to, IEnumerable<KeyValuePair<string, string>> settings)
    { var account = _accounts.SingleOrDefault(x => x.Id == accountId) ?? throw new ArgumentException("Account does not belong to this provider.", nameof(accountId)); return account.AddConfiguration(credentialRef, webhookRef, from, to, settings); }
    public void Suspend() { if (Status != PaymentProviderStatus.Active) throw new InvalidOperationException("Only an active provider can be suspended."); Status = PaymentProviderStatus.Suspended; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
}
