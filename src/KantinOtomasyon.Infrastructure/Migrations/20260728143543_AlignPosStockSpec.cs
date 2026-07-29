using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KantinOtomasyon.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlignPosStockSpec : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Category_CategoryId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItemBatch_SaleItems_SaleItemId",
                table: "SaleItemBatch");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItemBatch_StockBatches_StockBatchId",
                table: "SaleItemBatch");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SaleItemBatch",
                table: "SaleItemBatch");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Category",
                table: "Category");

            migrationBuilder.RenameTable(
                name: "SaleItemBatch",
                newName: "SaleItemBatches");

            migrationBuilder.RenameTable(
                name: "Category",
                newName: "Categories");

            migrationBuilder.RenameIndex(
                name: "IX_SaleItemBatch_StockBatchId",
                table: "SaleItemBatches",
                newName: "IX_SaleItemBatches_StockBatchId");

            migrationBuilder.RenameIndex(
                name: "IX_SaleItemBatch_SaleItemId",
                table: "SaleItemBatches",
                newName: "IX_SaleItemBatches_SaleItemId");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                table: "StockBatches",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpirationDate",
                table: "StockBatches",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethod",
                table: "Sales",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                table: "Products",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ButtonColor",
                table: "Products",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsQuickSale",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsRecipeProduct",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStockTracking",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_SaleItemBatches",
                table: "SaleItemBatches",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Categories",
                table: "Categories",
                column: "Id");

            migrationBuilder.InsertData(
                table: "RoundingRules",
                columns: new[] { "Id", "CreatedAt", "MaxAmount", "MinAmount", "Step" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 50m, 0m, 5m },
                    { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 500m, 50m, 10m }
                });

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Categories_CategoryId",
                table: "Products",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItemBatches_SaleItems_SaleItemId",
                table: "SaleItemBatches",
                column: "SaleItemId",
                principalTable: "SaleItems",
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Categories_CategoryId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItemBatches_SaleItems_SaleItemId",
                table: "SaleItemBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItemBatches_StockBatches_StockBatchId",
                table: "SaleItemBatches");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SaleItemBatches",
                table: "SaleItemBatches");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Categories",
                table: "Categories");

            migrationBuilder.DeleteData(
                table: "RoundingRules",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "RoundingRules",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DropColumn(
                name: "ExpirationDate",
                table: "StockBatches");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "Barcode",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ButtonColor",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsQuickSale",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsRecipeProduct",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsStockTracking",
                table: "Products");

            migrationBuilder.RenameTable(
                name: "SaleItemBatches",
                newName: "SaleItemBatch");

            migrationBuilder.RenameTable(
                name: "Categories",
                newName: "Category");

            migrationBuilder.RenameIndex(
                name: "IX_SaleItemBatches_StockBatchId",
                table: "SaleItemBatch",
                newName: "IX_SaleItemBatch_StockBatchId");

            migrationBuilder.RenameIndex(
                name: "IX_SaleItemBatches_SaleItemId",
                table: "SaleItemBatch",
                newName: "IX_SaleItemBatch_SaleItemId");

            migrationBuilder.AlterColumn<int>(
                name: "Quantity",
                table: "StockBatches",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SaleItemBatch",
                table: "SaleItemBatch",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Category",
                table: "Category",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Category_CategoryId",
                table: "Products",
                column: "CategoryId",
                principalTable: "Category",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItemBatch_SaleItems_SaleItemId",
                table: "SaleItemBatch",
                column: "SaleItemId",
                principalTable: "SaleItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItemBatch_StockBatches_StockBatchId",
                table: "SaleItemBatch",
                column: "StockBatchId",
                principalTable: "StockBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
