using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTurnEntityFixed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "isSkipped",
                table: "Turns",
                newName: "IsSkipped");

            migrationBuilder.RenameColumn(
                name: "StartDate",
                table: "Turns",
                newName: "TurnStartedAt");

            migrationBuilder.RenameColumn(
                name: "IsComplete",
                table: "Turns",
                newName: "IsCompleted");

            migrationBuilder.RenameColumn(
                name: "EndDate",
                table: "Turns",
                newName: "TurnExpiresAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "IsSkipped",
                table: "Turns",
                newName: "isSkipped");

            migrationBuilder.RenameColumn(
                name: "TurnStartedAt",
                table: "Turns",
                newName: "StartDate");

            migrationBuilder.RenameColumn(
                name: "TurnExpiresAt",
                table: "Turns",
                newName: "EndDate");

            migrationBuilder.RenameColumn(
                name: "IsCompleted",
                table: "Turns",
                newName: "IsComplete");
        }
    }
}
