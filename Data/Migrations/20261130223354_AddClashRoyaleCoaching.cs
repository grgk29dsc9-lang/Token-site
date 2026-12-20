using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Clutchova.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClashRoyaleCoaching : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Games",
                columns: new[] { "Id", "Description", "Icon", "IsActive", "Name" },
                values: new object[] { 8, "", "👑", true, "Clash Royale" });

            migrationBuilder.InsertData(
                table: "CoachingCategories",
                columns: new[] { "Id", "GameId", "IsActive", "Name" },
                values: new object[,]
                {
                    { 14, 8, true, "Competitive" },
                    { 15, 8, true, "Deck Strategy" }
                });

            migrationBuilder.InsertData(
                table: "CoachingSpecializations",
                columns: new[] { "Id", "CoachingCategoryId", "IsActive", "Name" },
                values: new object[,]
                {
                    { 57, 14, true, "Ladder" },
                    { 58, 14, true, "Path of Legends" },
                    { 59, 14, true, "Tournament Preparation" },
                    { 60, 14, true, "Gameplay / VOD Review" },
                    { 61, 15, true, "Deck Building" },
                    { 62, 15, true, "Matchup Analysis" },
                    { 63, 15, true, "Elixir Management" },
                    { 64, 15, true, "Card Cycle" },
                    { 65, 15, true, "Counter-Pushing" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 57);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 58);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 59);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 60);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 61);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 62);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 63);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 64);

            migrationBuilder.DeleteData(
                table: "CoachingSpecializations",
                keyColumn: "Id",
                keyValue: 65);

            migrationBuilder.DeleteData(
                table: "CoachingCategories",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "CoachingCategories",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
