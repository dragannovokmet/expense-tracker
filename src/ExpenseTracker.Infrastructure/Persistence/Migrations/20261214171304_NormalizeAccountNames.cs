using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseTracker.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Account names are now compared without diacritics (US-ACC-01/AC14, TC-ACC-081), so the stored
    /// normalized names are computed again. If two accounts of one user get the same name, the unique
    /// index stops the migration and nothing changes; one of them has to be renamed first.
    /// </summary>
    /// <remarks>
    /// Only the letters of our alphabet are handled, unlike <c>TextNormalizer</c>, which removes every
    /// mark. The database was checked for other ones before the migration was written.
    /// </remarks>
    public partial class NormalizeAccountNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A binary collation, so that each REPLACE changes exactly the character it names.
            migrationBuilder.Sql("""
                UPDATE Accounts
                SET NormalizedName = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(
                    LOWER(Name COLLATE Latin1_General_100_BIN2),
                    N'č', N'c'), N'ć', N'c'), N'š', N's'), N'ž', N'z'), N'đ', N'd'), N'dj', N'd');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Accounts SET NormalizedName = UPPER(Name);");
        }
    }
}
