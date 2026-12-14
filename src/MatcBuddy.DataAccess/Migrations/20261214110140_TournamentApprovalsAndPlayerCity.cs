using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatcBuddy.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class TournamentApprovalsAndPlayerCity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tournaments_StadiumId",
                table: "Tournaments");

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "TournamentTeams",
                type: "bit",
                nullable: false,
                // Mevcut kayıtlar onaylı sayılır (onay akışından önce eklenmişlerdi)
                defaultValue: true);

            migrationBuilder.AddColumn<byte>(
                name: "StadiumApproval",
                table: "Tournaments",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<string>(
                name: "StadiumRejectReason",
                table: "Tournaments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Players",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_StadiumId_StadiumApproval",
                table: "Tournaments",
                columns: new[] { "StadiumId", "StadiumApproval" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tournaments_StadiumId_StadiumApproval",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "TournamentTeams");

            migrationBuilder.DropColumn(
                name: "StadiumApproval",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "StadiumRejectReason",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "City",
                table: "Players");

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_StadiumId",
                table: "Tournaments",
                column: "StadiumId");
        }
    }
}
