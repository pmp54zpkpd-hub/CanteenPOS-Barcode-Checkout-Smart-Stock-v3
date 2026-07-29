using System.Globalization;
using KantinOtomasyon.Domain.Enums;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static readonly TimeZoneInfo BizTz = ResolveBizTz();

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        private static TimeZoneInfo ResolveBizTz()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time"); }
            catch
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
                catch { return TimeZoneInfo.Local; }
            }
        }

        private static (DateTime startUtc, DateTime endUtc, DateTime localStart, string label) PeriodRange(string? period, string? date)
        {
            var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;
            DateTime anchor = today;
            if (!string.IsNullOrWhiteSpace(date) &&
                DateTime.TryParseExact(date.Trim(), new[] { "yyyy-MM-dd", "dd.MM.yyyy", "yyyy-MM", "MM.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                anchor = DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified);

            period = (period ?? "day").Trim().ToLowerInvariant();
            DateTime localStart, localEnd;
            string label;
            if (period == "year")
            {
                localStart = new DateTime(anchor.Year, 1, 1);
                localEnd = localStart.AddYears(1);
                label = anchor.Year.ToString(CultureInfo.InvariantCulture);
            }
            else if (period == "month")
            {
                localStart = new DateTime(anchor.Year, anchor.Month, 1);
                localEnd = localStart.AddMonths(1);
                label = localStart.ToString("MM.yyyy", CultureInfo.InvariantCulture);
            }
            else
            {
                localStart = anchor.Date;
                localEnd = localStart.AddDays(1);
                label = localStart.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            }

            return (
                TimeZoneInfo.ConvertTimeToUtc(localStart, BizTz),
                TimeZoneInfo.ConvertTimeToUtc(localEnd, BizTz),
                localStart,
                label
            );
        }

        [HttpGet("products")]
        public async Task<IActionResult> Products([FromQuery] string? period = "day", [FromQuery] string? date = null)
        {
            var (startUtc, endUtc, _, label) = PeriodRange(period, date);

            var products = await _context.Products.AsNoTracking()
                .Where(p => !p.Name.StartsWith("[SİLİNDİ]"))
                .Select(p => new { p.Id, p.Name, p.Barcode, p.Price, p.PricePoolId })
                .ToListAsync();

            var stockNow = await _context.StockBatches.AsNoTracking()
                .Where(b => b.Quantity > 0)
                .GroupBy(b => b.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.ProductId, x => x.Qty);

            var intake = await _context.StockBatches.AsNoTracking()
                .Where(b => b.CreatedAt >= startUtc && b.CreatedAt < endUtc)
                .GroupBy(b => b.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    AddedQty = g.Sum(x =>
                        x.PurchasePacks > 0 && x.UnitsPerPack > 0
                            ? x.PurchasePacks * x.UnitsPerPack
                            : x.Quantity)
                })
                .ToDictionaryAsync(x => x.ProductId, x => x.AddedQty);

            // Satılan: SaleItem satırları dönem içinde
            var soldRows = await _context.SaleItems.AsNoTracking()
                .Where(i => i.Sale != null && i.Sale.CreatedAt >= startUtc && i.Sale.CreatedAt < endUtc)
                .GroupBy(i => i.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    SoldQty = g.Sum(x => x.Quantity),
                    SoldAmount = g.Sum(x => x.Quantity * x.UnitPrice)
                })
                .ToListAsync();

            var soldMap = soldRows.ToDictionary(x => x.ProductId);

            var pools = await _context.PricePools.AsNoTracking()
                .ToDictionaryAsync(p => p.Id, p => p.Name);

            var rows = products
                .Select(p =>
                {
                    soldMap.TryGetValue(p.Id, out var sold);
                    intake.TryGetValue(p.Id, out var added);
                    stockNow.TryGetValue(p.Id, out var ready);
                    return new
                    {
                        p.Id,
                        p.Name,
                        p.Barcode,
                        PricePool = p.PricePoolId.HasValue && pools.ContainsKey(p.PricePoolId.Value)
                            ? pools[p.PricePoolId.Value] : "—",
                        ReadyQty = ready,
                        AddedQty = added,
                        SoldQty = sold?.SoldQty ?? 0,
                        SoldAmount = sold?.SoldAmount ?? 0
                    };
                })
                .Where(r => r.ReadyQty > 0 || r.AddedQty > 0 || r.SoldQty > 0)
                .OrderBy(r => r.Name)
                .ToList();

            return Ok(new
            {
                Period = period,
                Label = label,
                Rows = rows
            });
        }
    }
}
