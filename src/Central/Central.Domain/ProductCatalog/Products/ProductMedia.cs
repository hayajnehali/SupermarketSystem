using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.Products;

/// <summary>
/// فئات وسائط المنتج المدعومة في الإصدار الأول.
/// </summary>
public enum ProductMediaType : byte { Image = 1 }

/// <summary>
/// بيانات وسائط مملوكة للمنتج تحفظ مرجع التخزين وبصمة المحتوى.
/// </summary>
public sealed class ProductMedia : EntityBase
{
    private ProductMedia() { }
    public Guid ProductId { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public ProductMediaType MediaType { get; private set; }
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public ReadOnlyMemory<byte> Sha256Hash { get; private set; }
    public string? OriginalFileName { get; private set; }
    public LocalizedString? AltText { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime? DeactivatedAtUtc { get; private set; }

    internal static ProductMedia Create(Guid productId, string storageKey, ProductMediaType mediaType, string contentType, long sizeBytes,
        ReadOnlySpan<byte> sha256Hash, string? originalFileName, LocalizedString? altText, int displayOrder, bool isPrimary)
    {
        EnsureRequiredText(storageKey, 500, nameof(storageKey)); EnsureRequiredText(contentType, 100, nameof(contentType));
        if (!Enum.IsDefined(mediaType)) throw new ArgumentOutOfRangeException(nameof(mediaType));
        if (sizeBytes <= 0) throw new ArgumentOutOfRangeException(nameof(sizeBytes));
        if (sha256Hash.Length != 32) throw new ArgumentException("SHA-256 hash must contain exactly 32 bytes.", nameof(sha256Hash));
        if (originalFileName?.Length > 255) throw new ArgumentOutOfRangeException(nameof(originalFileName));
        if (altText is not null && (altText.Arabic.Length > 300 || altText.English.Length > 300)) throw new ArgumentOutOfRangeException(nameof(altText));
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        return new() { ProductId = productId, StorageKey = storageKey, MediaType = mediaType, ContentType = contentType, SizeBytes = sizeBytes,
            Sha256Hash = sha256Hash.ToArray(), OriginalFileName = originalFileName, AltText = altText,
            DisplayOrder = displayOrder, IsPrimary = isPrimary };
    }
    internal void ClearPrimary() => IsPrimary = false;
    internal void Deactivate(DateTime atUtc)
    {
        if (!IsActive) throw new InvalidOperationException("Product media is already inactive.");
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        IsActive = false; IsPrimary = false; DeactivatedAtUtc = atUtc;
    }
    private static void EnsureRequiredText(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}
