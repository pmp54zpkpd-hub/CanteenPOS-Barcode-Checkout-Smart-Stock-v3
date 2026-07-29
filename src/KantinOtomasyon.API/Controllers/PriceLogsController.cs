using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PriceLogsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PriceLogsController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>Ürün bazında gruplu özet — tıklanınca detay açılır.</summary>
        [HttpGet("products")]
        public async Task<IActionResult> GetProductsSummary([FromQuery] string? q = null, [FromQuery] int? categoryId = null)
        {
            var all = await _context.PriceLogs
                .AsNoTracking()
                .Include(p => p.Product)
                    .ThenInclude(pr => pr!.Category)
                .Include(p => p.Supplier)
                .ToListAsync();

            if (categoryId.HasValue && categoryId.Value > 0)
                all = all.Where(p => p.Product != null && p.Product.CategoryId == categoryId.Value).ToList();

            IEnumerable<PriceLog> matched = all;
            string? term = null;
            if (!string.IsNullOrWhiteSpace(q))
            {
                term = q.Trim();
                matched = all.Where(p => LogMatches(p, term));
            }

            // Eşleşen ürünlerin TÜM logları gelsin (sadece aranan satır değil)
            var productIds = matched.Select(p => p.ProductId).Distinct().ToHashSet();
            var rows = all.Where(p => productIds.Contains(p.ProductId)).ToList();

            var grouped = rows
                .GroupBy(p => p.ProductId)
                .Select(g =>
                {
                    var ordered = g.OrderByDescending(x => x.CreatedAt).ToList();
                    var last = ordered.First();
                    var product = last.Product;
                    var name = CleanName(product?.Name ?? $"#{g.Key}");
                    var matchHint = term == null
                        ? null
                        : string.Join(", ", ordered
                            .Where(x => LogMatches(x, term))
                            .Select(x => x.Supplier?.Name)
                            .Where(s => !string.IsNullOrWhiteSpace(s))
                            .Distinct()
                            .Take(3));
                    return new
                    {
                        ProductId = g.Key,
                        ProductName = name,
                        ProductBarcode = product?.Barcode,
                        CategoryId = product?.CategoryId ?? 0,
                        CategoryName = product?.Category?.Name ?? "Genel",
                        LogCount = g.Count(),
                        LastPurchaseAt = last.CreatedAt,
                        LastSupplierName = last.Supplier?.Name ?? "—",
                        LastTotalPaid = last.PurchasePrice,
                        LastUnitCost = last.UnitCost,
                        MatchHint = matchHint
                    };
                })
                .OrderBy(x => x.CategoryName)
                .ThenBy(x => x.ProductName)
                .ToList();

            return Ok(grouped);
        }

        private static string CleanName(string name) =>
            name.Replace("[SİLİNDİ] ", "", StringComparison.Ordinal);

        private static bool LogMatches(PriceLog p, string term)
        {
            static bool Has(string? s, string t) =>
                !string.IsNullOrEmpty(s) &&
                s.Contains(t, StringComparison.OrdinalIgnoreCase);

            return Has(p.Product?.Name, term)
                || Has(CleanName(p.Product?.Name ?? ""), term)
                || Has(p.Product?.Barcode, term)
                || Has(p.Product?.Category?.Name, term)
                || Has(p.Supplier?.Name, term);
        }

        /// <summary>Alış geçmişi — tedarikçi + tarih + tutar. Ürün silinse bile kalır.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? productId = null,
            [FromQuery] string? q = null,
            [FromQuery] int take = 200)
        {
            var query = _context.PriceLogs
                .AsNoTracking()
                .Include(p => p.Product)
                    .ThenInclude(pr => pr!.Category)
                .Include(p => p.Supplier)
                .AsQueryable();

            if (productId.HasValue)
                query = query.Where(p => p.ProductId == productId.Value);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(p =>
                    (p.Product != null && (
                        p.Product.Name.Contains(term) ||
                        (p.Product.Barcode != null && p.Product.Barcode.Contains(term)))) ||
                    (p.Supplier != null && p.Supplier.Name.Contains(term)));
            }

            var raw = await query
                .OrderByDescending(p => p.CreatedAt)
                .Take(Math.Clamp(take, 1, 1000))
                .Select(p => new
                {
                    p.Id,
                    p.ProductId,
                    ProductName = p.Product != null ? p.Product.Name : ("#" + p.ProductId),
                    ProductBarcode = p.Product != null ? p.Product.Barcode : null,
                    CategoryName = p.Product != null && p.Product.Category != null ? p.Product.Category.Name : "Genel",
                    p.SupplierId,
                    SupplierName = p.Supplier != null ? p.Supplier.Name : "—",
                    p.UnitCost,
                    TotalPaid = p.PurchasePrice,
                    p.CreatedAt
                })
                .ToListAsync();

            var logs = raw.Select(p => new
            {
                p.Id,
                p.ProductId,
                ProductName = (p.ProductName ?? "").Replace("[SİLİNDİ] ", "", StringComparison.Ordinal),
                p.ProductBarcode,
                p.CategoryName,
                p.SupplierId,
                p.SupplierName,
                Quantity = p.UnitCost == 0 ? 0 : p.TotalPaid / p.UnitCost,
                p.UnitCost,
                p.TotalPaid,
                p.CreatedAt
            }).ToList();

            return Ok(logs);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteOne(int id)
        {
            var log = await _context.PriceLogs.FindAsync(id);
            if (log == null) return NotFound(new { Message = "Log bulunamadı." });
            _context.PriceLogs.Remove(log);
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Log silindi.", Id = id });
        }

        [HttpDelete("by-product/{productId:int}")]
        public async Task<IActionResult> DeleteByProduct(int productId)
        {
            var logs = await _context.PriceLogs.Where(p => p.ProductId == productId).ToListAsync();
            if (logs.Count == 0)
                return NotFound(new { Message = "Bu ürüne ait log yok." });
            _context.PriceLogs.RemoveRange(logs);
            await _context.SaveChangesAsync();
            return Ok(new { Message = $"{logs.Count} log silindi.", ProductId = productId, Count = logs.Count });
        }
    }
}
