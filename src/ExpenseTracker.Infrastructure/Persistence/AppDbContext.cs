using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Budgets;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Groups;
using ExpenseTracker.Infrastructure.Identity;
using ExpenseTracker.Infrastructure.Planned;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Infrastructure.Persistence;

/// <summary>
/// EF Core database context. Entities are added feature by feature (accounts, categories, expenses...).
/// </summary>
/// <remarks>
/// Uses <see cref="IdentityUserContext{TUser}"/> instead of <c>IdentityDbContext</c>: the app has no roles,
/// so the role tables are not created.
/// <para>Entity configurations (<see cref="IEntityTypeConfiguration{TEntity}"/> classes) are found
/// automatically in this assembly.</para>
/// </remarks>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser>(options)
{
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Card> Cards => Set<Card>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Expense> Expenses => Set<Expense>();

    public DbSet<Budget> Budgets => Set<Budget>();

    public DbSet<PlannedExpense> PlannedExpenses => Set<PlannedExpense>();

    public DbSet<Group> Groups => Set<Group>();

    public DbSet<GroupExpense> GroupExpenses => Set<GroupExpense>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's own configuration first, so ours can change it (for example the unique email index).
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
