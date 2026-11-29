using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddPreferredSubjectTeacherIsActive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PreferredSubjectTeachers_SchoolYearID_Department_GradeLevel_SubjectID",
                table: "PreferredSubjectTeachers");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "PreferredSubjectTeachers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_PreferredSubjectTeachers_SchoolYearID_Department_GradeLevel_SubjectID",
                table: "PreferredSubjectTeachers",
                columns: new[] { "SchoolYearID", "Department", "GradeLevel", "SubjectID" },
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PreferredSubjectTeachers_SchoolYearID_Department_GradeLevel_SubjectID",
                table: "PreferredSubjectTeachers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "PreferredSubjectTeachers");

            migrationBuilder.CreateIndex(
                name: "IX_PreferredSubjectTeachers_SchoolYearID_Department_GradeLevel_SubjectID",
                table: "PreferredSubjectTeachers",
                columns: new[] { "SchoolYearID", "Department", "GradeLevel", "SubjectID" },
                unique: true);
        }
    }
}
