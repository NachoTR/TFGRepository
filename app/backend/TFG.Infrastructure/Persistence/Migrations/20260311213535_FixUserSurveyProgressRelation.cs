using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixUserSurveyProgressRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.AlterColumn<string>(
               name: "user_id",
               table: "user_survey_progress",
               type: "char(36)",
               nullable: false,
               oldClrType: typeof(string),
               oldType: "char(36)",
               oldNullable: true)
               .Annotation("MySql:CharSet", "ascii")
               .Annotation("Relational:Collation", "ascii_general_ci");


            migrationBuilder.AlterColumn<int>(
                name: "survey_id",
                table: "user_survey_progress",
                nullable: false,
                oldClrType: typeof(int),
                oldNullable: true);

            
            migrationBuilder.AddForeignKey(
                name: "fk_progress_user_survey",
                table: "user_survey_progress",
                columns: new[] { "user_id", "survey_id" },
                principalTable: "user_survey",
                principalColumns: new[] { "user_id", "survey_id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

          
            migrationBuilder.DropForeignKey(
                name: "fk_progress_user_survey",
                table: "user_survey_progress");

           
            migrationBuilder.AlterColumn<int>(
                name: "survey_id",
                table: "user_survey_progress",
                nullable: true,
                oldClrType: typeof(int));


            migrationBuilder.AlterColumn<string>(
                name: "user_id",
                table: "user_survey_progress",
                type: "char(36)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "char(36)")
                .OldAnnotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("Relational:Collation", "utf8mb4_unicode_ci");

        }
    }
}
