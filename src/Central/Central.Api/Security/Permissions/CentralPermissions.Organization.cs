namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات إدارة الفروع والموظفين والأدوار والجلسات.
/// </summary>
public static partial class CentralPermissions
{
    private static readonly string[] Organization =
    [
        Branches.View, Branches.Create, Branches.Update, Branches.Suspend,
        Employees.View, Employees.Create, Employees.Update, Employees.Suspend, Employees.EndEmployment,
        Employees.AssignBranches, Employees.ManageAccess, Employees.ResetPassword,
        EmployeeSessions.View, EmployeeSessions.Revoke,
        Roles.View, Roles.Update,
        BranchConnections.View, BranchConnections.Manage,
        RegisteredDevices.View, RegisteredDevices.Manage
    ];

    // Suspend also covers reactivation.
    public static class Branches
    {
        public const string View = Prefix + "branches.view";
        public const string Create = Prefix + "branches.create";
        public const string Update = Prefix + "branches.update";
        public const string Suspend = Prefix + "branches.suspend";
    }

    // Suspend also covers reactivation; ManageAccess covers the core role and permission decisions.
    public static class Employees
    {
        public const string View = Prefix + "employees.view";
        public const string Create = Prefix + "employees.create";
        public const string Update = Prefix + "employees.update";
        public const string Suspend = Prefix + "employees.suspend";
        public const string EndEmployment = Prefix + "employees.end-employment";
        public const string AssignBranches = Prefix + "employees.assign-branches";
        public const string ManageAccess = Prefix + "employees.manage-access";
        public const string ResetPassword = Prefix + "employees.reset-password";
    }

    public static class EmployeeSessions
    {
        public const string View = Prefix + "employee-sessions.view";
        public const string Revoke = Prefix + "employee-sessions.revoke";
    }

    // View also covers the list of permissions.
    public static class Roles
    {
        public const string View = Prefix + "roles.view";
        public const string Update = Prefix + "roles.update";
    }

    // Manage covers issuing and revoking the branch keys.
    public static class BranchConnections
    {
        public const string View = Prefix + "branch-connections.view";
        public const string Manage = Prefix + "branch-connections.manage";
    }

    // Manage covers registration, activation codes, suspension and revocation.
    public static class RegisteredDevices
    {
        public const string View = Prefix + "registered-devices.view";
        public const string Manage = Prefix + "registered-devices.manage";
    }
}
