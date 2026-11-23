using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUnusedDebateFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DebateRounds_Users_WinnerId",
                table: "DebateRounds");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_DebateRounds_WinnerId",
                table: "DebateRounds");

            migrationBuilder.DropColumn(
                name: "Result",
                table: "DebateRounds");

            migrationBuilder.DropColumn(
                name: "WinnerId",
                table: "DebateRounds");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Result",
                table: "DebateRounds",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "WinnerId",
                table: "DebateRounds",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DebateRoundId = table.Column<int>(type: "INTEGER", nullable: false),
                    Content = table.Column<string>(type: "TEXT", nullable: false),
                    GivenAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Topic = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Questions_DebateRounds_DebateRoundId",
                        column: x => x.DebateRoundId,
                        principalTable: "DebateRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DebateRounds_WinnerId",
                table: "DebateRounds",
                column: "WinnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_DebateRoundId",
                table: "Questions",
                column: "DebateRoundId");

            migrationBuilder.AddForeignKey(
                name: "FK_DebateRounds_Users_WinnerId",
                table: "DebateRounds",
                column: "WinnerId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
