using ExpenseTracker.Infrastructure.Budgets;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ToTable("Budgets");

        // Money: exactly two decimals, never a floating point type.
        builder.Property(b => b.Amount).HasColumnType("decimal(18,2)");

        // Deleting a user deletes their budgets. SQL Server does not allow a second cascade path from the user
        // through the category, so the code deletes the budgets of a category together with the category
        // (US-BUD-01/AC10), and the database refuses to leave one behind.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);

        // One change per user, category and month, also for two requests at the same moment (US-BUD-01/AC12).
        // Without HasFilter(null) EF Core would index only rows that have a category, and two overall budgets
        // of the same month would be accepted.
        builder.HasIndex(b => new { b.UserId, b.CategoryId, b.Month }).IsUnique().HasFilter(null);
    }
}
