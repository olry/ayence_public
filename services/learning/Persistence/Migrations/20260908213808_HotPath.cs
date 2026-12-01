using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ayence.Learning.Persistence.Migrations
{
    public partial class HotPath : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_States_UserId_Due",
                table: "States",
                columns: new[] { "UserId", "Due" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_States_UserId_Due",
                table: "States");
        }
    }
}
