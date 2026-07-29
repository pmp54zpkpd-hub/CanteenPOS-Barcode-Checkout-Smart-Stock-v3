using System.Globalization;
using KantinOtomasyon.Domain.Enums;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static readonly TimeZoneInfo BizTz = ResolveBizTz();

        public DashboardController(AppDbContext context)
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

        private static string FormatDay(DateTime localDay) =>
            localDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Takvim günü (İstanbul) → UTC aralığı.</summary>
        private static (DateTime startUtc, DateTime endUtc, DateTime localDay) DayRange(string? date)
        {
            DateTime localDay;
            if (!string.IsNullOrWhiteSpace(date) &&
                DateTime.TryParseExact(date.Trim(), new[] { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                localDay = DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified);
            else if (!string.IsNullOrWhiteSpace(date) &&
                     DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var loose))
                localDay = DateTime.SpecifyKind(loose.Date, DateTimeKind.Unspecified);
            else
                localDay = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;

            var startLocal = localDay;
            var endLocal = localDay.AddDays(1);
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, BizTz);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(endLocal, BizTz);
            return (startUtc, endUtc, localDay);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> Summary([FromQuery] string? date = null)
        {
            var (startUtc, endUtc, localDay) = DayRange(date);
            var todayLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;
            var isToday = localDay == todayLocal;

            var daySales = await _context.Sales
                .Include(s => s.SaleItems)
                .ThenInclude(i => i.SaleItemBatches)
                .Where(s => s.CreatedAt >= startUtc && s.CreatedAt < endUtc)
                .ToListAsync();

            var revenue = daySales.Sum(s => s.TotalAmount);
            var cashRevenue = daySales.Where(s => s.PaymentMethod == PaymentMethod.Cash).Sum(s => s.TotalAmount);
            var cardRevenue = daySales.Where(s => s.PaymentMethod == PaymentMethod.Card).Sum(s => s.TotalAmount);
            var partnersRevenue = daySales.Where(s => s.PaymentMethod == PaymentMethod.Partners).Sum(s => s.TotalAmount);
            var personnelRevenue = daySales.Where(s => s.PaymentMethod == PaymentMethod.Personnel).Sum(s => s.TotalAmount);
            var studentRevenue = daySales.Where(s => s.PaymentMethod == PaymentMethod.Student).Sum(s => s.TotalAmount);
            var cashCount = daySales.Count(s => s.PaymentMethod == PaymentMethod.Cash);
            var cardCount = daySales.Count(s => s.PaymentMethod == PaymentMethod.Card);
            var otherCount = daySales.Count(s =>
                s.PaymentMethod == PaymentMethod.Partners
                || s.PaymentMethod == PaymentMethod.Personnel
                || s.PaymentMethod == PaymentMethod.Student);

            var cost = daySales
                .SelectMany(s => s.SaleItems)
                .SelectMany(i => i.SaleItemBatches)
                .Sum(b => b.Quantity * b.UnitCost);

            var netProfit = revenue - cost;
            var margin = revenue > 0 ? Math.Round(netProfit / revenue * 100m, 1) : 0m;
            var avgTicket = daySales.Count > 0 ? Math.Round(revenue / daySales.Count, 2) : 0m;

            var soon = todayLocal.AddDays(7);
            var expiringBatches = await _context.StockBatches
                .Include(b => b.Product)
                .Where(b => b.Quantity > 0 && b.ExpirationDate != null && b.ExpirationDate <= soon)
                .OrderBy(b => b.ExpirationDate)
                .Select(b => new
                {
                    b.Id,
                    ProductName = b.Product != null ? b.Product.Name : $"#{b.ProductId}",
                    b.ProductId,
                    b.Quantity,
                    b.ExpirationDate
                })
                .ToListAsync();

            var lowStock = await _context.StockBatches
                .Where(b => b.Quantity > 0)
                .GroupBy(b => b.ProductId)
                .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity) })
                .Where(x => x.TotalQty < 5)
                .ToListAsync();

            var productIds = lowStock.Select(x => x.ProductId).ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Name);

            var lowStockList = lowStock.Select(x => new
            {
                x.ProductId,
                ProductName = products.GetValueOrDefault(x.ProductId, $"#{x.ProductId}"),
                x.TotalQty
            }).ToList();

            return Ok(new
            {
                Date = FormatDay(localDay),
                IsToday = isToday,
                Revenue = revenue,
                CashRevenue = cashRevenue,
                CardRevenue = cardRevenue,
                PartnersRevenue = partnersRevenue,
                PersonnelRevenue = personnelRevenue,
                StudentRevenue = studentRevenue,
                CashCount = cashCount,
                CardCount = cardCount,
                OtherCount = otherCount,
                Cost = cost,
                NetProfit = netProfit,
                MarginPercent = margin,
                AvgTicket = avgTicket,
                SaleCount = daySales.Count,
                ExpiringBatches = expiringBatches,
                LowStock = lowStockList
            });
        }

        [HttpGet("days")]
        public async Task<IActionResult> Days([FromQuery] int take = 60)
        {
            // Sadece ozet icin gerekli alanlar — tum SaleItemBatches cekilmesin
            var sales = await _context.Sales
                .AsNoTracking()
                .Select(s => new
                {
                    s.CreatedAt,
                    s.TotalAmount,
                    s.PaymentMethod,
                    Cost = s.SaleItems.SelectMany(i => i.SaleItemBatches)
                        .Sum(b => (decimal?)(b.Quantity * b.UnitCost)) ?? 0m
                })
                .ToListAsync();

            var days = sales
                .GroupBy(s => TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc), BizTz).Date)
                .OrderByDescending(g => g.Key)
                .Take(Math.Clamp(take, 1, 366))
                .Select(g =>
                {
                    var revenue = g.Sum(s => s.TotalAmount);
                    var cost = g.Sum(s => s.Cost);
                    return new
                    {
                        Date = FormatDay(g.Key),
                        SaleCount = g.Count(),
                        Revenue = revenue,
                        NetProfit = revenue - cost,
                        CashRevenue = g.Where(s => s.PaymentMethod == PaymentMethod.Cash).Sum(s => s.TotalAmount),
                        CardRevenue = g.Where(s => s.PaymentMethod == PaymentMethod.Card).Sum(s => s.TotalAmount)
                    };
                })
                .ToList();

            return Ok(days);
        }

        [HttpPost("reset/day")]
        public async Task<IActionResult> ResetDay([FromQuery] string? date = null, [FromQuery] string? method = null)
        {
            PaymentMethod? only = null;
            if (string.Equals(method, "cash", StringComparison.OrdinalIgnoreCase))
                only = PaymentMethod.Cash;
            else if (string.Equals(method, "card", StringComparison.OrdinalIgnoreCase))
                only = PaymentMethod.Card;

            var (startUtc, endUtc, localDay) = DayRange(date);
            var deleted = await DeleteDaySalesAsync(startUtc, endUtc, only, restoreStock: true);
            var label = only == PaymentMethod.Cash ? "nakit"
                : only == PaymentMethod.Card ? "kart"
                : "tüm";
            return Ok(new
            {
                Message = $"{localDay:dd.MM.yyyy} günü {label} satışlar sıfırlandı ({deleted} adet); stok iade edildi.",
                Deleted = deleted,
                Date = FormatDay(localDay)
            });
        }

        [HttpPost("reset/today")]
        public Task<IActionResult> ResetToday() => ResetDay(null, null);

        [HttpPost("reset/today-cash")]
        public Task<IActionResult> ResetTodayCash() => ResetDay(null, "cash");

        [HttpPost("reset/today-card")]
        public Task<IActionResult> ResetTodayCard() => ResetDay(null, "card");

        private async Task<int> DeleteDaySalesAsync(DateTime startUtc, DateTime endUtc, PaymentMethod? onlyMethod, bool restoreStock)
        {
            var query = _context.Sales
                .Include(s => s.SaleItems)
                .ThenInclude(i => i.SaleItemBatches)
                .Where(s => s.CreatedAt >= startUtc && s.CreatedAt < endUtc);

            if (onlyMethod.HasValue)
                query = query.Where(s => s.PaymentMethod == onlyMethod.Value);

            var sales = await query.ToListAsync();
            if (sales.Count == 0) return 0;

            if (restoreStock)
            {
                var batchIds = sales.SelectMany(s => s.SaleItems)
                    .SelectMany(i => i.SaleItemBatches)
                    .Select(b => b.StockBatchId)
                    .Distinct()
                    .ToList();
                var batches = await _context.StockBatches
                    .Where(b => batchIds.Contains(b.Id))
                    .ToDictionaryAsync(b => b.Id);

                foreach (var sib in sales.SelectMany(s => s.SaleItems).SelectMany(i => i.SaleItemBatches))
                {
                    if (batches.TryGetValue(sib.StockBatchId, out var batch))
                        batch.Quantity += sib.Quantity;
                }
            }

            foreach (var sale in sales)
            {
                foreach (var item in sale.SaleItems)
                    _context.SaleItemBatches.RemoveRange(item.SaleItemBatches);
                _context.SaleItems.RemoveRange(sale.SaleItems);
            }

            _context.Sales.RemoveRange(sales);
            await _context.SaveChangesAsync();
            return sales.Count;
        }
    }
}
