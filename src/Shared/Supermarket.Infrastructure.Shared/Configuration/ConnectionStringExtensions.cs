using Microsoft.Extensions.Configuration;

namespace Supermarket.Infrastructure.Shared.Configuration;

/// <summary>
/// يقرأ نص الاتصال المطلوب، ويوقف التشغيل برسالة تذكر المفتاح الناقص دون أي قيمة سرية.
/// </summary>
public static class ConnectionStringExtensions
{
    public static string GetRequiredConnectionString(this IConfiguration configuration, string name)
        => configuration.GetConnectionString(name) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException(
                $"Connection string '{name}' is required. Set 'ConnectionStrings:{name}' in the environment configuration.");
}
