using System.Security.Claims;
using System.Text;
using Central.Api.Security.Permissions;
using Central.Application.Organization.InitialSetup.Models;
using Central.Application.Organization.InitialSetup.Requests;
using Central.Application.Organization.InitialSetup.Services;

namespace Central.Api.Setup;

/// <summary>
/// أمر يُشغَّل مرة واحدة من الطرفية لإنشاء أول مدير مركزي؛ كلمة السر تُكتب وقت التشغيل ولا تُحفظ في أي ملف.
/// </summary>
internal static class InitialSetupCommand
{
    public const string Name = "setup";

    /// <summary>Returns the process exit code.</summary>
    public static async Task<int> RunAsync(IServiceProvider services)
    {
        Console.WriteLine("Initial setup: first central administrator.");
        var request = new InitialSetupRequest(
            Ask("Employee number"),
            Ask("Employee full name"),
            Ask("User name"),
            AskPassword("Password (12 characters or more)"));
        if (AskPassword("Repeat the password") != request.Password)
        {
            Console.Error.WriteLine("The passwords do not match. Nothing was saved.");
            return 1;
        }

        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<InitialSetupService>().RunAsync(
            request,
            [.. CentralPermissions.ByModule.SelectMany(module => module.Value.Select(code => ToDefinition(module.Key, code)))],
            userId => ActAs(scope.ServiceProvider, userId));
        foreach (var error in result.Errors)
            Console.Error.WriteLine($"{error.Field}{(error.Field is null ? "" : ": ")}{error.Description}");
        Console.WriteLine(result.IsSuccess ? "Setup is complete." : "Nothing was saved.");
        return result.IsSuccess ? 0 : 1;
    }

    // Permission names have the form host.resource.action.
    private static PermissionDefinition ToDefinition(string module, string code)
        => code.Split('.') is [_, var resource, var action]
            ? new PermissionDefinition(code, module, resource, action)
            : throw new InvalidOperationException($"Permission '{code}' is not in the form host.resource.action.");

    // The terminal has no signed-in user: the administrator created here is the actor of the saved records.
    private static void ActAs(IServiceProvider services, Guid userId)
        => services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())], Name))
        };

    private static string Ask(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }

    private static string AskPassword(string label)
    {
        Console.Write($"{label}: ");
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? string.Empty;

        var password = new StringBuilder();
        for (var key = Console.ReadKey(intercept: true); key.Key != ConsoleKey.Enter; key = Console.ReadKey(intercept: true))
        {
            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                password.Length--;
            else if (!char.IsControl(key.KeyChar))
                password.Append(key.KeyChar);
        }

        Console.WriteLine();
        return password.ToString();
    }
}
