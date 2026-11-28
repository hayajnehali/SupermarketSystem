namespace Supermarket.Domain.Shared.ValueObjects;

/// <summary>
/// Represents the same user-facing text in the two supported languages.
/// Both Arabic and English values are required.
/// </summary>
public sealed class LocalizedString : IEquatable<LocalizedString>
{
    public string Arabic { get; private set; } = null!;

    public string English { get; private set; } = null!;

    // Required by EF Core when this value object is materialized.
    private LocalizedString()
    {
    }

    public LocalizedString(string arabic, string english)
    {
        if (string.IsNullOrWhiteSpace(arabic))
        {
            throw new ArgumentException("Arabic value is required.", nameof(arabic));
        }

        if (string.IsNullOrWhiteSpace(english))
        {
            throw new ArgumentException("English value is required.", nameof(english));
        }

        Arabic = arabic;
        English = english;
    }

    public bool Equals(LocalizedString? other) =>
        other is not null
        && StringComparer.Ordinal.Equals(Arabic, other.Arabic)
        && StringComparer.Ordinal.Equals(English, other.English);

    public override bool Equals(object? obj) =>
        obj is LocalizedString other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(Arabic),
            StringComparer.Ordinal.GetHashCode(English));

    public static bool operator ==(LocalizedString? left, LocalizedString? right) =>
        EqualityComparer<LocalizedString>.Default.Equals(left, right);

    public static bool operator !=(LocalizedString? left, LocalizedString? right) =>
        !(left == right);
}
