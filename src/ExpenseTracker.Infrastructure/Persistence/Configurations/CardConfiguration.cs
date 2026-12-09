using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Infrastructure.Accounts;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.ToTable("Cards");

        builder.Property(c => c.Name).HasMaxLength(CardRules.NameMaxLength);
        builder.Property(c => c.Last4).HasMaxLength(4).IsFixedLength().IsUnicode(false);
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(10);

        // Deleting an account deletes its cards (US-ACC-04/AC5 notes).
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(c => c.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
