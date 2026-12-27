using Supermarket.Domain.Shared.Exceptions;
namespace Supermarket.Domain.Shared.ValueObjects;

/// <summary>
/// كائن قيمة غير قابل للتغيير يحمل النص نفسه باللغتين العربية والإنجليزية، ويقارن القيمتين معاً دون الاعتماد على هوية كائن.
/// </summary>
public sealed class LocalizedString : IEquatable<LocalizedString>
{
    public string Arabic { get; private init; }

    public string English { get; private init; }

    public LocalizedString(string arabic, string english)
    {
        if (string.IsNullOrWhiteSpace(arabic))
            throw new InvalidInputException("LocalizedText.ArabicRequired", "Arabic value is required.", nameof(arabic));

        if (string.IsNullOrWhiteSpace(english))
            throw new InvalidInputException("LocalizedText.EnglishRequired", "English value is required.", nameof(english));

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
