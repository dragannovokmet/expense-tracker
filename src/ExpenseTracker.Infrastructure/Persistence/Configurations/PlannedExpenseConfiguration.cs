using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Identity;
using ExpenseTracker.Infrastructure.Planned;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class PlannedExpenseConfiguration : IEntityTypeConfiguration<PlannedExpense>
{
    public void Configure(EntityTypeBuilder<PlannedExpense> builder)
    {
        // A paid item always has its expense, and no other item has one, also when two requests arrive at the same
        // moment: an item is never skipped with an expense (US-PLN-02/AC17).
        builder.ToTable("PlannedExpenses", table =>
        {
            table.HasCheckConstraint(
                "CK_PlannedExpenses_PaidHasExpense",
                "([State] = 'Paid' AND [ExpenseId] IS NOT NULL) OR ([State] <> 'Paid' AND [ExpenseId] IS NULL)");

            // A card always comes with its account. Without it, deleting the account would delete the card, which
            // the item still points to. That the card belongs to that account is a rule of the code.
            table.HasCheckConstraint("CK_PlannedExpenses_CardHasAccount", "[CardId] IS NULL OR [AccountId] IS NOT NULL");
        });

        // Money: exactly two decimals, never a floating point type.
        builder.Property(p => p.Amount).HasColumnType("decimal(18,2)");
        builder.Property(p => p.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);

        // Enums are stored as text, so the database can be read without the code.
        builder.Property(p => p.PaymentMethod).HasConversion<string>().HasMaxLength(13);
        builder.Property(p => p.State).HasConversion<string>().HasMaxLength(7);

        builder.Property(p => p.Description).HasMaxLength(ExpenseTextRules.DescriptionMaxLength);
        builder.Property(p => p.Note).HasMaxLength(ExpenseTextRules.NoteMaxLength);

        builder.Property(p => p.Version).IsRowVersion();
        builder.Property(p => p.Sequence).ValueGeneratedOnAdd().UseIdentityColumn();

        // Deleting a user deletes their plan. A category, an account, a card or an expense that the plan uses cannot
        // be deleted: the code says so first (US-PLN-01/AC9) or returns the item to planned (US-PLN-02/AC10), and the
        // database refuses it as well.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(p => p.AccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Card>()
            .WithMany()
            .HasForeignKey(p => p.CardId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Expense>()
            .WithMany()
            .HasForeignKey(p => p.ExpenseId)
            .OnDelete(DeleteBehavior.NoAction);

        // The plan is read by user and month.
        builder.HasIndex(p => new { p.UserId, p.Month });
        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.AccountId);
        builder.HasIndex(p => p.CardId);

        // An expense pays at most one item. EF Core leaves the rows without an expense out of the index.
        builder.HasIndex(p => p.ExpenseId).IsUnique();
    }
}
