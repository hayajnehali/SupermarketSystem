using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Central.Domain.Organization.BranchConnections;

/// <summary>
/// مفتاح سري واحد لاتصال الفرع؛ تُحفظ بصمته فقط، ولا يعود المفتاح الملغى إلى العمل.
/// </summary>
public sealed class BranchConnectionKey : EntityBase
{
    private BranchConnectionKey() { }
    public Guid BranchConnectionId { get; private set; }
    public string KeyHash { get; private set; } = string.Empty;
    public DateTime IssuedAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public Guid? RevokedByUserId { get; private set; }

    internal static BranchConnectionKey Create(Guid connectionId, string keyHash, DateTime atUtc)
        => new() { BranchConnectionId = connectionId, KeyHash = keyHash, IssuedAtUtc = atUtc };

    internal void Revoke(Guid actorId, DateTime atUtc)
    {
        if (RevokedAtUtc.HasValue) throw new RuleViolationException("BranchConnection.KeyAlreadyRevoked", "The branch key is already revoked.");
        RevokedAtUtc = atUtc; RevokedByUserId = actorId;
    }
}

/// <summary>
/// جذر اتصال الفرع بالمركز؛ يملك مفاتيح الفرع، ويرقّم نسخ بيانات الوصول المنشورة له، ويحفظ آخر اتصال ناجح (TD-61).
/// </summary>
public sealed class BranchConnection : AggregateRoot
{
    /// <summary>Two keys overlap while one replaces the other, so the branch never stops.</summary>
    public const int MaxActiveKeys = 2;

    private readonly List<BranchConnectionKey> _keys = [];
    private BranchConnection() { }
    public Guid BranchId { get; private set; }
    public DateTime? LastSeenAtUtc { get; private set; }
    public long AccessVersion { get; private set; }
    public string? AccessHash { get; private set; }
    public IReadOnlyCollection<BranchConnectionKey> Keys => _keys.AsReadOnly();

    public static BranchConnection Create(Guid branchId)
    {
        EnsureIdentity(branchId, nameof(branchId));
        return new BranchConnection { BranchId = branchId };
    }

    public Guid IssueKey(string keyHash, DateTime atUtc)
    {
        Hash(keyHash, nameof(keyHash));
        if (_keys.Count(x => x.RevokedAtUtc is null) >= MaxActiveKeys)
            throw new RuleViolationException("BranchConnection.TooManyKeys", "The branch already has two active keys.", MaxActiveKeys);
        var key = BranchConnectionKey.Create(Id, keyHash, atUtc);
        _keys.Add(key);
        MarkUpdated(atUtc);
        return key.Id;
    }

    public void RevokeKey(Guid keyId, Guid actorId, DateTime atUtc)
    {
        EnsureIdentity(actorId, nameof(actorId));
        (_keys.SingleOrDefault(x => x.Id == keyId)
            ?? throw new RuleViolationException("BranchConnection.KeyNotFound", "The key does not belong to this branch.")).Revoke(actorId, atUtc);
        MarkUpdated(atUtc);
    }

    /// <summary>Records a contact of the branch and gives changed access content the next version.</summary>
    public long PublishAccess(string contentHash, DateTime atUtc)
    {
        Hash(contentHash, nameof(contentHash)); EnsureUtc(atUtc, nameof(atUtc));
        LastSeenAtUtc = atUtc;
        if (contentHash != AccessHash)
        {
            AccessHash = contentHash;
            AccessVersion++;
        }
        return AccessVersion;
    }

    // Two parallel key changes would each miss the other, so every key change also changes this row.
    private void MarkUpdated(DateTime atUtc) { EnsureUtc(atUtc, nameof(atUtc)); UpdatedAtUtc = atUtc; }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Identity cannot be empty.", name); }
    private static void Hash(string value, string name) { if (value?.Length != 64) throw new ArgumentException("A SHA-256 hash in hexadecimal is required.", name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}
