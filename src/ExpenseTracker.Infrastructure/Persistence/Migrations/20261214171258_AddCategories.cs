using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCategories : Migration
    {
        /// <summary>
        /// Gives every existing user the predefined categories (US-CAT-01 notes). A name the user
        /// already has is skipped, so running it again adds nothing. The values are written here and
        /// not read from Core: a migration must do the same after the catalog changes.
        /// </summary>
        public const string CopyPredefinedCategoriesSql = """
            INSERT INTO Categories (Id, UserId, Name, NormalizedName, Color, IsArchived)
            SELECT NEWID(), u.Id, p.Name, p.NormalizedName, p.Color, 0
            FROM AspNetUsers AS u
            CROSS JOIN (VALUES
                (N'Food', N'food', '#2E7D32'),
                (N'Fuel', N'fuel', '#E65100'),
                (N'Bills', N'bills', '#1565C0'),
                (N'Housing', N'housing', '#6D4C41'),
                (N'Health', N'health', '#C62828'),
                (N'Clothing', N'clothing', '#6A1B9A'),
                (N'Entertainment', N'entertainment', '#AD1457'),
                (N'Travel', N'travel', '#00796B'),
                (N'Other', N'other', '#546E7A')
            ) AS p (Name, NormalizedName, Color)
            WHERE NOT EXISTS (
                SELECT 1 FROM Categories AS c WHERE c.UserId = u.Id AND c.NormalizedName = p.NormalizedName);
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Color = table.Column<string>(type: "char(7)", unicode: false, fixedLength: true, maxLength: 7, nullable: false),
                    IsArchived = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Categories_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_UserId_NormalizedName",
                table: "Categories",
                columns: new[] { "UserId", "NormalizedName" },
                unique: true);

            migrationBuilder.Sql(CopyPredefinedCategoriesSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
