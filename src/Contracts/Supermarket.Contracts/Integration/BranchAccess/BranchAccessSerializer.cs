using System.Text.Json;
using System.Text.Json.Serialization;

namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>
/// الشكل الوحيد لكتابة محتوى الوصول وقراءته؛ يحسب المركز والفرع البصمة على هذه البايتات نفسها (TD-41).
/// </summary>
public static class BranchAccessSerializer
{
    /// <summary>A change of the content or of its order needs a new version.</summary>
    public const int SchemaVersion = 2;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    /// <summary>Orders the lists by their identities first, so that the same content always gives the same bytes.</summary>
    public static byte[] Serialize(BranchAccessContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return JsonSerializer.SerializeToUtf8Bytes(content with
        {
            Employees = [.. content.Employees.OrderBy(x => x.EmployeeId)],
            Permissions = [.. content.Permissions.OrderBy(x => x.EmployeeId).ThenBy(x => x.PermissionCode, StringComparer.Ordinal)],
            Devices = [.. content.Devices.OrderBy(x => x.DeviceId)]
        }, Options);
    }

    /// <summary>Throws JsonException when the content is not exactly the expected contract.</summary>
    public static BranchAccessContent Deserialize(ReadOnlySpan<byte> payload)
        => JsonSerializer.Deserialize<BranchAccessContent>(payload, Options)
            ?? throw new JsonException("The access content is empty.");
}
