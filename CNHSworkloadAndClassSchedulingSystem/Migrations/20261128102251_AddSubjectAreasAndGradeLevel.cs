using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddSubjectAreasAndGradeLevel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GradeLevel",
                table: "Subjects",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SubjectAreaID",
                table: "Subjects",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SubjectAreas",
                columns: table => new
                {
                    SubjectAreaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubjectAreaName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectAreas", x => x.SubjectAreaID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_SubjectAreaID",
                table: "Subjects",
                column: "SubjectAreaID");

            migrationBuilder.AddForeignKey(
                name: "FK_Subjects_SubjectAreas_SubjectAreaID",
                table: "Subjects",
                column: "SubjectAreaID",
                principalTable: "SubjectAreas",
                principalColumn: "SubjectAreaID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subjects_SubjectAreas_SubjectAreaID",
                table: "Subjects");

            migrationBuilder.DropTable(
                name: "SubjectAreas");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_SubjectAreaID",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "GradeLevel",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "SubjectAreaID",
                table: "Subjects");
        }
    }
}
