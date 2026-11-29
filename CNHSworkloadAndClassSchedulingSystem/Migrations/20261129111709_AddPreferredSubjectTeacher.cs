using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddPreferredSubjectTeacher : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PreferredSubjectTeachers",
                columns: table => new
                {
                    PreferredSubjectTeacherID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolYearID = table.Column<int>(type: "int", nullable: false),
                    Department = table.Column<int>(type: "int", nullable: false),
                    GradeLevel = table.Column<int>(type: "int", nullable: false),
                    SubjectID = table.Column<int>(type: "int", nullable: false),
                    TeacherID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreferredSubjectTeachers", x => x.PreferredSubjectTeacherID);
                    table.ForeignKey(
                        name: "FK_PreferredSubjectTeachers_SchoolYears_SchoolYearID",
                        column: x => x.SchoolYearID,
                        principalTable: "SchoolYears",
                        principalColumn: "SchoolYearId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreferredSubjectTeachers_Subjects_SubjectID",
                        column: x => x.SubjectID,
                        principalTable: "Subjects",
                        principalColumn: "SubjectID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreferredSubjectTeachers_Teachers_TeacherID",
                        column: x => x.TeacherID,
                        principalTable: "Teachers",
                        principalColumn: "TeacherID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PreferredSubjectTeachers_SchoolYearID_Department_GradeLevel_SubjectID",
                table: "PreferredSubjectTeachers",
                columns: new[] { "SchoolYearID", "Department", "GradeLevel", "SubjectID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PreferredSubjectTeachers_SubjectID",
                table: "PreferredSubjectTeachers",
                column: "SubjectID");

            migrationBuilder.CreateIndex(
                name: "IX_PreferredSubjectTeachers_TeacherID",
                table: "PreferredSubjectTeachers",
                column: "TeacherID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PreferredSubjectTeachers");
        }
    }
}
