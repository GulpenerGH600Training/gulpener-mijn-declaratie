namespace gulpener_mijn_declaratie.Models;

public static class UserRoles
{
    public const string Employee = "Employee";
    public const string Manager = "Manager";
    public const string Administrator = "Administrator";

    public static readonly string[] All = [Employee, Manager, Administrator];
}
