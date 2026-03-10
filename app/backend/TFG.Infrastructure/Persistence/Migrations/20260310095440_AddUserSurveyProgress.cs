using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSurveyProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "user_survey_progress",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    survey_id = table.Column<int>(type: "int", nullable: false),
                    current_index = table.Column<int>(type: "int", nullable: false),
                    is_finished = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    current_order = table.Column<string>(type: "longtext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_survey_progress", x => new { x.user_id, x.survey_id });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_survey_progress");
        }
    }
}
