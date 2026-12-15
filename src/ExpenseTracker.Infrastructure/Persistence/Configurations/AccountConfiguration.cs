using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");

        // Enums are stored as text, so the database can be read without the code.
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(10);
        builder.Property(a => a.Name).HasMaxLength(AccountRules.NameMaxLength);
        // Compared byte by byte: the name is already normalized in code. The collation of the database would
        // also treat different emoji as equal, so "Lunch 🍔" and "Lunch 🍕" would be one name.
        builder.Property(a => a.NormalizedName)
            .HasMaxLength(AccountRules.NameMaxLength)
            .UseCollation("Latin1_General_100_BIN2");
        builder.Property(a => a.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(a => a.Number).HasMaxLength(34).IsUnicode(false); // the longest IBAN
        builder.Property(a => a.Country).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        builder.Property(a => a.BankCode).HasMaxLength(3).IsUnicode(false);
        builder.Property(a => a.BankName).HasMaxLength(AccountRules.BankNameMaxLength);
        builder.Property(a => a.Provider).HasMaxLength(AccountRules.ProviderMaxLength);

        // Deleting a user deletes their accounts.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // The database itself refuses duplicates, also for two requests at the same moment.
        builder.HasIndex(a => new { a.UserId, a.NormalizedName }).IsUnique();

        // One number once per currency (US-ACC-01/AC9, AC12). Online accounts have no number.
        builder.HasIndex(a => new { a.UserId, a.Number, a.Currency })
            .IsUnique()
            .HasFilter("[Number] IS NOT NULL");
    }
}
