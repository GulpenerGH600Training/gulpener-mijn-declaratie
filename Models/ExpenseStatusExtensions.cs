namespace gulpener_mijn_declaratie.Models;

public static class ExpenseStatusExtensions
{
    public static string ToDutchStatus(this ExpenseStatus status) => status switch
    {
        ExpenseStatus.Pending => "In beoordeling",
        ExpenseStatus.Approved => "Goedgekeurd",
        ExpenseStatus.Rejected => "Afgewezen",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown expense status.")
    };
}
