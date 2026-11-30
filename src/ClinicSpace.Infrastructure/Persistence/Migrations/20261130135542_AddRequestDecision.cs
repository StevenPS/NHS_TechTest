using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicSpace.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130135542_AddRequestDecision : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DecidedAt",
            table: "ClinicalSpaceRequests",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DecidedByUserId",
            table: "ClinicalSpaceRequests",
            type: "nvarchar(450)",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ClinicalSpaceRequests_DecidedByUserId",
            table: "ClinicalSpaceRequests",
            column: "DecidedByUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_ClinicalSpaceRequests_AspNetUsers_DecidedByUserId",
            table: "ClinicalSpaceRequests",
            column: "DecidedByUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ClinicalSpaceRequests_AspNetUsers_DecidedByUserId",
            table: "ClinicalSpaceRequests");

        migrationBuilder.DropIndex(
            name: "IX_ClinicalSpaceRequests_DecidedByUserId",
            table: "ClinicalSpaceRequests");

        migrationBuilder.DropColumn(
            name: "DecidedAt",
            table: "ClinicalSpaceRequests");

        migrationBuilder.DropColumn(
            name: "DecidedByUserId",
            table: "ClinicalSpaceRequests");
    }
}
