using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "musical_genre",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    musical_genre_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_musical_genre", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "room",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    trmid = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    gmid = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    lf = table.Column<decimal>(type: "decimal(6,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "survey",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    title = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    musical_genre_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_survey", x => x.id);
                    table.ForeignKey(
                        name: "FK_survey_musical_genre_musical_genre_id",
                        column: x => x.musical_genre_id,
                        principalTable: "musical_genre",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_info",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    preferred_language = table.Column<string>(type: "varchar(2)", maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    annual_concert_attendance = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    listening_method = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("user_id", x => x.user_id);
                    table.CheckConstraint("chk_user_info_annual_concert_attendance", "`annual_concert_attendance` IN ('zero','one_to_two','three_to_five','more_than_five')");
                    table.CheckConstraint("chk_user_info_listening_method", "`listening_method` IS NULL OR `listening_method` IN ('headphones','external_speakers','other')");
                    table.CheckConstraint("chk_user_info_preferred_language", "`preferred_language` IN ('en','es')");
                    table.ForeignKey(
                        name: "fk_user_info_user",
                        column: x => x.user_id,
                        principalTable: "user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "audio",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    room_id = table.Column<int>(type: "int", nullable: true),
                    file_path = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_original = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audio", x => x.id);
                    table.CheckConstraint("ck_audio_room_processed", "(is_original = 1 AND room_id IS NULL) OR (is_original = 0 AND room_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_audio_survey",
                        column: x => x.survey_id,
                        principalTable: "survey",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_room_audio",
                        column: x => x.room_id,
                        principalTable: "room",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_survey",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    started_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    completed_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_survey", x => new { x.user_id, x.survey_id });
                    table.ForeignKey(
                        name: "fk_user_survey_survey",
                        column: x => x.survey_id,
                        principalTable: "survey",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_survey_user",
                        column: x => x.user_id,
                        principalTable: "user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_info_musical_genre",
                columns: table => new
                {
                    musical_genre_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_info_musical_genre", x => new { x.musical_genre_id, x.user_id });
                    table.ForeignKey(
                        name: "FK_user_info_musical_genre_musical_genre_musical_genre_id",
                        column: x => x.musical_genre_id,
                        principalTable: "musical_genre",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_info_musical_genre_user_info_user_id",
                        column: x => x.user_id,
                        principalTable: "user_info",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_survey_progress",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    is_finished = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    started_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    bottom = table.Column<int>(type: "int", nullable: false),
                    history = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    initial_order = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    iteration = table.Column<int>(type: "int", nullable: false),
                    loser_ab = table.Column<int>(type: "int", nullable: false),
                    loser_cd = table.Column<int>(type: "int", nullable: false),
                    mid1 = table.Column<int>(type: "int", nullable: false),
                    mid2 = table.Column<int>(type: "int", nullable: false),
                    top = table.Column<int>(type: "int", nullable: false),
                    winner_ab = table.Column<int>(type: "int", nullable: false),
                    winner_cd = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_survey_progress", x => new { x.user_id, x.survey_id });
                    table.ForeignKey(
                        name: "fk_progress_user_survey",
                        columns: x => new { x.user_id, x.survey_id },
                        principalTable: "user_survey",
                        principalColumns: new[] { "user_id", "survey_id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_survey_ranking",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    audio_id = table.Column<int>(type: "int", nullable: false),
                    position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_survey_ranking", x => new { x.user_id, x.survey_id, x.audio_id });
                    table.ForeignKey(
                        name: "fk_audio_user_survey_ranking",
                        column: x => x.audio_id,
                        principalTable: "audio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ranking_user_survey",
                        columns: x => new { x.user_id, x.survey_id },
                        principalTable: "user_survey",
                        principalColumns: new[] { "user_id", "survey_id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_survey_snapshot",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    annual_concert_attendance = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    listening_method = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_survey_snapshot", x => new { x.user_id, x.survey_id });
                    table.ForeignKey(
                        name: "fk_snapshot_user_survey",
                        columns: x => new { x.user_id, x.survey_id },
                        principalTable: "user_survey",
                        principalColumns: new[] { "user_id", "survey_id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_survey_snapshot_musical_genre",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    musical_genre_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_survey_snapshot_musical_genre", x => new { x.user_id, x.survey_id, x.musical_genre_id });
                    table.ForeignKey(
                        name: "fk_musical_genre_user_survey_snapshot_musical_genre",
                        column: x => x.musical_genre_id,
                        principalTable: "musical_genre",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_survey_snapshot_user_survey_snapshot_musical_genre",
                        columns: x => new { x.user_id, x.survey_id },
                        principalTable: "user_survey_snapshot",
                        principalColumns: new[] { "user_id", "survey_id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "musical_genre",
                columns: new[] { "id", "musical_genre_name" },
                values: new object[,]
                {
                    { 1, "Rock" },
                    { 2, "Pop" },
                    { 3, "Jazz" },
                    { 4, "Flamenco" }
                });

            migrationBuilder.InsertData(
                table: "room",
                columns: new[] { "id", "gmid", "lf", "name", "trmid" },
                values: new object[,]
                {
                    { 1, 8.5m, 0.24m, "Parainfo", 1.19m },
                    { 2, 13.5m, 0.18m, "Lonja", 3.08m },
                    { 3, 6m, 0.18m, "Torrent", 1.87m },
                    { 4, -2m, 0.01m, "Teatro", 0.35m }
                });

            migrationBuilder.InsertData(
                table: "survey",
                columns: new[] { "id", "musical_genre_id", "title" },
                values: new object[] { 1, 4, "Flamenco 1" });

            migrationBuilder.InsertData(
                table: "audio",
                columns: new[] { "id", "file_path", "is_original", "room_id", "survey_id" },
                values: new object[,]
                {
                    { 1, "flamenco-1/original.mp3", true, null, 1 },
                    { 2, "flamenco-1/processed/lonja.mp3", false, 2, 1 },
                    { 3, "flamenco-1/processed/parainfo.mp3", false, 1, 1 },
                    { 4, "flamenco-1/processed/teatro.mp3", false, 4, 1 },
                    { 5, "flamenco-1/processed/torrent.mp3", false, 3, 1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_audio_room_id",
                table: "audio",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "IX_audio_survey_id",
                table: "audio",
                column: "survey_id");

            migrationBuilder.CreateIndex(
                name: "uq_musical_genre_name",
                table: "musical_genre",
                column: "musical_genre_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_survey_musical_genre_id",
                table: "survey",
                column: "musical_genre_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_info_musical_genre_user_id",
                table: "user_info_musical_genre",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_survey_survey_id",
                table: "user_survey",
                column: "survey_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_survey_ranking_audio_id",
                table: "user_survey_ranking",
                column: "audio_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_survey_snapshot_musical_genre_musical_genre_id",
                table: "user_survey_snapshot_musical_genre",
                column: "musical_genre_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_info_musical_genre");

            migrationBuilder.DropTable(
                name: "user_survey_progress");

            migrationBuilder.DropTable(
                name: "user_survey_ranking");

            migrationBuilder.DropTable(
                name: "user_survey_snapshot_musical_genre");

            migrationBuilder.DropTable(
                name: "user_info");

            migrationBuilder.DropTable(
                name: "audio");

            migrationBuilder.DropTable(
                name: "user_survey_snapshot");

            migrationBuilder.DropTable(
                name: "room");

            migrationBuilder.DropTable(
                name: "user_survey");

            migrationBuilder.DropTable(
                name: "survey");

            migrationBuilder.DropTable(
                name: "user");

            migrationBuilder.DropTable(
                name: "musical_genre");
        }
    }
}
