using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.Countries;

/// <summary>
/// يمثّل مرجع دولة في النظام المركزي وفق ISO 3166-1 alpha-2، ويضبط رمز الدولة بصيغته القياسية ويدير اسمها متعدد اللغات.
/// </summary>
public sealed class Country : AggregateRoot
{
    private Country() { }

    public string CountryCode { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    public static Country Create(string countryCode, LocalizedString name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        ArgumentNullException.ThrowIfNull(name);
        if (countryCode.Length != 2 || countryCode.Any(character =>
            !((character >= 'A' && character <= 'Z') || (character >= 'a' && character <= 'z'))))
            throw new InvalidInputException("Country.CodeFormat", "Country code must contain exactly two ASCII letters (ISO 3166-1 alpha-2).", nameof(countryCode));

        ValidateName(name);
        return new Country { CountryCode = countryCode.ToUpperInvariant(), Name = name };
    }

    public void UpdateName(LocalizedString name)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(name);
        ValidateName(name);
        Name = name;
    }

    public void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }

    private static void ValidateName(LocalizedString name)
    {
        if (name.Arabic.Length > 100 || name.English.Length > 100)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, "Each country name language value cannot exceed 100 characters.", nameof(name), 100);
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new RuleViolationException("Country.Inactive", "An inactive country cannot be modified.");
    }
}