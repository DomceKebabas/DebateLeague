using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIndividualEvaluation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IndividualEvaluations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DebateRoundId = table.Column<int>(type: "INTEGER", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ContentScore = table.Column<int>(type: "INTEGER", nullable: false),
                    StructureScore = table.Column<int>(type: "INTEGER", nullable: false),
                    StyleScore = table.Column<int>(type: "INTEGER", nullable: false),
                    TeamworkScore = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalScore = table.Column<int>(type: "INTEGER", nullable: false),
                    ContentFeedback = table.Column<string>(type: "TEXT", nullable: false),
                    StructureFeedback = table.Column<string>(type: "TEXT", nullable: false),
                    StyleFeedback = table.Column<string>(type: "TEXT", nullable: false),
                    TeamworkFeedback = table.Column<string>(type: "TEXT", nullable: false),
                    Strengths = table.Column<string>(type: "TEXT", nullable: false),
                    ImprovementAreas = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndividualEvaluations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IndividualEvaluations_DebateRounds_DebateRoundId",
                        column: x => x.DebateRoundId,
                        principalTable: "DebateRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IndividualEvaluations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IndividualEvaluations_DebateRoundId",
                table: "IndividualEvaluations",
                column: "DebateRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_IndividualEvaluations_UserId",
                table: "IndividualEvaluations",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IndividualEvaluations");
        }
    }
}
