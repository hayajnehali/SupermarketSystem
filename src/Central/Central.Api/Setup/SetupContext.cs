using System.Security.Claims;
using Central.Api.Security.Permissions;
using Central.Application.Organization.InitialSetup.Models;
using Supermarket.BuildingBlocks.Results;

namespace Central.Api.Setup;

/// <summary>
/// ما تشترك فيه أوامر الطرفية: الصلاحيات التي يعرّفها هذا الإصدار للمركز والفروع، والفاعل الذي تُسجّل العمليات باسمه، وعرض النتيجة.
/// </summary>
internal static class SetupContext
{
    public static IReadOnlyCollection<PermissionDefinition> Permissions
        => [.. CentralPermissions.ByModule.Concat(BranchPermissionNames.ByModule).SelectMany(module => module.Value.Select(code => ToDefinition(module.Key, code)))];

    /// <summary>The terminal has no signed-in user, so the command names the actor of the saved records.</summary>
    public static void SetActor(IServiceProvider services, Guid actorId)
        => services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", actorId.ToString())], "terminal"))
        };

    /// <summary>Prints the result and returns the process exit code.</summary>
    public static int PrintResultAndGetExitCode(Result result, string success)
    {
        foreach (var error in result.Errors)
            Console.Error.WriteLine($"{error.Field}{(error.Field is null ? "" : ": ")}{error.Description}");
        Console.WriteLine(result.IsSuccess ? success : "Nothing was saved.");
        return result.IsSuccess ? 0 : 1;
    }

    // Permission names have the form host.resource.action.
    private static PermissionDefinition ToDefinition(string module, string code)
        => code.Split('.') is [_, var resource, var action]
            ? new PermissionDefinition(code, module, resource, action)
            : throw new InvalidOperationException($"Permission '{code}' is not in the form host.resource.action.");
}
