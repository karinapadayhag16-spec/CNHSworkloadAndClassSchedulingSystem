using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class addedtermtoschedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Schedules_TeacherID_TimePeriodID_DayOfWeek",
                table: "Schedules");

            migrationBuilder.AddColumn<int>(
                name: "TermID",
                table: "Schedules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_TeacherID_TimePeriodID_DayOfWeek_TermID",
                table: "Schedules",
                columns: new[] { "TeacherID", "TimePeriodID", "DayOfWeek", "TermID" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Schedules_TeacherID_TimePeriodID_DayOfWeek_TermID",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "TermID",
                table: "Schedules");

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_TeacherID_TimePeriodID_DayOfWeek",
                table: "Schedules",
                columns: new[] { "TeacherID", "TimePeriodID", "DayOfWeek" },
                unique: true);
        }
    }
}
