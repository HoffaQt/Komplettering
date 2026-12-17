using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace missionControl.Data.Migrations;

/// <inheritdoc />
public partial class _20261216180900_CourseReporting : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ConsultantBookings_Assignments_AssignmentId",
            table: "ConsultantBookings");

        migrationBuilder.RenameColumn(
            name: "AssignmentId",
            table: "ConsultantBookings",
            newName: "CourseId");

        migrationBuilder.RenameIndex(
            name: "IX_ConsultantBookings_AssignmentId",
            table: "ConsultantBookings",
            newName: "IX_ConsultantBookings_CourseId");

        migrationBuilder.AddColumn<DateOnly>(
            name: "WorkDate",
            table: "ConsultantBookings",
            type: "date",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Courses",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                SoldHours = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                ContractAmountSek = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                IsUnallocated = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Courses", x => x.Id);
                table.CheckConstraint("CK_Courses_ContractAmountSek", "\"ContractAmountSek\" >= 0");
                table.CheckConstraint("CK_Courses_SoldHours", "\"SoldHours\" > 0 OR (\"IsUnallocated\" AND \"SoldHours\" = 0)");
                table.ForeignKey(
                    name: "FK_Courses_Assignments_AssignmentId",
                    column: x => x.AssignmentId,
                    principalTable: "Assignments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Courses_AssignmentId",
            table: "Courses",
            column: "AssignmentId");

        // The renamed column still holds the original assignment ID.
        migrationBuilder.Sql("""
            INSERT INTO "Courses" ("Id", "AssignmentId", "Name", "SoldHours", "ContractAmountSek", "IsUnallocated")
            SELECT a."Id", a."Id", 'Ej kursfördelat', 0, 0, TRUE
            FROM "Assignments" a
            WHERE EXISTS (
                SELECT 1 FROM "ConsultantBookings" b WHERE b."CourseId" = a."Id"
            );
            """);

        migrationBuilder.AddForeignKey(
            name: "FK_ConsultantBookings_Courses_CourseId",
            table: "ConsultantBookings",
            column: "CourseId",
            principalTable: "Courses",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ConsultantBookings_Courses_CourseId",
            table: "ConsultantBookings");

        migrationBuilder.Sql("""
            UPDATE "ConsultantBookings" b
            SET "CourseId" = c."AssignmentId"
            FROM "Courses" c
            WHERE b."CourseId" = c."Id";
            """);

        migrationBuilder.DropTable(
            name: "Courses");

        migrationBuilder.DropColumn(
            name: "WorkDate",
            table: "ConsultantBookings");

        migrationBuilder.RenameColumn(
            name: "CourseId",
            table: "ConsultantBookings",
            newName: "AssignmentId");

        migrationBuilder.RenameIndex(
            name: "IX_ConsultantBookings_CourseId",
            table: "ConsultantBookings",
            newName: "IX_ConsultantBookings_AssignmentId");

        migrationBuilder.AddForeignKey(
            name: "FK_ConsultantBookings_Assignments_AssignmentId",
            table: "ConsultantBookings",
            column: "AssignmentId",
            principalTable: "Assignments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
