using System.Text;
using gulpener_mijn_declaratie.Data;
using gulpener_mijn_declaratie.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gulpener_mijn_declaratie.Controllers;

[Authorize(Roles = UserRoles.Administrator)]
public sealed class AdminController(
    ApplicationDbContext database,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Users()
    {
        ViewBag.Managers = await GetManagersAsync();
        ViewBag.UserRoles = await GetRolesByUserAsync();
        return View(await database.Users
            .Include(user => user.Manager)
            .OrderBy(user => user.DisplayName)
            .ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreateUserViewModel model)
    {
        if (model.Role is not (UserRoles.Employee or UserRoles.Manager))
        {
            ModelState.AddModelError(nameof(model.Role), "Kies medewerker of manager.");
        }

        if (model.Role != UserRoles.Employee && model.ManagerId is not null)
        {
            ModelState.AddModelError(nameof(model.ManagerId), "Alleen medewerkers worden aan een manager gekoppeld.");
        }

        if (model.Role == UserRoles.Employee && !string.IsNullOrWhiteSpace(model.ManagerId))
        {
            var manager = await userManager.FindByIdAsync(model.ManagerId);
            if (manager is null || !await userManager.IsInRoleAsync(manager, UserRoles.Manager))
            {
                ModelState.AddModelError(nameof(model.ManagerId), "Selecteer een bestaand manageraccount.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateUsersViewDataAsync();
            return View("Users", await GetUsersAsync());
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            DisplayName = model.DisplayName.Trim(),
            ManagerId = model.Role == UserRoles.Employee ? model.ManagerId : null
        };
        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            await PopulateUsersViewDataAsync();
            return View("Users", await GetUsersAsync());
        }

        var roleResult = await userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                throw new InvalidOperationException($"Could not remove partially created user '{user.Email}': {string.Join("; ", deleteResult.Errors.Select(error => error.Description))}");
            }
            AddIdentityErrors(roleResult);
            await PopulateUsersViewDataAsync();
            return View("Users", await GetUsersAsync());
        }

        TempData["StatusMessage"] = $"Account voor {user.DisplayName} is aangemaakt. Deel het tijdelijke wachtwoord veilig met de medewerker.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasswordResetLink(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var link = Url.Action(
            "ResetPassword",
            "Account",
            new { userId = user.Id, token },
            Request.Scheme);
        ViewBag.ResetLink = link;
        ViewBag.ResetUser = user.DisplayName;
        ViewBag.Managers = await GetManagersAsync();
        ViewBag.UserRoles = await GetRolesByUserAsync();
        return View("Users", await GetUsersAsync());
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(CancellationToken cancellationToken)
    {
        var claims = await database.ExpenseClaims
            .AsNoTracking()
            .Include(claim => claim.Employee)
            .Where(claim => claim.Status == ExpenseStatus.Approved)
            .OrderBy(claim => claim.ExpenseDate)
            .ThenBy(claim => claim.Id)
            .ToListAsync(cancellationToken);

        await using var buffer = new MemoryStream();
        await using (var writer = new StreamWriter(buffer, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true))
        {
            await writer.WriteLineAsync("Id,Employee,Email,Date,Amount,Currency,Category,Description,Status");
            foreach (var claim in claims)
            {
                var row = new[]
                {
                    claim.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    claim.Employee.DisplayName,
                    claim.Employee.Email ?? string.Empty,
                    claim.ExpenseDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    claim.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    "EUR",
                    claim.Category,
                    claim.Description,
                    claim.Status.ToString()
                };
                await writer.WriteLineAsync(string.Join(',', row.Select(EscapeCsv)));
            }
            await writer.FlushAsync(cancellationToken);
        }

        return File(buffer.ToArray(), "text/csv; charset=utf-8", $"declaraties-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private async Task PopulateUsersViewDataAsync()
    {
        ViewBag.Managers = await GetManagersAsync();
        ViewBag.UserRoles = await GetRolesByUserAsync();
    }

    private async Task<IList<ApplicationUser>> GetManagersAsync()
    {
        var managers = await userManager.GetUsersInRoleAsync(UserRoles.Manager);
        return managers.OrderBy(user => user.DisplayName).ToList();
    }

    private Task<List<ApplicationUser>> GetUsersAsync() =>
        database.Users
            .Include(user => user.Manager)
            .OrderBy(user => user.DisplayName)
            .ToListAsync();

    private async Task<Dictionary<string, string>> GetRolesByUserAsync()
    {
        var users = await userManager.Users.OrderBy(user => user.DisplayName).ToListAsync();
        var roles = new Dictionary<string, string>();
        foreach (var user in users)
        {
            roles[user.Id] = string.Join(", ", await userManager.GetRolesAsync(user));
        }
        return roles;
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }

    private static string EscapeCsv(string value)
    {
        var firstNonWhitespace = value.TrimStart();
        if (firstNonWhitespace.Length > 0
            && (firstNonWhitespace[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n'))
        {
            value = "'" + value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
