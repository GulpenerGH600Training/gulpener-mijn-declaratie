using System.ComponentModel.DataAnnotations;

namespace gulpener_mijn_declaratie.Models;

public class ExpenseClaim
{
    public int Id { get; set; }

    [Required]
    public string EmployeeId { get; set; } = string.Empty;
    public ApplicationUser Employee { get; set; } = null!;

    [DataType(DataType.Date)]
    public DateOnly ExpenseDate { get; set; }

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(80)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ReceiptFileName { get; set; } = string.Empty;

    public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;

    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }

    public string? ReviewerId { get; set; }
    public ApplicationUser? Reviewer { get; set; }

    [StringLength(1000)]
    public string? RejectionReason { get; set; }
}
