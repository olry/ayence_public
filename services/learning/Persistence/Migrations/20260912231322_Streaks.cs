using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ayence.Learning.Persistence.Migrations
{
    public partial class Streaks : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Days",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Reviews = table.Column<int>(type: "integer", nullable: false),
                    DueLeft = table.Column<int>(type: "integer", nullable: false),
                    Kept = table.Column<bool>(type: "boolean", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Days", x => new { x.UserId, x.Day });
                });

            migrationBuilder.CreateTable(
                name: "Streaks",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Current = table.Column<int>(type: "integer", nullable: false),
                    Best = table.Column<int>(type: "integer", nullable: false),
                    Reserves = table.Column<int>(type: "integer", nullable: false),
                    ReserveRefillOn = table.Column<DateOnly>(type: "date", nullable: false),
                    LastReconciled = table.Column<DateOnly>(type: "date", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    RestUsed = table.Column<int>(type: "integer", nullable: false),
                    WeeklyTarget = table.Column<int>(type: "integer", nullable: false),
                    PausedFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    PausedUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    LastCovered = table.Column<DateOnly>(type: "date", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Streaks", x => x.UserId);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Days");

            migrationBuilder.DropTable(
                name: "Streaks");
        }
    }
}
