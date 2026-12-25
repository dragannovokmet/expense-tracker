using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Groups;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class GroupExpenseConfiguration : IEntityTypeConfiguration<GroupExpense>
{
    public void Configure(EntityTypeBuilder<GroupExpense> builder)
    {
        builder.ToTable("GroupExpenses");

        builder.HasKey(m => m.ExpenseId);

        // Deleting a group takes its expenses out of it; the expenses stay (US-GRP-01/AC6).
        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // SQL Server allows only one cascade path from the user to this table, and that is the one through the
        // group. So the code takes an expense out of its group before it deletes it.
        builder.HasOne<Expense>()
            .WithOne()
            .HasForeignKey<GroupExpense>(m => m.ExpenseId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(m => m.GroupId);
    }
}
