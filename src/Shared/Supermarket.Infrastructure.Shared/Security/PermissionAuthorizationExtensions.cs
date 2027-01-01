using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Supermarket.Infrastructure.Shared.Security;

/// <summary>
/// يسجّل سياسة لكل صلاحية يقدّمها المضيف، ويوقف التشغيل إذا كانت الصلاحيات أو حماية نقاط API ناقصة.
/// </summary>
public static class PermissionAuthorizationExtensions
{
    public const string PermissionClaim = "permission";

    /// <summary>The permissions that were verified for this request.</summary>
    public static IReadOnlyList<string> GetPermissions(this ClaimsPrincipal principal)
        => [.. principal.FindAll(PermissionClaim).Select(x => x.Value)];

    /// <summary>Registers one policy per permission; the prefix keeps the permissions of the two hosts apart.</summary>
    public static IServiceCollection AddPermissionPolicies(
        this IServiceCollection services, string hostPrefix, IReadOnlyCollection<string> permissions)
    {
        if (permissions.FirstOrDefault(x => !x.StartsWith(hostPrefix, StringComparison.Ordinal)) is { } foreign)
            throw new InvalidOperationException($"Permission '{foreign}' does not belong to '{hostPrefix}'.");
        if (permissions.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(x => x.Count() > 1) is { } duplicate)
            throw new InvalidOperationException($"Permission '{duplicate.Key}' is registered more than once.");

        return services.AddAuthorization(options =>
        {
            foreach (var permission in permissions)
                options.AddPolicy(permission, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireClaim(PermissionClaim, permission));
        });
    }

    /// <summary>
    /// Fails startup when an endpoint declares neither authorization nor anonymous access, or names an unregistered policy.
    /// Call it after all endpoints are mapped.
    /// </summary>
    public static void EnsureEndpointsDeclareAuthorization(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        foreach (var endpoint in ((IEndpointRouteBuilder)app).DataSources.SelectMany(x => x.Endpoints))
        {
            var declared = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
            if (declared.Count == 0 && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
                throw new InvalidOperationException($"Endpoint '{endpoint.DisplayName}' does not declare its authorization.");
            if (declared.FirstOrDefault(x => x.Policy is { } policy && options.GetPolicy(policy) is null) is { } missing)
                throw new InvalidOperationException(
                    $"Endpoint '{endpoint.DisplayName}' uses the unregistered policy '{missing.Policy}'.");
        }
    }
}
