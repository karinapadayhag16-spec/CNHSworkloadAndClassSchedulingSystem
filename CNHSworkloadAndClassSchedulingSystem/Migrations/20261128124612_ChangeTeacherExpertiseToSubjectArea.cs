using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class ChangeTeacherExpertiseToSubjectArea : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeacherExpertises_Subjects_SubjectID",
                table: "TeacherExpertises");

            migrationBuilder.RenameColumn(
                name: "SubjectID",
                table: "TeacherExpertises",
                newName: "SubjectAreaID");

            migrationBuilder.RenameIndex(
                name: "IX_TeacherExpertises_TeacherID_SubjectID",
                table: "TeacherExpertises",
                newName: "IX_TeacherExpertises_TeacherID_SubjectAreaID");

            migrationBuilder.RenameIndex(
                name: "IX_TeacherExpertises_SubjectID",
                table: "TeacherExpertises",
                newName: "IX_TeacherExpertises_SubjectAreaID");

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherExpertises_SubjectAreas_SubjectAreaID",
                table: "TeacherExpertises",
                column: "SubjectAreaID",
                principalTable: "SubjectAreas",
                principalColumn: "SubjectAreaID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeacherExpertises_SubjectAreas_SubjectAreaID",
                table: "TeacherExpertises");

            migrationBuilder.RenameColumn(
                name: "SubjectAreaID",
                table: "TeacherExpertises",
                newName: "SubjectID");

            migrationBuilder.RenameIndex(
                name: "IX_TeacherExpertises_TeacherID_SubjectAreaID",
                table: "TeacherExpertises",
                newName: "IX_TeacherExpertises_TeacherID_SubjectID");

            migrationBuilder.RenameIndex(
                name: "IX_TeacherExpertises_SubjectAreaID",
                table: "TeacherExpertises",
                newName: "IX_TeacherExpertises_SubjectID");

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherExpertises_Subjects_SubjectID",
                table: "TeacherExpertises",
                column: "SubjectID",
                principalTable: "Subjects",
                principalColumn: "SubjectID",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
