using Central.Application.Organization.Permissions.Services;

namespace Central.Api.Setup;

/// <summary>
/// أمر يُشغَّل مع كل إصدار جديد ليضيف صلاحياته إلى قاعدة موجودة ويمنحها لمدير المركز؛ تكراره آمن.
/// </summary>
internal static class PermissionSyncCommand
{
    public const string Name = "sync-permissions";

    /// <summary>Returns the process exit code.</summary>
    public static async Task<int> RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        SetupContext.SetActor(scope.ServiceProvider, PermissionSyncService.DeploymentActorId);
        var result = await scope.ServiceProvider.GetRequiredService<PermissionSyncService>().SyncPermissionsAsync(SetupContext.Permissions);
        return SetupContext.PrintResultAndGetExitCode(result, result.IsSuccess ? $"Permissions added: {result.Data}." : string.Empty);
    }
}
