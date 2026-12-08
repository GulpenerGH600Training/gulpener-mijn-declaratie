using System.ComponentModel.DataAnnotations;

namespace gulpener_mijn_declaratie.Models;

public sealed class CreateExpenseViewModel
{
    [Required, DataType(DataType.Date)]
    public DateOnly? ExpenseDate { get; set; }

    [Required, Range(typeof(decimal), "0.01", "1000000")]
    public decimal? Amount { get; set; }

    [Required, StringLength(80)]
    public string Category { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public IFormFile? Receipt { get; set; }
}
