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
                    name_es = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    name_en = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    NameVa = table.Column<string>(type: "longtext", nullable: false)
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
                    id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    preferred_language = table.Column<string>(type: "varchar(2)", maxLength: 2, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user", x => x.id);
                    table.CheckConstraint("chk_user_preferred_language", "`preferred_language` IN ('en','es','va')");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "survey",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    title_es = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    title_en = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TitleVa = table.Column<string>(type: "longtext", nullable: false)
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
                name: "user_musical_genre",
                columns: table => new
                {
                    musical_genre_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_musical_genre", x => new { x.musical_genre_id, x.user_id });
                    table.ForeignKey(
                        name: "FK_user_musical_genre_musical_genre_musical_genre_id",
                        column: x => x.musical_genre_id,
                        principalTable: "musical_genre",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_musical_genre_user_user_id",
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
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audio", x => x.id);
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
                name: "prediction_log",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    algorithm = table.Column<int>(type: "int", nullable: false),
                    predicted_ranking = table.Column<string>(type: "json", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    actual_ranking = table.Column<string>(type: "json", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    mae = table.Column<double>(type: "double", nullable: false),
                    spearman = table.Column<double>(type: "double", nullable: false),
                    kendall_tau = table.Column<double>(type: "double", nullable: false),
                    top1_correct = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    delta_mae = table.Column<double>(type: "double", nullable: true),
                    timestamp = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prediction_log", x => x.id);
                    table.ForeignKey(
                        name: "fk_prediction_log_survey",
                        column: x => x.survey_id,
                        principalTable: "survey",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prediction_log_user",
                        column: x => x.user_id,
                        principalTable: "user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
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
                        name: "fk_user_user_survey",
                        column: x => x.user_id,
                        principalTable: "user",
                        principalColumn: "id",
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
                    last_selected_audio = table.Column<int>(type: "int", nullable: true),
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
                        name: "fk_user_survey_progress_user_survey",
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
                        name: "fk_user_survey_user_survey_ranking",
                        columns: x => new { x.user_id, x.survey_id },
                        principalTable: "user_survey",
                        principalColumns: new[] { "user_id", "survey_id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "musical_genre",
                columns: new[] { "id", "name_en", "name_es", "NameVa" },
                values: new object[,]
                {
                    { 1, "Flamenco", "Flamenco", "Flamenc" },
                    { 2, "Piano", "Piano", "Piano" },
                    { 3, "Opera", "Ópera", "Òpera" },
                    { 4, "Blues", "Blues", "Blues" },
                    { 5, "Gregorian chant", "Canto Gregoriano", "Cant gregorià" }
                });

            migrationBuilder.InsertData(
                table: "room",
                columns: new[] { "id", "gmid", "lf", "name", "trmid" },
                values: new object[,]
                {
                    { 1, 8.5m, 0.24m, "Paraninfo", 1.19m },
                    { 2, 13.5m, 0.18m, "Lonja", 3.08m },
                    { 3, 6m, 0.18m, "Torrent", 1.87m },
                    { 4, 3.5m, 0.02m, "Principal", 0.49m }
                });

            migrationBuilder.InsertData(
                table: "user",
                columns: new[] { "id", "preferred_language" },
                values: new object[,]
                {
                    { new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), "en" },
                    { new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), "en" }
                });

            migrationBuilder.InsertData(
                table: "survey",
                columns: new[] { "id", "musical_genre_id", "title_en", "title_es", "TitleVa" },
                values: new object[,]
                {
                    { 1, 1, "Flamenco (Relaxed)", "Flamenco (Calmado)", "Flamenc (Relaxat)" },
                    { 2, 1, "Flamenco (Intense)", "Flamenco (Energético)", "Flamenc (Energètic)" },
                    { 3, 2, "Piano (Lively)", "Piano (Animado)", "Piano (Animat)" },
                    { 4, 2, "Piano (Sad)", "Piano (Triste)", "Piano (Trist)" },
                    { 5, 3, "Opera (Soprano solo)", "Ópera (Solo soprano)", "Òpera (Només soprano)" },
                    { 6, 3, "Opera (Accompanied soprano)", "Ópera (Soprano acompañada)", "Òpera (Soprano amb acompanyament)" },
                    { 7, 4, "Blues (Harmonica solo)", "Blues (Solo armónica)", "Blues (Solo harmònica)" },
                    { 8, 4, "Blues (Voice + Guitar)", "Blues (Voz + Guitarra)", "Blues (Veu i guitarra)" },
                    { 9, 5, "Gregorian chant (Male chorus)", "Canto gregoriano (Coro masculino)", "Cant gregorià (Cor masculí)" },
                    { 10, 5, "Gregorian chant (Child)", "Canto gregoriano (Niño)", "Cant gregorià (Xiquet)" }
                });

            migrationBuilder.InsertData(
                table: "audio",
                columns: new[] { "id", "file_path", "room_id", "survey_id" },
                values: new object[,]
                {
                    { 1, "flamenco-relaxed/1.mp3", 1, 1 },
                    { 2, "flamenco-relaxed/2.mp3", 2, 1 },
                    { 3, "flamenco-relaxed/3.mp3", 3, 1 },
                    { 4, "flamenco-relaxed/4.mp3", 4, 1 },
                    { 5, "flamenco-intense/2.mp3", 1, 2 },
                    { 6, "flamenco-intense/3.mp3", 2, 2 },
                    { 7, "flamenco-intense/4.mp3", 3, 2 },
                    { 8, "flamenco-intense/1.mp3", 4, 2 },
                    { 9, "piano-happy/1.mp3", 1, 3 },
                    { 10, "piano-happy/4.mp3", 2, 3 },
                    { 11, "piano-happy/2.mp3", 3, 3 },
                    { 12, "piano-happy/3.mp3", 4, 3 },
                    { 13, "piano-sad/4.mp3", 1, 4 },
                    { 14, "piano-sad/3.mp3", 2, 4 },
                    { 15, "piano-sad/1.mp3", 3, 4 },
                    { 16, "piano-sad/2.mp3", 4, 4 },
                    { 17, "opera-solo/4.mp3", 1, 5 },
                    { 18, "opera-solo/2.mp3", 2, 5 },
                    { 19, "opera-solo/3.mp3", 3, 5 },
                    { 20, "opera-solo/1.mp3", 4, 5 },
                    { 21, "opera-accompagnato/3.mp3", 1, 6 },
                    { 22, "opera-accompagnato/1.mp3", 2, 6 },
                    { 23, "opera-accompagnato/4.mp3", 3, 6 },
                    { 24, "opera-accompagnato/2.mp3", 4, 6 },
                    { 25, "blues-harmonica/2.mp3", 1, 7 },
                    { 26, "blues-harmonica/1.mp3", 2, 7 },
                    { 27, "blues-harmonica/3.mp3", 3, 7 },
                    { 28, "blues-harmonica/4.mp3", 4, 7 },
                    { 29, "blues-voice-guitar/4.mp3", 1, 8 },
                    { 30, "blues-voice-guitar/3.mp3", 2, 8 },
                    { 31, "blues-voice-guitar/2.mp3", 3, 8 },
                    { 32, "blues-voice-guitar/1.mp3", 4, 8 },
                    { 33, "gregorian-male/1.mp3", 1, 9 },
                    { 34, "gregorian-male/3.mp3", 2, 9 },
                    { 35, "gregorian-male/2.mp3", 3, 9 },
                    { 36, "gregorian-male/4.mp3", 4, 9 },
                    { 37, "gregorian-female/2.mp3", 1, 10 },
                    { 38, "gregorian-female/3.mp3", 2, 10 },
                    { 39, "gregorian-female/4.mp3", 3, 10 },
                    { 40, "gregorian-female/1.mp3", 4, 10 }
                });

            migrationBuilder.InsertData(
                table: "user_survey",
                columns: new[] { "survey_id", "user_id", "completed_at", "started_at" },
                values: new object[,]
                {
                    { 1, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 2, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 3, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 4, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 5, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 6, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 7, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 8, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 9, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 10, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), null, null },
                    { 1, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 2, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 3, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 4, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 5, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 6, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 7, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 8, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 9, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null },
                    { 10, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), null, null }
                });

            migrationBuilder.InsertData(
                table: "user_survey_ranking",
                columns: new[] { "audio_id", "survey_id", "user_id", "position" },
                values: new object[,]
                {
                    { 1, 1, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 2, 1, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 3, 1, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 4, 1, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 5, 2, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 6, 2, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 7, 2, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 8, 2, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 9, 3, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 10, 3, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 11, 3, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 12, 3, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 13, 4, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 14, 4, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 15, 4, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 16, 4, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 17, 5, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 18, 5, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 19, 5, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 20, 5, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 21, 6, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 22, 6, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 23, 6, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 24, 6, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 25, 7, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 26, 7, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 27, 7, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 28, 7, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 29, 8, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 30, 8, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 31, 8, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 32, 8, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 33, 9, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 34, 9, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 35, 9, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 36, 9, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 37, 10, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3 },
                    { 38, 10, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2 },
                    { 39, 10, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1 },
                    { 40, 10, new Guid("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4 },
                    { 1, 1, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 2, 1, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 3, 1, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 4, 1, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 5, 2, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 6, 2, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 7, 2, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 8, 2, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 9, 3, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 10, 3, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 11, 3, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 12, 3, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 13, 4, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 14, 4, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 15, 4, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 16, 4, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 17, 5, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 18, 5, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 19, 5, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 20, 5, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 21, 6, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 22, 6, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 23, 6, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 24, 6, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 25, 7, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 26, 7, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 27, 7, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 28, 7, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 29, 8, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 30, 8, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 31, 8, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 32, 8, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 33, 9, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 34, 9, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 35, 9, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 36, 9, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 },
                    { 37, 10, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3 },
                    { 38, 10, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1 },
                    { 39, 10, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2 },
                    { 40, 10, new Guid("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4 }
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
                column: "name_es",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_prediction_log_survey_algo_ts",
                table: "prediction_log",
                columns: new[] { "survey_id", "algorithm", "timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_prediction_log_user_survey_algo",
                table: "prediction_log",
                columns: new[] { "user_id", "survey_id", "algorithm" });

            migrationBuilder.CreateIndex(
                name: "IX_survey_musical_genre_id",
                table: "survey",
                column: "musical_genre_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_musical_genre_user_id",
                table: "user_musical_genre",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_survey_survey_id",
                table: "user_survey",
                column: "survey_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_survey_ranking_audio_id",
                table: "user_survey_ranking",
                column: "audio_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "prediction_log");

            migrationBuilder.DropTable(
                name: "user_musical_genre");

            migrationBuilder.DropTable(
                name: "user_survey_progress");

            migrationBuilder.DropTable(
                name: "user_survey_ranking");

            migrationBuilder.DropTable(
                name: "audio");

            migrationBuilder.DropTable(
                name: "user_survey");

            migrationBuilder.DropTable(
                name: "room");

            migrationBuilder.DropTable(
                name: "survey");

            migrationBuilder.DropTable(
                name: "user");

            migrationBuilder.DropTable(
                name: "musical_genre");
        }
    }
}
