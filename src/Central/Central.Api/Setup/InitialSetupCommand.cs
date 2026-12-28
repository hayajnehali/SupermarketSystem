using System.Text;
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
            SetupContext.Permissions,
            userId => SetupContext.ActAs(scope.ServiceProvider, userId));
        return SetupContext.Report(result, "Setup is complete.");
    }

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
