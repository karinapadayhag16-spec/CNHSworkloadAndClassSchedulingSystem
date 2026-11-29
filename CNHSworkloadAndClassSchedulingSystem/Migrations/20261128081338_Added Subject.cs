using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CNHSworkloadAndClassSchedulingSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddedSubject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedules_SubjectOffering_SubjectOfferingID",
                table: "Schedules");

            migrationBuilder.DropForeignKey(
                name: "FK_SubjectOffering_ClassSections_ClassSectionID",
                table: "SubjectOffering");

            migrationBuilder.DropForeignKey(
                name: "FK_SubjectOffering_Subject_SubjectID",
                table: "SubjectOffering");

            migrationBuilder.DropForeignKey(
                name: "FK_SubjectOffering_Terms_TermID",
                table: "SubjectOffering");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherExpertises_Subject_SubjectID",
                table: "TeacherExpertises");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SubjectOffering",
                table: "SubjectOffering");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Subject",
                table: "Subject");

            migrationBuilder.RenameTable(
                name: "SubjectOffering",
                newName: "SubjectOfferings");

            migrationBuilder.RenameTable(
                name: "Subject",
                newName: "Subjects");

            migrationBuilder.RenameIndex(
                name: "IX_SubjectOffering_TermID",
                table: "SubjectOfferings",
                newName: "IX_SubjectOfferings_TermID");

            migrationBuilder.RenameIndex(
                name: "IX_SubjectOffering_SubjectID_ClassSectionID_TermID",
                table: "SubjectOfferings",
                newName: "IX_SubjectOfferings_SubjectID_ClassSectionID_TermID");

            migrationBuilder.RenameIndex(
                name: "IX_SubjectOffering_ClassSectionID",
                table: "SubjectOfferings",
                newName: "IX_SubjectOfferings_ClassSectionID");

            migrationBuilder.AlterColumn<string>(
                name: "SubjectName",
                table: "Subjects",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Subjects",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddPrimaryKey(
                name: "PK_SubjectOfferings",
                table: "SubjectOfferings",
                column: "SubjectOfferingID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Subjects",
                table: "Subjects",
                column: "SubjectID");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedules_SubjectOfferings_SubjectOfferingID",
                table: "Schedules",
                column: "SubjectOfferingID",
                principalTable: "SubjectOfferings",
                principalColumn: "SubjectOfferingID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubjectOfferings_ClassSections_ClassSectionID",
                table: "SubjectOfferings",
                column: "ClassSectionID",
                principalTable: "ClassSections",
                principalColumn: "ClassSectionID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubjectOfferings_Subjects_SubjectID",
                table: "SubjectOfferings",
                column: "SubjectID",
                principalTable: "Subjects",
                principalColumn: "SubjectID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubjectOfferings_Terms_TermID",
                table: "SubjectOfferings",
                column: "TermID",
                principalTable: "Terms",
                principalColumn: "TermID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherExpertises_Subjects_SubjectID",
                table: "TeacherExpertises",
                column: "SubjectID",
                principalTable: "Subjects",
                principalColumn: "SubjectID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedules_SubjectOfferings_SubjectOfferingID",
                table: "Schedules");

            migrationBuilder.DropForeignKey(
                name: "FK_SubjectOfferings_ClassSections_ClassSectionID",
                table: "SubjectOfferings");

            migrationBuilder.DropForeignKey(
                name: "FK_SubjectOfferings_Subjects_SubjectID",
                table: "SubjectOfferings");

            migrationBuilder.DropForeignKey(
                name: "FK_SubjectOfferings_Terms_TermID",
                table: "SubjectOfferings");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherExpertises_Subjects_SubjectID",
                table: "TeacherExpertises");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Subjects",
                table: "Subjects");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SubjectOfferings",
                table: "SubjectOfferings");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Subjects");

            migrationBuilder.RenameTable(
                name: "Subjects",
                newName: "Subject");

            migrationBuilder.RenameTable(
                name: "SubjectOfferings",
                newName: "SubjectOffering");

            migrationBuilder.RenameIndex(
                name: "IX_SubjectOfferings_TermID",
                table: "SubjectOffering",
                newName: "IX_SubjectOffering_TermID");

            migrationBuilder.RenameIndex(
                name: "IX_SubjectOfferings_SubjectID_ClassSectionID_TermID",
                table: "SubjectOffering",
                newName: "IX_SubjectOffering_SubjectID_ClassSectionID_TermID");

            migrationBuilder.RenameIndex(
                name: "IX_SubjectOfferings_ClassSectionID",
                table: "SubjectOffering",
                newName: "IX_SubjectOffering_ClassSectionID");

            migrationBuilder.AlterColumn<string>(
                name: "SubjectName",
                table: "Subject",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Subject",
                table: "Subject",
                column: "SubjectID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SubjectOffering",
                table: "SubjectOffering",
                column: "SubjectOfferingID");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedules_SubjectOffering_SubjectOfferingID",
                table: "Schedules",
                column: "SubjectOfferingID",
                principalTable: "SubjectOffering",
                principalColumn: "SubjectOfferingID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubjectOffering_ClassSections_ClassSectionID",
                table: "SubjectOffering",
                column: "ClassSectionID",
                principalTable: "ClassSections",
                principalColumn: "ClassSectionID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubjectOffering_Subject_SubjectID",
                table: "SubjectOffering",
                column: "SubjectID",
                principalTable: "Subject",
                principalColumn: "SubjectID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubjectOffering_Terms_TermID",
                table: "SubjectOffering",
                column: "TermID",
                principalTable: "Terms",
                principalColumn: "TermID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherExpertises_Subject_SubjectID",
                table: "TeacherExpertises",
                column: "SubjectID",
                principalTable: "Subject",
                principalColumn: "SubjectID",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
