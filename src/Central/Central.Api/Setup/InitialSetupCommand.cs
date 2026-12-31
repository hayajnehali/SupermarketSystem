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
            AskForText("Employee number"),
            AskForText("Employee full name"),
            AskForText("User name"),
            AskForPassword("Password (12 characters or more)"));
        if (AskForPassword("Repeat the password") != request.Password)
        {
            Console.Error.WriteLine("The passwords do not match. Nothing was saved.");
            return 1;
        }

        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<InitialSetupService>().CreateFirstAdministratorAsync(
            request,
            SetupContext.Permissions,
            userId => SetupContext.SetActor(scope.ServiceProvider, userId));
        return SetupContext.PrintResultAndGetExitCode(result, "Setup is complete.");
    }

    private static string AskForText(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }

    private static string AskForPassword(string label)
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
