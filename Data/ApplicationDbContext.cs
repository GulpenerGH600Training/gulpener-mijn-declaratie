using gulpener_mijn_declaratie.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace gulpener_mijn_declaratie.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ExpenseClaim> ExpenseClaims => Set<ExpenseClaim>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
            .HasOne(user => user.Manager)
            .WithMany()
            .HasForeignKey(user => user.ManagerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ExpenseClaim>()
            .HasOne(claim => claim.Employee)
            .WithMany()
            .HasForeignKey(claim => claim.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ExpenseClaim>()
            .HasOne(claim => claim.Reviewer)
            .WithMany()
            .HasForeignKey(claim => claim.ReviewerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ExpenseClaim>()
            .Property(claim => claim.Status)
            .HasConversion<string>();

        builder.Entity<ExpenseClaim>()
            .Property(claim => claim.SubmittedAt)
            .HasConversion<long>();

        builder.Entity<ExpenseClaim>()
            .Property(claim => claim.ReviewedAt)
            .HasConversion<long>();
    }
}
