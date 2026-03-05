using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyRelatedEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "room",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    trmid = table.Column<decimal>(type: "decimal(4,4)", nullable: false),
                    gmid = table.Column<decimal>(type: "decimal(4,4)", nullable: false),
                    lf = table.Column<decimal>(type: "decimal(4,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room", x => x.id);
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
                        name: "fk_room_audio",
                        column: x => x.room_id,
                        principalTable: "room",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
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
                    musical_genre_id = table.Column<int>(type: "int", nullable: false),
                    original_audio_id = table.Column<int>(type: "int", nullable: false)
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
                    table.ForeignKey(
                        name: "fk_original_audio_survey",
                        column: x => x.original_audio_id,
                        principalTable: "audio",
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
                    started_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    completed_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_survey", x => new { x.user_id, x.survey_id });
                    table.ForeignKey(
                        name: "fk_survey_user_survey",
                        column: x => x.survey_id,
                        principalTable: "survey",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_user_survey",
                        column: x => x.user_id,
                        principalTable: "user",
                        principalColumn: "id",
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
                        name: "fk_user_survey_user_survey_ranking",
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
                        name: "fk_user_survey_user_survey_snapshot",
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

            migrationBuilder.CreateIndex(
                name: "IX_audio_room_id",
                table: "audio",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "IX_audio_survey_id",
                table: "audio",
                column: "survey_id");

            migrationBuilder.CreateIndex(
                name: "IX_survey_musical_genre_id",
                table: "survey",
                column: "musical_genre_id");

            migrationBuilder.CreateIndex(
                name: "IX_survey_original_audio_id",
                table: "survey",
                column: "original_audio_id",
                unique: true);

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

            migrationBuilder.AddForeignKey(
                name: "fk_audio_survey",
                table: "audio",
                column: "survey_id",
                principalTable: "survey",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_audio_survey",
                table: "audio");

            migrationBuilder.DropTable(
                name: "user_survey_ranking");

            migrationBuilder.DropTable(
                name: "user_survey_snapshot_musical_genre");

            migrationBuilder.DropTable(
                name: "user_survey_snapshot");

            migrationBuilder.DropTable(
                name: "user_survey");

            migrationBuilder.DropTable(
                name: "survey");

            migrationBuilder.DropTable(
                name: "audio");

            migrationBuilder.DropTable(
                name: "room");
        }
    }
}
