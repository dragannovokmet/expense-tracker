using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Groups;
using ExpenseTracker.Infrastructure.Groups;
using ExpenseTracker.Infrastructure.Identity;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseTracker.Infrastructure.Persistence.Configurations;

public sealed class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.ToTable("Groups");

        builder.Property(g => g.Name).HasMaxLength(GroupRules.NameMaxLength);
        // Compared byte by byte, as category names are: the name is already normalized in code.
        builder.Property(g => g.NormalizedName)
            .HasMaxLength(GroupRules.NameMaxLength)
            .UseCollation("Latin1_General_100_BIN2");
        builder.Property(g => g.Note).HasMaxLength(ExpenseTextRules.NoteMaxLength);

        // Deleting a user deletes their groups.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(g => g.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // The database itself refuses duplicates, also for two requests at the same moment.
        builder.HasIndex(g => new { g.UserId, g.NormalizedName }).IsUnique();
    }
}
