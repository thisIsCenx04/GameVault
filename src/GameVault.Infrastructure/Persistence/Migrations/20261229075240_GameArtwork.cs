using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameVault.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GameArtwork : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "banner_path",
                table: "games",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "cover_path",
                table: "games",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "logo_path",
                table: "games",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "banner_path",
                table: "games");

            migrationBuilder.DropColumn(
                name: "cover_path",
                table: "games");

            migrationBuilder.DropColumn(
                name: "logo_path",
                table: "games");
        }
    }
}
