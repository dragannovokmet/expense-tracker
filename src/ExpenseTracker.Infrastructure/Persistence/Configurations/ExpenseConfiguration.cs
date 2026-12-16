using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses");

        // Money: exactly two decimals, never a floating point type.
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(e => e.Date).HasColumnType("datetimeoffset");
        builder.Property(e => e.CreatedAt).HasColumnType("datetimeoffset(3)");

        // Enums are stored as text, so the database can be read without the code.
        builder.Property(e => e.PaymentMethod).HasConversion<string>().HasMaxLength(13);
        builder.Property(e => e.Source).HasConversion<string>().HasMaxLength(10);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(10);

        builder.Property(e => e.Merchant).HasMaxLength(ExpenseTextRules.MerchantMaxLength);
        builder.Property(e => e.Description).HasMaxLength(ExpenseTextRules.DescriptionMaxLength);
        builder.Property(e => e.Note).HasMaxLength(ExpenseTextRules.NoteMaxLength);

        // Normalized in code, so it is compared byte by byte, as the names of categories and accounts.
        // The text is as long as the three fields together, so it has no limit of its own.
        builder.Property(e => e.SearchText).UseCollation("Latin1_General_100_BIN2");

        builder.Property(e => e.Version).IsRowVersion();

        // Made by the database; a column that is not the key can be an identity column too.
        builder.Property(e => e.Sequence).ValueGeneratedOnAdd().UseIdentityColumn();

        // Deleting a user deletes their expenses. A category, an account or a card that has expenses cannot be
        // deleted: the rules in the code say so first (US-CAT-03/AC7, US-ACC-04/AC5), and the database refuses
        // it as well, so an expense never points to nothing.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(e => e.AccountId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Card>()
            .WithMany()
            .HasForeignKey(e => e.CardId)
            .OnDelete(DeleteBehavior.NoAction);

        // The list: one user's expenses by date. The filter by period works on the local date.
        builder.HasIndex(e => new { e.UserId, e.Date });
        builder.HasIndex(e => e.CategoryId);
        builder.HasIndex(e => e.AccountId);
        builder.HasIndex(e => e.CardId);
    }
}
