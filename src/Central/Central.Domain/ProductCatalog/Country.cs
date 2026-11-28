using Central.Domain.Common;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// Central-owned ISO 3166-1 alpha-2 country reference aggregate.
/// Country codes are stored in their canonical uppercase form.
/// </summary>
public sealed class Country : AggregateRoot
{
    private Country() { }

    public string CountryCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public static Country Create(string countryCode, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (countryCode.Length != 2
            || countryCode.Any(character =>
                !((character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z'))))
        {
            throw new ArgumentException(
                "Country code must contain exactly two ASCII letters (ISO 3166-1 alpha-2).",
                nameof(countryCode));
        }

        var normalizedName = name.Trim();
        if (normalizedName.Length > 100)
            throw new ArgumentOutOfRangeException(nameof(name), "Country name cannot exceed 100 characters.");

        return new Country
        {
            CountryCode = countryCode.ToUpperInvariant(),
            Name = normalizedName
        };
    }

    public void UpdateName(string name)
    {
        EnsureActive();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalizedName = name.Trim();
        if (normalizedName.Length > 100)
            throw new ArgumentOutOfRangeException(nameof(name), "Country name cannot exceed 100 characters.");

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
            throw new InvalidOperationException("An inactive country cannot be modified.");
    }
}
