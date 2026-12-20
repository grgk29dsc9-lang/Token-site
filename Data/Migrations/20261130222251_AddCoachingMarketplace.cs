using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Clutchova.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCoachingMarketplace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CoachingCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoachingCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CoachingCategories_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CoachingSpecializations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CoachingCategoryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoachingSpecializations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CoachingSpecializations_CoachingCategories_CoachingCategoryId",
                        column: x => x.CoachingCategoryId,
                        principalTable: "CoachingCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CoachApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CoachingSpecializationId = table.Column<int>(type: "int", nullable: false),
                    GamingUsername = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Experience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ProofUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    HourlyRate = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AdminNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoachApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CoachApplications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CoachApplications_CoachingSpecializations_CoachingSpecializationId",
                        column: x => x.CoachingSpecializationId,
                        principalTable: "CoachingSpecializations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Games",
                columns: new[] { "Id", "Description", "Icon", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, "", "🎮", true, "Fortnite" },
                    { 2, "", "🎯", true, "Call of Duty" },
                    { 3, "", "📱", true, "Call of Duty: Mobile" },
                    { 4, "", "⚡", true, "Valorant" },
                    { 5, "", "⚽", true, "EA Sports FC" },
                    { 6, "", "🚗", true, "Rocket League" },
                    { 7, "", "🏆", true, "Counter-Strike 2" }
                });

            migrationBuilder.InsertData(
                table: "CoachingCategories",
                columns: new[] { "Id", "GameId", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, 1, true, "Battle Royale (Competitive)" },
                    { 2, 1, true, "Creative" },
                    { 3, 1, true, "Zero Build" },
                    { 4, 2, true, "Multiplayer" },
                    { 5, 2, true, "Warzone" },
                    { 6, 3, true, "Multiplayer" },
                    { 7, 3, true, "Battle Royale" },
                    { 8, 4, true, "Competitive" },
                    { 9, 5, true, "Ultimate Team" },
                    { 10, 5, true, "Competitive" },
                    { 11, 6, true, "Competitive" },
                    { 12, 6, true, "Mechanics" },
                    { 13, 7, true, "Competitive" }
                });

            migrationBuilder.InsertData(
                table: "CoachingSpecializations",
                columns: new[] { "Id", "CoachingCategoryId", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, 1, true, "Fighter" },
                    { 2, 1, true, "IGL" },
                    { 3, 1, true, "VOD Review" },
                    { 4, 1, true, "Tournament Preparation" },
                    { 5, 1, true, "Endgame Strategies" },
                    { 6, 2, true, "Zone Wars" },
                    { 7, 2, true, "Box Fights" },
                    { 8, 2, true, "Pillars" },
                    { 9, 2, true, "Realistics" },
                    { 10, 2, true, "Build Fights" },
                    { 11, 2, true, "Piece Control" },
                    { 12, 2, true, "Aim and Mechanics" },
                    { 13, 3, true, "Competitive Zero Build" },
                    { 14, 3, true, "Aim and Positioning" },
                    { 15, 3, true, "Movement and Rotations" },
                    { 16, 4, true, "Ranked" },
                    { 17, 4, true, "Movement" },
                    { 18, 4, true, "Sniping" },
                    { 19, 4, true, "Aim and Gunskill" },
                    { 20, 5, true, "Battle Royale" },
                    { 21, 5, true, "Competitive" },
                    { 22, 5, true, "Rotations" },
                    { 23, 5, true, "Movement" },
                    { 24, 6, true, "Ranked" },
                    { 25, 6, true, "Gunsmith" },
                    { 26, 6, true, "Movement" },
                    { 27, 6, true, "Aim and Gunskill" },
                    { 28, 7, true, "Competitive" },
                    { 29, 7, true, "Movement" },
                    { 30, 7, true, "Positioning" },
                    { 31, 8, true, "Ranked" },
                    { 32, 8, true, "Aim" },
                    { 33, 8, true, "Agents" },
                    { 34, 8, true, "Utility" },
                    { 35, 8, true, "Game Sense" },
                    { 36, 8, true, "IGL" },
                    { 37, 9, true, "Rivals" },
                    { 38, 9, true, "Champions" },
                    { 39, 9, true, "Defending" },
                    { 40, 9, true, "Attacking" },
                    { 41, 9, true, "Formations" },
                    { 42, 10, true, "Tactics" },
                    { 43, 10, true, "Skill Moves" },
                    { 44, 11, true, "1v1" },
                    { 45, 11, true, "2v2" },
                    { 46, 11, true, "3v3" },
                    { 47, 11, true, "Rotations" },
                    { 48, 12, true, "Freestyle" },
                    { 49, 12, true, "Aerial Mechanics" },
                    { 50, 12, true, "Dribbling" },
                    { 51, 13, true, "Premier" },
                    { 52, 13, true, "FACEIT" },
                    { 53, 13, true, "Aim" },
                    { 54, 13, true, "Utility" },
                    { 55, 13, true, "IGL" },
                    { 56, 13, true, "Team Strategies" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CoachApplications_CoachingSpecializationId",
                table: "CoachApplications",
                column: "CoachingSpecializationId");

            migrationBuilder.CreateIndex(
                name: "IX_CoachApplications_UserId_CoachingSpecializationId",
                table: "CoachApplications",
                columns: new[] { "UserId", "CoachingSpecializationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoachingCategories_GameId_Name",
                table: "CoachingCategories",
                columns: new[] { "GameId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoachingSpecializations_CoachingCategoryId_Name",
                table: "CoachingSpecializations",
                columns: new[] { "CoachingCategoryId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoachApplications");

            migrationBuilder.DropTable(
                name: "CoachingSpecializations");

            migrationBuilder.DropTable(
                name: "CoachingCategories");

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Games",
                keyColumn: "Id",
                keyValue: 7);
        }
    }
}
