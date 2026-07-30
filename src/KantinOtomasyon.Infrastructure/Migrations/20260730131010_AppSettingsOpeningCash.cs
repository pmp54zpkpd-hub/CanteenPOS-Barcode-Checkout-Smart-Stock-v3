using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KantinOtomasyon.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AppSettingsOpeningCash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "OpeningCash",
                table: "AppSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "AppSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "OpeningCash",
                value: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OpeningCash",
                table: "AppSettings");
        }
    }
}
