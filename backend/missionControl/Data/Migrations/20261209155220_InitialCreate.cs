using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace missionControl.Data.Migrations;

/// <inheritdoc />
public partial class _20261209155220_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Assignments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Customer = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                SoldHours = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                ContractAmountSek = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Assignments", x => x.Id);
                table.CheckConstraint("CK_Assignments_ContractAmountSek", "\"ContractAmountSek\" >= 0");
                table.CheckConstraint("CK_Assignments_SoldHours", "\"SoldHours\" > 0");
            });

        migrationBuilder.CreateTable(
            name: "ConsultantBookings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                ConsultantName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                OrderedHours = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConsultantBookings", x => x.Id);
                table.CheckConstraint("CK_ConsultantBookings_OrderedHours", "\"OrderedHours\" > 0");
                table.ForeignKey(
                    name: "FK_ConsultantBookings_Assignments_AssignmentId",
                    column: x => x.AssignmentId,
                    principalTable: "Assignments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ConsultantBookings_AssignmentId",
            table: "ConsultantBookings",
            column: "AssignmentId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ConsultantBookings");

        migrationBuilder.DropTable(
            name: "Assignments");
    }
}
