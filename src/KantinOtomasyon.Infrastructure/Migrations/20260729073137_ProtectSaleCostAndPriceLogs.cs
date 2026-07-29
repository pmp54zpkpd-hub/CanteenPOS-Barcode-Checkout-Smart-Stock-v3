using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KantinOtomasyon.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProtectSaleCostAndPriceLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PriceLogs_Products_ProductId",
                table: "PriceLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItemBatches_StockBatches_StockBatchId",
                table: "SaleItemBatches");

            migrationBuilder.AddForeignKey(
                name: "FK_PriceLogs_Products_ProductId",
                table: "PriceLogs",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItemBatches_StockBatches_StockBatchId",
                table: "SaleItemBatches",
                column: "StockBatchId",
                principalTable: "StockBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PriceLogs_Products_ProductId",
                table: "PriceLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItemBatches_StockBatches_StockBatchId",
                table: "SaleItemBatches");

            migrationBuilder.AddForeignKey(
                name: "FK_PriceLogs_Products_ProductId",
                table: "PriceLogs",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItemBatches_StockBatches_StockBatchId",
                table: "SaleItemBatches",
                column: "StockBatchId",
                principalTable: "StockBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
