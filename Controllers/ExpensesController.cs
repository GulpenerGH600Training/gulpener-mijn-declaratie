using gulpener_mijn_declaratie.Data;
using gulpener_mijn_declaratie.Models;
using gulpener_mijn_declaratie.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gulpener_mijn_declaratie.Controllers;

[Authorize]
public sealed class ExpensesController(
    ApplicationDbContext database,
    UserManager<ApplicationUser> userManager,
    IReceiptStorage receiptStorage) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User);
        var claims = await database.ExpenseClaims
            .AsNoTracking()
            .Where(claim => claim.EmployeeId == userId)
            .OrderByDescending(claim => claim.SubmittedAt)
            .ToListAsync();
        return View(claims);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateExpenseViewModel { ExpenseDate = DateOnly.FromDateTime(DateTime.Today) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Create(CreateExpenseViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        string receiptFileName;
        try
        {
            receiptFileName = await receiptStorage.SaveAsync(model.Receipt!, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(nameof(model.Receipt), exception.Message);
            return View(model);
        }

        var claim = new ExpenseClaim
        {
            EmployeeId = userId,
            ExpenseDate = model.ExpenseDate!.Value,
            Amount = model.Amount!.Value,
            Category = model.Category.Trim(),
            Description = model.Description.Trim(),
            ReceiptFileName = receiptFileName,
            SubmittedAt = DateTimeOffset.UtcNow
        };
        database.ExpenseClaims.Add(claim);
        await database.SaveChangesAsync(cancellationToken);

        TempData["StatusMessage"] = "Je declaratie is ingediend en wacht op beoordeling.";
        return RedirectToAction(nameof(Details), new { id = claim.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var claim = await database.ExpenseClaims
            .AsNoTracking()
            .Include(item => item.Employee)
            .Include(item => item.Reviewer)
            .SingleOrDefaultAsync(item => item.Id == id);
        if (claim is null)
        {
            return NotFound();
        }

        if (!await CanViewAsync(claim))
        {
            return Forbid();
        }

        return View(claim);
    }

    [HttpGet]
    public async Task<IActionResult> Receipt(int id, CancellationToken cancellationToken)
    {
        var claim = await database.ExpenseClaims
            .AsNoTracking()
            .Include(item => item.Employee)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (claim is null)
        {
            return NotFound();
        }

        if (!await CanViewAsync(claim))
        {
            return Forbid();
        }

        var receipt = await receiptStorage.OpenReadAsync(claim.ReceiptFileName, cancellationToken);
        return receipt is null
            ? NotFound()
            : File(receipt.Value.Content, receipt.Value.ContentType, receipt.Value.DownloadName);
    }

    [HttpGet]
    [Authorize(Roles = UserRoles.Manager)]
    public async Task<IActionResult> Pending()
    {
        var userId = userManager.GetUserId(User);
        var claims = database.ExpenseClaims
            .AsNoTracking()
            .Include(claim => claim.Employee)
            .Where(claim => claim.Status == ExpenseStatus.Pending && claim.Employee.ManagerId == userId);

        return View(await claims.OrderBy(claim => claim.SubmittedAt).ToListAsync());
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Manager)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(ReviewExpenseViewModel model, CancellationToken cancellationToken)
    {
        var claim = await database.ExpenseClaims
            .Include(item => item.Employee)
            .SingleOrDefaultAsync(item => item.Id == model.Id, cancellationToken);
        if (claim is null)
        {
            return NotFound();
        }

        if (!await CanReviewAsync(claim))
        {
            return Forbid();
        }

        if (claim.Status != ExpenseStatus.Pending)
        {
            TempData["ErrorMessage"] = "Deze declaratie is al beoordeeld.";
            return RedirectToAction(nameof(Details), new { id = claim.Id });
        }

        if (model.Decision is not (ExpenseStatus.Approved or ExpenseStatus.Rejected))
        {
            ModelState.AddModelError(nameof(model.Decision), "Kies goedkeuren of afwijzen.");
        }

        if (model.Decision == ExpenseStatus.Rejected && string.IsNullOrWhiteSpace(model.RejectionReason))
        {
            ModelState.AddModelError(nameof(model.RejectionReason), "Vul een reden in voor de afwijzing.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Kies goedkeuren of vul een reden in voordat je afwijst.";
            return RedirectToAction(nameof(Details), new { id = claim.Id });
        }

        claim.Status = model.Decision;
        claim.ReviewerId = userManager.GetUserId(User);
        claim.ReviewedAt = DateTimeOffset.UtcNow;
        claim.RejectionReason = model.Decision == ExpenseStatus.Rejected ? model.RejectionReason!.Trim() : null;
        await database.SaveChangesAsync(cancellationToken);

        TempData["StatusMessage"] = model.Decision == ExpenseStatus.Approved
            ? "De declaratie is goedgekeurd."
            : "De declaratie is afgewezen.";
        return RedirectToAction(nameof(Details), new { id = claim.Id });
    }

    private async Task<bool> CanViewAsync(ExpenseClaim claim) =>
        claim.EmployeeId == userManager.GetUserId(User) || await CanReviewAsync(claim);

    private async Task<bool> CanReviewAsync(ExpenseClaim claim)
        => User.IsInRole(UserRoles.Manager)
            && claim.Employee.ManagerId == userManager.GetUserId(User);
}
