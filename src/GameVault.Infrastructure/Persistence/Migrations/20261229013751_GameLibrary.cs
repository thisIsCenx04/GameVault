using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameVault.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GameLibrary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "games",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_games", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "game_installations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    game_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    directory = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_installations", x => x.id);
                    table.ForeignKey(
                        name: "FK_game_installations_games_game_id",
                        column: x => x.game_id,
                        principalTable: "games",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "game_executables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    installation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    path = table.Column<string>(type: "TEXT", nullable: false),
                    path_key = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_executables", x => x.id);
                    table.ForeignKey(
                        name: "FK_game_executables_game_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "game_installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_game_executables_installation_id",
                table: "game_executables",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "IX_game_executables_path_key",
                table: "game_executables",
                column: "path_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_game_installations_game_id",
                table: "game_installations",
                column: "game_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "game_executables");

            migrationBuilder.DropTable(
                name: "game_installations");

            migrationBuilder.DropTable(
                name: "games");
        }
    }
}
