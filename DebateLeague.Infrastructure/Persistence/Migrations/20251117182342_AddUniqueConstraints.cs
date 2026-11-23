using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebateLeague.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Votes_DebateRoundId",
                table: "Votes");

            migrationBuilder.DropIndex(
                name: "IX_Teams_DebateRoundId",
                table: "Teams");

            migrationBuilder.DropIndex(
                name: "IX_GroupMembers_GroupId",
                table: "GroupMembers");

            migrationBuilder.CreateIndex(
                name: "IX_Votes_DebateRoundId_UserId",
                table: "Votes",
                columns: new[] { "DebateRoundId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_DebateRoundId_IsPro",
                table: "Teams",
                columns: new[] { "DebateRoundId", "IsPro" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GroupMembers_GroupId_UserId",
                table: "GroupMembers",
                columns: new[] { "GroupId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Votes_DebateRoundId_UserId",
                table: "Votes");

            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Teams_DebateRoundId_IsPro",
                table: "Teams");

            migrationBuilder.DropIndex(
                name: "IX_GroupMembers_GroupId_UserId",
                table: "GroupMembers");

            migrationBuilder.CreateIndex(
                name: "IX_Votes_DebateRoundId",
                table: "Votes",
                column: "DebateRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_DebateRoundId",
                table: "Teams",
                column: "DebateRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_GroupMembers_GroupId",
                table: "GroupMembers",
                column: "GroupId");
        }
    }
}
