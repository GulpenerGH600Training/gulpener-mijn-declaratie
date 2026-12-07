using System.ComponentModel.DataAnnotations;

namespace gulpener_mijn_declaratie.Models;

public sealed class ReviewExpenseViewModel
{
    public int Id { get; set; }
    public ExpenseStatus Decision { get; set; }

    [StringLength(1000)]
    public string? RejectionReason { get; set; }
}
