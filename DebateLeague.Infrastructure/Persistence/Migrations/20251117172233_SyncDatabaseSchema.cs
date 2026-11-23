using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncDatabaseSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_DebateRounds_DebateRoundId",
                table: "Messages");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_DebateRounds_DebateRoundId",
                table: "Messages",
                column: "DebateRoundId",
                principalTable: "DebateRounds",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_DebateRounds_DebateRoundId",
                table: "Messages");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_DebateRounds_DebateRoundId",
                table: "Messages",
                column: "DebateRoundId",
                principalTable: "DebateRounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
