using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KantinOtomasyon.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ManagerFeatureGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "StockBatches",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "GrossPurchaseTotal",
                table: "StockBatches",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "PricePoolId",
                table: "StockBatches",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PurchasePacks",
                table: "StockBatches",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitsPerPack",
                table: "StockBatches",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "PaymentNote",
                table: "Sales",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PricePoolId",
                table: "Products",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CountedEndCash",
                table: "CashDays",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DefaultMarkup = table.Column<decimal>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PricePools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    BasePrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    BasketCount = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricePools", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "AppSettings",
                columns: new[] { "Id", "CreatedAt", "DefaultMarkup" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.5m });

            migrationBuilder.CreateIndex(
                name: "IX_StockBatches_PricePoolId",
                table: "StockBatches",
                column: "PricePoolId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_PricePoolId",
                table: "Products",
                column: "PricePoolId");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_PricePools_PricePoolId",
                table: "Products",
                column: "PricePoolId",
                principalTable: "PricePools",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_StockBatches_PricePools_PricePoolId",
                table: "StockBatches",
                column: "PricePoolId",
                principalTable: "PricePools",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Eski partiler: packs/units 0 kalmasın
            migrationBuilder.Sql(@"
UPDATE ""StockBatches""
SET ""PurchasePacks"" = ""Quantity"",
    ""UnitsPerPack"" = 1,
    ""GrossPurchaseTotal"" = ""PurchasePrice"" * ""Quantity""
WHERE ""PurchasePacks"" = 0 OR ""UnitsPerPack"" = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_PricePools_PricePoolId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_StockBatches_PricePools_PricePoolId",
                table: "StockBatches");

            migrationBuilder.DropTable(
                name: "AppSettings");

            migrationBuilder.DropTable(
                name: "PricePools");

            migrationBuilder.DropIndex(
                name: "IX_StockBatches_PricePoolId",
                table: "StockBatches");

            migrationBuilder.DropIndex(
                name: "IX_Products_PricePoolId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "StockBatches");

            migrationBuilder.DropColumn(
                name: "GrossPurchaseTotal",
                table: "StockBatches");

            migrationBuilder.DropColumn(
                name: "PricePoolId",
                table: "StockBatches");

            migrationBuilder.DropColumn(
                name: "PurchasePacks",
                table: "StockBatches");

            migrationBuilder.DropColumn(
                name: "UnitsPerPack",
                table: "StockBatches");

            migrationBuilder.DropColumn(
                name: "PaymentNote",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "PricePoolId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CountedEndCash",
                table: "CashDays");
        }
    }
}
