using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SUPERMARKETS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIngredientGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IngredientGroupId",
                table: "UserFridge",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GroupId",
                table: "RecipeIngredient",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IngredientGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IngredientGroups_IngredientGroups_ParentId",
                        column: x => x.ParentId,
                        principalTable: "IngredientGroups",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserFridge_IngredientGroupId",
                table: "UserFridge",
                column: "IngredientGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeIngredient_GroupId",
                table: "RecipeIngredient",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_IngredientGroups_ParentId",
                table: "IngredientGroups",
                column: "ParentId");

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeIngredient_IngredientGroups_GroupId",
                table: "RecipeIngredient",
                column: "GroupId",
                principalTable: "IngredientGroups",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserFridge_IngredientGroups_IngredientGroupId",
                table: "UserFridge",
                column: "IngredientGroupId",
                principalTable: "IngredientGroups",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecipeIngredient_IngredientGroups_GroupId",
                table: "RecipeIngredient");

            migrationBuilder.DropForeignKey(
                name: "FK_UserFridge_IngredientGroups_IngredientGroupId",
                table: "UserFridge");

            migrationBuilder.DropTable(
                name: "IngredientGroups");

            migrationBuilder.DropIndex(
                name: "IX_UserFridge_IngredientGroupId",
                table: "UserFridge");

            migrationBuilder.DropIndex(
                name: "IX_RecipeIngredient_GroupId",
                table: "RecipeIngredient");

            migrationBuilder.DropColumn(
                name: "IngredientGroupId",
                table: "UserFridge");

            migrationBuilder.DropColumn(
                name: "GroupId",
                table: "RecipeIngredient");
        }
    }
}
