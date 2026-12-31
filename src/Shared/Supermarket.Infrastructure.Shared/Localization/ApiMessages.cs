using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Supermarket.Infrastructure.Shared.Localization;

/// <summary>
/// يعطي نص الرسالة بلغة الطلب الحالي من ملفات الرسائل المشتركة وملفات وحدات المضيف.
/// </summary>
public sealed partial class ApiMessages(
    IReadOnlyList<Type> sources, IStringLocalizerFactory localizers, ILogger<ApiMessages> logger)
{
    private readonly IStringLocalizer[] _localizers = [.. sources.Select(localizers.Create)];

    /// <summary>The translated message, or null when no message has this key.</summary>
    public string? FindMessage(string key, params IReadOnlyList<object> arguments)
    {
        foreach (var localizer in _localizers)
        {
            if (localizer[key] is { ResourceNotFound: false } message)
                return string.Format(CultureInfo.InvariantCulture, message.Value, [.. arguments]);
        }

        return null;
    }

    /// <summary>A message that every host has; a missing one is a programming error.</summary>
    public string Get(string key, params IReadOnlyList<object> arguments)
        => FindMessage(key, arguments) ?? throw new InvalidOperationException($"The message '{key}' does not exist.");

    /// <summary>Shows the general message and logs the English text when the specific message does not exist yet.</summary>
    public string FindOrGeneral(string key, IReadOnlyList<object> arguments, string generalKey, string englishText)
    {
        if (FindMessage(key, arguments) is { } message)
            return message;

        logger.LogWarning("No translated message for '{MessageKey}': {EnglishText}", key, englishText);
        return Get(generalKey);
    }

    /// <summary>Fails when a message exists in one language only, in two files, or with different values.</summary>
    internal void EnsureComplete()
    {
        var owners = new Dictionary<string, Type>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            var resources = new ResourceManager(source);
            var arabic = ReadResources(resources, source, CultureInfo.InvariantCulture);
            var english = ReadResources(resources, source, new CultureInfo(ApiLocalizationExtensions.English));
            if (arabic.Keys.ToHashSet().SetEquals(english.Keys) is false)
                throw new InvalidOperationException(
                    $"{source.Name}: messages in one language only: {string.Join(", ", arabic.Keys.Except(english.Keys).Union(english.Keys.Except(arabic.Keys)))}.");

            foreach (var (key, text) in arabic)
            {
                if (!owners.TryAdd(key, source))
                    throw new InvalidOperationException($"The message '{key}' exists in {owners[key].Name} and {source.Name}.");
                if (!Placeholders(text).SetEquals(Placeholders(english[key])))
                    throw new InvalidOperationException($"The message '{key}' shows different values in the two languages.");
            }
        }
    }

    private static Dictionary<string, string> ReadResources(ResourceManager resources, Type source, CultureInfo culture)
        => (resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)
                ?? throw new InvalidOperationException($"{source.Name} has no messages for '{culture.Name}'."))
            .Cast<System.Collections.DictionaryEntry>()
            .ToDictionary(x => (string)x.Key, x => (string)x.Value!);

    private static HashSet<string> Placeholders(string text) => [.. Placeholder().Matches(text).Select(x => x.Value)];

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();
}
