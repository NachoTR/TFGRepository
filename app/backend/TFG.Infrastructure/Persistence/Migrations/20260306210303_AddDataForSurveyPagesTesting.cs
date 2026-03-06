using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDataForSurveyPagesTesting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_original_audio_survey",
                table: "survey");

            migrationBuilder.DropIndex(
                name: "IX_survey_original_audio_id",
                table: "survey");

            migrationBuilder.DropColumn(
                name: "original_audio_id",
                table: "survey");

            migrationBuilder.InsertData(
                table: "musical_genre",
                columns: new[] { "id", "musical_genre_name" },
                values: new object[] { 4, "Flamenco" });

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "audio",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "audio",
                keyColumn: "id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "audio",
                keyColumn: "id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "audio",
                keyColumn: "id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "audio",
                keyColumn: "id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "room",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "room",
                keyColumn: "id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "room",
                keyColumn: "id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "room",
                keyColumn: "id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "survey",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "musical_genre",
                keyColumn: "id",
                keyValue: 4);

            migrationBuilder.AddColumn<int>(
                name: "original_audio_id",
                table: "survey",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_survey_original_audio_id",
                table: "survey",
                column: "original_audio_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_original_audio_survey",
                table: "survey",
                column: "original_audio_id",
                principalTable: "audio",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
