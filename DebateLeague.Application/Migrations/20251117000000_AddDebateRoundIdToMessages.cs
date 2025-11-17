using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Application.Migrations
{
    /// <inheritdoc />
    public partial class AddDebateRoundIdToMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DebateRoundId",
                table: "Messages",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_DebateRoundId",
                table: "Messages",
                column: "DebateRoundId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_DebateRounds_DebateRoundId",
                table: "Messages",
                column: "DebateRoundId",
                principalTable: "DebateRounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_DebateRounds_DebateRoundId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_DebateRoundId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "DebateRoundId",
                table: "Messages");
        }
    }
}
