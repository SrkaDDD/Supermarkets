using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SUPERMARKETS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MealPlanner_AddInstructions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Instructions",
                table: "Meal",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Instructions",
                table: "Meal");
        }
    }
}
