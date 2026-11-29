using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTeacherAncillaryDutyFilteredUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TeacherAncillaryDuties_TeacherAssignmentID_TermID_AncillaryDutyID",
                table: "TeacherAncillaryDuties");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAncillaryDuties_TeacherAssignmentID_TermID_AncillaryDutyID",
                table: "TeacherAncillaryDuties",
                columns: new[] { "TeacherAssignmentID", "TermID", "AncillaryDutyID" },
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TeacherAncillaryDuties_TeacherAssignmentID_TermID_AncillaryDutyID",
                table: "TeacherAncillaryDuties");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAncillaryDuties_TeacherAssignmentID_TermID_AncillaryDutyID",
                table: "TeacherAncillaryDuties",
                columns: new[] { "TeacherAssignmentID", "TermID", "AncillaryDutyID" },
                unique: true);
        }
    }
}
