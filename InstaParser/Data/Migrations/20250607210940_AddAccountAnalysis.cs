using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstaParser.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InstagramUserId = table.Column<string>(type: "text", nullable: false),
                    IsExpert = table.Column<bool>(type: "boolean", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    IsDanger = table.Column<bool>(type: "boolean", nullable: false),
                    AnalysisDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountAnalyses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountAnalyses_InstagramUsers_InstagramUserId",
                        column: x => x.InstagramUserId,
                        principalTable: "InstagramUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountAnalyses_InstagramUserId",
                table: "AccountAnalyses",
                column: "InstagramUserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountAnalyses");
        }
    }
}
