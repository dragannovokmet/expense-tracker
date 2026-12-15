using ExpenseTracker.Core.Categories;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.Property(c => c.Name).HasMaxLength(CategoryRules.NameMaxLength);
        // Compared byte by byte: the name is already normalized in code. The collation of the database would
        // also treat different emoji as equal, so "Lunch 🍔" and "Lunch 🍕" would be one name.
        builder.Property(c => c.NormalizedName)
            .HasMaxLength(CategoryRules.NameMaxLength)
            .UseCollation("Latin1_General_100_BIN2");
        builder.Property(c => c.Color).HasMaxLength(7).IsFixedLength().IsUnicode(false);

        // Deleting a user deletes their categories.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // The database itself refuses duplicates, also for two requests at the same moment.
        builder.HasIndex(c => new { c.UserId, c.NormalizedName }).IsUnique();
    }
}
