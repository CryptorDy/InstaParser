using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstaParser.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexedFieldToAccountAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Indexed",
                table: "AccountAnalyses",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Indexed",
                table: "AccountAnalyses");
        }
    }
}
