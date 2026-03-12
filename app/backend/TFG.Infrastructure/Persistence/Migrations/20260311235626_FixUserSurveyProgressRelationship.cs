using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixUserSurveyProgressRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "user_id",
                table: "user_survey_progress",
                type: "char(36)",
                nullable: false,
                collation: "utf8mb4_unicode_ci",
                oldClrType: typeof(Guid),
                oldType: "char(36)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("Relational:Collation", "ascii_general_ci");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "user_id",
                table: "user_survey_progress",
                type: "char(36)",
                nullable: false,
                collation: "ascii_general_ci",
                oldClrType: typeof(Guid),
                oldType: "char(36)",
                oldCollation: "utf8mb4_unicode_ci")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
