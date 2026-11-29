using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicSpace.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261129120357_AddClinicalSpaceRequests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ClinicalSpaceRequests",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RequesterId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                CostCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                BudgetHolderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                BudgetHolderEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                BuildingId = table.Column<int>(type: "int", nullable: false),
                Start = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                End = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                SinkRequired = table.Column<bool>(type: "bit", nullable: false),
                ClinicalCouchRequired = table.Column<bool>(type: "bit", nullable: false),
                AdditionalRequirements = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                TermsAcceptedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ConcurrencyStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClinicalSpaceRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_ClinicalSpaceRequests_AspNetUsers_RequesterId",
                    column: x => x.RequesterId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ClinicalSpaceRequests_Buildings_BuildingId",
                    column: x => x.BuildingId,
                    principalTable: "Buildings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ClinicalSpaceRequests_BuildingId",
            table: "ClinicalSpaceRequests",
            column: "BuildingId");

        migrationBuilder.CreateIndex(
            name: "IX_ClinicalSpaceRequests_RequesterId",
            table: "ClinicalSpaceRequests",
            column: "RequesterId");

        migrationBuilder.CreateIndex(
            name: "IX_ClinicalSpaceRequests_Status",
            table: "ClinicalSpaceRequests",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ClinicalSpaceRequests");
    }
}
