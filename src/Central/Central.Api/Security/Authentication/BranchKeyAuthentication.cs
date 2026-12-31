using System.Security.Claims;
using System.Text.Encodings.Web;
using Central.Application.Organization.BranchConnections.ReadServices;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Supermarket.BuildingBlocks.Security;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Api.Security.Authentication;

/// <summary>
/// يتحقق من مفتاح الفرع في طلبات المزامنة؛ يعرّف الفرع فقط ولا يمنح أي صلاحية موظف (TD-61).
/// </summary>
/// <remarks>
/// The scheme is not the default one, so a branch key works only on the endpoints that name its policy, and an
/// employee session never works on them.
/// </remarks>
internal sealed class BranchKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    IBranchConnectionReadService connections) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string Prefix = CentralEndpointsForBranch.KeyScheme + " ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var hash = SecretToken.Hash(header[Prefix.Length..].Trim());
        if (await connections.VerifyKeyAsync(hash, Context.RequestAborted) is not { } branch)
        {
            Logger.LogWarning("A branch key was rejected. Address {Address}.", Context.Connection.RemoteIpAddress);
            return AuthenticateResult.Fail("The branch key is not valid.");
        }

        // The connection stands in for the user in the audit fields, because no employee is signed in.
        var identity = new ClaimsIdentity(
            [
                new Claim("sub", branch.BranchConnectionId.ToString()),
                new Claim("branch_id", branch.BranchId.ToString())
            ], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
}

/// <summary>
/// يسجّل مخطط مفتاح الفرع والسياسة التي تستخدمها نقاط المزامنة وحدها.
/// </summary>
public static class BranchKeyAuthentication
{
    /// <summary>A connected branch; for the synchronization endpoints only.</summary>
    public const string Policy = "branch-connection";

    public static IServiceCollection AddBranchKeyAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, BranchKeyAuthenticationHandler>(CentralEndpointsForBranch.KeyScheme, null);
        services.AddAuthorizationBuilder().AddPolicy(Policy, policy => policy
            .AddAuthenticationSchemes(CentralEndpointsForBranch.KeyScheme)
            .RequireAuthenticatedUser());
        return services;
    }
}
