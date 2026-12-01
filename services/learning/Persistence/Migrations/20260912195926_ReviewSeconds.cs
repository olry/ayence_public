using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ayence.Learning.Persistence.Migrations
{
    public partial class ReviewSeconds : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Seconds",
                table: "Reviews",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Seconds",
                table: "Reviews");
        }
    }
}
