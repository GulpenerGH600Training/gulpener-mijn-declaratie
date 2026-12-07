using System.ComponentModel.DataAnnotations;

namespace gulpener_mijn_declaratie.Models;

public sealed class CreateUserViewModel
{
    [Required, StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 12)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = UserRoles.Employee;

    public string? ManagerId { get; set; }
}
