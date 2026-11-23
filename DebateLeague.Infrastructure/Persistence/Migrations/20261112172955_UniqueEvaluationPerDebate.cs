using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniqueEvaluationPerDebate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Databases created before Phase 2 can contain duplicate evaluations (the old
            // pipeline could evaluate a debate several times). Keep the earliest row per key,
            // the same rule the recompute-stats command uses, so the unique indexes can be built.
            // After migrating an existing database, run `dotnet run -- recompute-stats` once to
            // repair the double-counted player stats.
            migrationBuilder.Sql(
                "DELETE FROM AIResults WHERE Id NOT IN " +
                "(SELECT MIN(Id) FROM AIResults GROUP BY DebateRoundId);");
            migrationBuilder.Sql(
                "DELETE FROM IndividualEvaluations WHERE Id NOT IN " +
                "(SELECT MIN(Id) FROM IndividualEvaluations GROUP BY DebateRoundId, UserId);");

            migrationBuilder.DropIndex(
                name: "IX_IndividualEvaluations_DebateRoundId",
                table: "IndividualEvaluations");

            migrationBuilder.DropIndex(
                name: "IX_AIResults_DebateRoundId",
                table: "AIResults");

            migrationBuilder.CreateIndex(
                name: "IX_IndividualEvaluations_DebateRoundId_UserId",
                table: "IndividualEvaluations",
                columns: new[] { "DebateRoundId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AIResults_DebateRoundId",
                table: "AIResults",
                column: "DebateRoundId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IndividualEvaluations_DebateRoundId_UserId",
                table: "IndividualEvaluations");

            migrationBuilder.DropIndex(
                name: "IX_AIResults_DebateRoundId",
                table: "AIResults");

            migrationBuilder.CreateIndex(
                name: "IX_IndividualEvaluations_DebateRoundId",
                table: "IndividualEvaluations",
                column: "DebateRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_AIResults_DebateRoundId",
                table: "AIResults",
                column: "DebateRoundId");
        }
    }
}
