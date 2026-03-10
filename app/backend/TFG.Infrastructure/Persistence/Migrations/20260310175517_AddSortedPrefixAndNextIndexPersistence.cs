using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TFG.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSortedPrefixAndNextIndexPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            
            migrationBuilder.AddColumn<int>(
                name: "next_index",
                table: "user_survey_progress",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "sorted_prefix",
                table: "user_survey_progress",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            
            migrationBuilder.DropColumn(
                name: "current_index",
                table: "user_survey_progress");


        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "next_index",
                table: "user_survey_progress");

            migrationBuilder.DropColumn(
                name: "sorted_prefix",
                table: "user_survey_progress");

            
            migrationBuilder.AddColumn<int>(
                name: "current_index",
                table: "user_survey_progress",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
