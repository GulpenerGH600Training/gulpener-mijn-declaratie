using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace gulpener_mijn_declaratie.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    public string? ManagerId { get; set; }
    public ApplicationUser? Manager { get; set; }
}
