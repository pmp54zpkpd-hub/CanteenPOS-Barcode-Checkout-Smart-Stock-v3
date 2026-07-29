using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Services;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.Infrastructure.Services
{
    public class StockDeductionService : IStockDeductionService
    {
        private readonly AppDbContext _context;

        public StockDeductionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<StockDeductionResult> DeductForSaleAsync(Sale sale)
        {
            foreach (var item in sale.SaleItems)
            {
                item.SaleItemBatches ??= new List<SaleItemBatch>();

                var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId);
                if (product == null)
                    return StockDeductionResult.Fail($"Ürün bulunamadı: ID {item.ProductId}");

                // Stok takibi yoksa ve reçete değilse sadece ciro
                var recipes = await _context.ProductRecipes
                    .Where(r => r.ParentProductId == item.ProductId)
                    .ToListAsync();

                var isRecipe = product.IsRecipeProduct || recipes.Count > 0;

                if (!product.IsStockTracking && !isRecipe)
                    continue;

                if (isRecipe)
                {
                    if (recipes.Count == 0)
                        return StockDeductionResult.Fail($"Reçeteli ürün '{product.Name}' için hammadde tanımı yok.");

                    foreach (var recipe in recipes)
                    {
                        var required = recipe.QuantityNeeded * item.Quantity;
                        var result = await DeductFromBatchesAsync(item, recipe.IngredientProductId, required, isIngredient: true);
                        if (!result.Success) return result;
                    }
                }
                else
                {
                    var result = await DeductFromBatchesAsync(item, item.ProductId, item.Quantity, isIngredient: false);
                    if (!result.Success) return result;
                }
            }

            return StockDeductionResult.Ok();
        }

        private async Task<StockDeductionResult> DeductFromBatchesAsync(
            SaleItem saleItem,
            int productId,
            decimal requiredQty,
            bool isIngredient)
        {
            if (requiredQty <= 0)
                return StockDeductionResult.Ok();

            var batches = await _context.StockBatches
                .Where(s => s.ProductId == productId && s.Quantity > 0)
                .OrderBy(s => s.ExpirationDate == null)
                .ThenBy(s => s.ExpirationDate)
                .ThenBy(s => s.CreatedAt)
                .ToListAsync();

            var available = batches.Sum(b => b.Quantity);
            if (batches.Count == 0 || available < requiredQty)
            {
                var label = isIngredient ? "hammadde" : "stok";
                return StockDeductionResult.Fail(
                    $"Yetersiz {label}! Ürün ID {productId} için gereken: {requiredQty}, mevcut: {available}.");
            }

            var remaining = requiredQty;
            foreach (var batch in batches)
            {
                if (remaining <= 0) break;

                var take = Math.Min(batch.Quantity, remaining);
                batch.Quantity -= take;
                remaining -= take;

                saleItem.SaleItemBatches.Add(new SaleItemBatch
                {
                    StockBatchId = batch.Id,
                    StockBatch = batch,
                    Quantity = take,
                    UnitCost = batch.PurchasePrice,
                    CreatedAt = DateTime.UtcNow
                });
            }

            return StockDeductionResult.Ok();
        }
    }
}
