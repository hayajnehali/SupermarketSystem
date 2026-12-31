using Central.Application.Abstractions;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.InitialSetup.Errors;
using Central.Application.Organization.InitialSetup.Models;
using Central.Application.Organization.InitialSetup.Requests;
using Central.Application.Organization.Permissions.Repositories;
using Central.Application.Organization.Roles;
using Central.Application.Organization.Roles.Repositories;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.Roles;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.InitialSetup.Services;

/// <summary>
/// ينشئ مرة واحدة الأدوار الأساسية والصلاحيات وأول مدير مركزي، في حفظ واحد. يرفض العمل إذا وُجد أي حساب.
/// </summary>
public sealed class InitialSetupService(
    IEmployeeCredentials credentials,
    IEmployeeRepository employees,
    IRoleRepository roles,
    IPermissionRepository permissions,
    ICentralUnitOfWork unitOfWork,
    RequestValidator validator)
{
    /// <param name="request">The first administrator; no branch is needed.</param>
    /// <param name="definitions">Every permission the API enforces; the Central Admin role receives them all.</param>
    /// <param name="actAs">Names the new administrator as the actor of the records saved here.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public async Task<Result> CreateFirstAdministratorAsync(
        InitialSetupRequest request,
        IReadOnlyCollection<PermissionDefinition> definitions,
        Action<Guid> actAs,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(actAs);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await credentials.AnyAccountExistsAsync(cancellationToken))
            return Result.Failure(InitialSetupErrors.AlreadyDone);

        var account = await credentials.CreateAccountAsync(request.UserName, request.Password);
        if (!account.IsSuccess)
            return account;

        var userId = account.Data;
        var staged = ApplicationResults.RunDomainAction(InitialSetupErrors.RuleViolation,
            () => AddAdministratorRolesAndPermissions(request, definitions, userId));
        if (!staged.IsSuccess)
            return staged;

        actAs(userId);
        return await unitOfWork.CommitAsync(cancellationToken);
    }

    private void AddAdministratorRolesAndPermissions(InitialSetupRequest request, IReadOnlyCollection<PermissionDefinition> definitions, Guid userId)
    {
        employees.Add(Employee.Create(userId, request.EmployeeNumber, request.FullName));

        var systemRoles = SystemRoles.All.ToDictionary(x => x.Code, x => Role.Create(
            x.Code, x.Name, x.Name.ToUpperInvariant(), Guid.NewGuid().ToString(), isSystemRole: true));
        var centralAdmin = systemRoles[SystemRoles.CentralAdmin];
        foreach (var definition in definitions)
        {
            var permission = Permission.Create(definition.Code, definition.Module, definition.Resource, definition.Action);
            permissions.Add(permission);
            centralAdmin.GrantPermission(permission.Id);
        }

        foreach (var role in systemRoles.Values)
            roles.Add(role);
        credentials.AssignRole(userId, centralAdmin.Id);
    }
}
