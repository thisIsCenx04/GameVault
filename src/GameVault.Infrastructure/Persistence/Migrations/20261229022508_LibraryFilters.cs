using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameVault.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LibraryFilters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "games",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "platform_key",
                table: "game_installations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "genres",
                columns: table => new
                {
                    key = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_genres", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "platforms",
                columns: table => new
                {
                    key = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platforms", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "game_genres",
                columns: table => new
                {
                    game_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    genre_key = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_genres", x => new { x.game_id, x.genre_key });
                    table.ForeignKey(
                        name: "FK_game_genres_games_game_id",
                        column: x => x.game_id,
                        principalTable: "games",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_game_genres_genres_genre_key",
                        column: x => x.genre_key,
                        principalTable: "genres",
                        principalColumn: "key",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_game_installations_platform_key",
                table: "game_installations",
                column: "platform_key");

            migrationBuilder.CreateIndex(
                name: "IX_game_genres_genre_key",
                table: "game_genres",
                column: "genre_key");

            migrationBuilder.AddForeignKey(
                name: "FK_game_installations_platforms_platform_key",
                table: "game_installations",
                column: "platform_key",
                principalTable: "platforms",
                principalColumn: "key",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_game_installations_platforms_platform_key",
                table: "game_installations");

            migrationBuilder.DropTable(
                name: "game_genres");

            migrationBuilder.DropTable(
                name: "platforms");

            migrationBuilder.DropTable(
                name: "genres");

            migrationBuilder.DropIndex(
                name: "IX_game_installations_platform_key",
                table: "game_installations");

            migrationBuilder.DropColumn(
                name: "status",
                table: "games");

            migrationBuilder.DropColumn(
                name: "platform_key",
                table: "game_installations");
        }
    }
}
