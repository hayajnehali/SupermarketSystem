using Central.Domain.Common;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// Central-owned Brand aggregate. Brand codes preserve the exact supplied casing.
/// </summary>
public sealed class Brand : AggregateRoot
{
    private Brand() { }

    public string BrandCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public static Brand Create(string brandCode, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brandCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!string.Equals(brandCode, brandCode.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Brand code cannot contain leading or trailing whitespace.", nameof(brandCode));

        var normalizedName = name.Trim();

        if (brandCode.Length > 50)
            throw new ArgumentOutOfRangeException(nameof(brandCode), "Brand code cannot exceed 50 characters.");

        if (normalizedName.Length > 150)
            throw new ArgumentOutOfRangeException(nameof(name), "Brand name cannot exceed 150 characters.");

        return new Brand
        {
            BrandCode = brandCode,
            Name = normalizedName
        };
    }

    public void UpdateName(string name)
    {
        EnsureActive();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalizedName = name.Trim();
        if (normalizedName.Length > 150)
            throw new ArgumentOutOfRangeException(nameof(name), "Brand name cannot exceed 150 characters.");

        Name = normalizedName;
    }

    public void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new InvalidOperationException("An inactive brand cannot be modified.");
    }
}
