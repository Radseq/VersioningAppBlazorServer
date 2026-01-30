using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFDataAccessLib.Migrations
{
    /// <inheritdoc />
    public partial class addBranch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsProduction",
                table: "AppVersions");

            migrationBuilder.CreateTable(
                name: "Branch",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ParentBranchId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branch", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Branch_Branch_ParentBranchId",
                        column: x => x.ParentBranchId,
                        principalTable: "Branch",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AppVersionBranch",
                columns: table => new
                {
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    AppVersionId = table.Column<int>(type: "int", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PromotedFromBranchId = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsProductionOnThisBranch = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppVersionBranch", x => new { x.BranchId, x.AppVersionId });
                    table.ForeignKey(
                        name: "FK_AppVersionBranch_AppVersions_AppVersionId",
                        column: x => x.AppVersionId,
                        principalTable: "AppVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AppVersionBranch_Branch_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AppVersionBranch_Branch_PromotedFromBranchId",
                        column: x => x.PromotedFromBranchId,
                        principalTable: "Branch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppVersionBranch_AppVersionId",
                table: "AppVersionBranch",
                column: "AppVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AppVersionBranch_BranchId_AppVersionId",
                table: "AppVersionBranch",
                columns: new[] { "BranchId", "AppVersionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppVersionBranch_PromotedFromBranchId",
                table: "AppVersionBranch",
                column: "PromotedFromBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Branch_Name",
                table: "Branch",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Branch_ParentBranchId",
                table: "Branch",
                column: "ParentBranchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppVersionBranch");

            migrationBuilder.DropTable(
                name: "Branch");

            migrationBuilder.AddColumn<bool>(
                name: "IsProduction",
                table: "AppVersions",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
