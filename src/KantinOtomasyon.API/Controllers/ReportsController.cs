using System.Globalization;
using KantinOtomasyon.Domain.Entities;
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

        private static DateTime? ParseDay(string? date)
        {
            if (string.IsNullOrWhiteSpace(date)) return null;
            if (DateTime.TryParseExact(date.Trim(),
                    new[] { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM", "MM.yyyy", "yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified);
            return null;
        }

        private static (DateTime startUtc, DateTime endUtc, string label) ResolveRange(
            string? from, string? to, string? period, string? date)
        {
            var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;

            // Açık tarih aralığı
            var fromDay = ParseDay(from);
            var toDay = ParseDay(to);
            if (fromDay.HasValue || toDay.HasValue)
            {
                var start = fromDay ?? toDay ?? today;
                var endExclusive = (toDay ?? fromDay ?? today).AddDays(1);
                if (endExclusive <= start) endExclusive = start.AddDays(1);
                var label = $"{start:dd.MM.yyyy} – {endExclusive.AddDays(-1):dd.MM.yyyy}";
                return (
                    TimeZoneInfo.ConvertTimeToUtc(start, BizTz),
                    TimeZoneInfo.ConvertTimeToUtc(endExclusive, BizTz),
                    label
                );
            }

            // Tek gün / ay / yıl (eski uyumluluk)
            var anchor = ParseDay(date) ?? today;
            period = (period ?? "day").Trim().ToLowerInvariant();
            DateTime localStart, localEnd;
            string lab;
            if (period == "year")
            {
                localStart = new DateTime(anchor.Year, 1, 1);
                localEnd = localStart.AddYears(1);
                lab = anchor.Year.ToString(CultureInfo.InvariantCulture);
            }
            else if (period == "month")
            {
                localStart = new DateTime(anchor.Year, anchor.Month, 1);
                localEnd = localStart.AddMonths(1);
                lab = localStart.ToString("MM.yyyy", CultureInfo.InvariantCulture);
            }
            else
            {
                localStart = anchor.Date;
                localEnd = localStart.AddDays(1);
                lab = localStart.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            }

            return (
                TimeZoneInfo.ConvertTimeToUtc(localStart, BizTz),
                TimeZoneInfo.ConvertTimeToUtc(localEnd, BizTz),
                lab
            );
        }

        private static string PayLabel(PaymentMethod m) => m switch
        {
            PaymentMethod.Cash => "Nakit",
            PaymentMethod.Card => "Kart (eski)",
            PaymentMethod.Partners => "Ortaklar",
            PaymentMethod.Personnel => "Personel",
            PaymentMethod.Student => "Öğrenci",
            _ => m.ToString()
        };

        /// <summary>Eski ürün raporu — geriye uyumluluk.</summary>
        [HttpGet("products")]
        public Task<IActionResult> Products(
            [FromQuery] string? period = "day",
            [FromQuery] string? date = null,
            [FromQuery] string? from = null,
            [FromQuery] string? to = null,
            [FromQuery] int? productId = null,
            [FromQuery] int? pricePoolId = null)
            => Run("products", period, date, from, to, null, productId, null, pricePoolId, null);

        /// <summary>
        /// Tek giriş: type = sales | products | suppliers | customers | expenses | stock
        /// </summary>
        [HttpGet("run")]
        public Task<IActionResult> Run(
            [FromQuery] string type = "sales",
            [FromQuery] string? period = "day",
            [FromQuery] string? date = null,
            [FromQuery] string? from = null,
            [FromQuery] string? to = null,
            [FromQuery] string? paymentMethod = null,
            [FromQuery] int? productId = null,
            [FromQuery] int? supplierId = null,
            [FromQuery] int? pricePoolId = null,
            [FromQuery] string? customerNote = null)
        {
            type = (type ?? "sales").Trim().ToLowerInvariant();
            return type switch
            {
                "products" or "product" => ProductReportAsync(period, date, from, to, productId, pricePoolId),
                "suppliers" or "supplier" => SupplierReportAsync(period, date, from, to, supplierId),
                "customers" or "customer" or "veresiye" => CustomerReportAsync(period, date, from, to, paymentMethod, customerNote),
                "expenses" or "expense" or "harcama" => ExpenseReportAsync(period, date, from, to, paymentMethod),
                "stock" or "stok" => StockReportAsync(productId, pricePoolId),
                _ => SalesReportAsync(period, date, from, to, paymentMethod, productId, pricePoolId)
            };
        }

        private async Task<IActionResult> SalesReportAsync(
            string? period, string? date, string? from, string? to,
            string? paymentMethod, int? productId, int? pricePoolId)
        {
            var (startUtc, endUtc, label) = ResolveRange(from, to, period, date);

            PaymentMethod? only = null;
            if (!string.IsNullOrWhiteSpace(paymentMethod) &&
                Enum.TryParse<PaymentMethod>(paymentMethod, true, out var pm))
                only = pm;

            var query = _context.Sales.AsNoTracking()
                .Include(s => s.SaleItems)
                .ThenInclude(i => i.Product)
                .Where(s => s.CreatedAt >= startUtc && s.CreatedAt < endUtc);

            if (only.HasValue)
                query = query.Where(s => s.PaymentMethod == only.Value);

            var sales = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();

            var rows = new List<object>();
            foreach (var s in sales)
            {
                var items = s.SaleItems ?? new List<SaleItem>();
                if (productId.HasValue)
                    items = items.Where(i => i.ProductId == productId.Value).ToList();
                if (pricePoolId.HasValue)
                    items = items.Where(i => i.Product != null && i.Product.PricePoolId == pricePoolId.Value).ToList();
                if ((productId.HasValue || pricePoolId.HasValue) && items.Count == 0) continue;

                var local = TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc), BizTz);

                foreach (var i in items)
                {
                    rows.Add(new
                    {
                        Date = local.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                        SaleId = s.Id,
                        Payment = PayLabel(s.PaymentMethod),
                        Note = s.PaymentNote ?? "",
                        Product = i.Product?.Name ?? $"#{i.ProductId}",
                        Qty = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        LineTotal = i.Quantity * i.UnitPrice
                    });
                }
            }

            var hasItemFilter = productId.HasValue || pricePoolId.HasValue;
            var matchedSaleIds = new HashSet<int>();
            decimal total = 0m;
            foreach (var s in sales)
            {
                IEnumerable<SaleItem> items = s.SaleItems ?? new List<SaleItem>();
                if (productId.HasValue)
                    items = items.Where(i => i.ProductId == productId.Value);
                if (pricePoolId.HasValue)
                    items = items.Where(i => i.Product != null && i.Product.PricePoolId == pricePoolId.Value);

                var list = items.ToList();
                if (hasItemFilter && list.Count == 0) continue;
                matchedSaleIds.Add(s.Id);
                total += hasItemFilter
                    ? list.Sum(i => i.Quantity * i.UnitPrice)
                    : s.TotalAmount;
            }

            return Ok(new
            {
                Type = "sales",
                Title = "Satış raporu",
                Label = label,
                Columns = new[] { "Tarih", "Satış No", "Ödeme", "Açıklama", "Ürün", "Adet", "Birim", "Satır TL" },
                Rows = rows,
                Summary = new { SaleCount = matchedSaleIds.Count, LineCount = rows.Count, Total = total }
            });
        }

        private async Task<IActionResult> ProductReportAsync(
            string? period, string? date, string? from, string? to,
            int? productId, int? pricePoolId)
        {
            var (startUtc, endUtc, label) = ResolveRange(from, to, period, date);

            var productsQuery = _context.Products.AsNoTracking()
                .Where(p => !p.Name.StartsWith("[SİLİNDİ]"));
            if (productId.HasValue) productsQuery = productsQuery.Where(p => p.Id == productId.Value);
            if (pricePoolId.HasValue) productsQuery = productsQuery.Where(p => p.PricePoolId == pricePoolId.Value);

            var products = await productsQuery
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
                        Name = p.Name,
                        Barcode = p.Barcode ?? "",
                        PricePool = p.PricePoolId.HasValue && pools.ContainsKey(p.PricePoolId.Value)
                            ? pools[p.PricePoolId.Value] : "—",
                        ReadyQty = ready,
                        AddedQty = added,
                        SoldQty = sold?.SoldQty ?? 0m,
                        SoldAmount = sold?.SoldAmount ?? 0m,
                        SellPrice = p.Price
                    };
                })
                .Where(r => r.ReadyQty > 0 || r.AddedQty > 0 || r.SoldQty > 0 || productId.HasValue)
                .OrderBy(r => r.Name)
                .ToList();

            return Ok(new
            {
                Type = "products",
                Title = "Ürün raporu",
                Label = label,
                Columns = new[] { "Ürün", "Barkod", "Havuz", "Hazır stok", "Stoğa eklenen", "Satılan adet", "Satılan TL", "Satış fiyatı" },
                Rows = rows.Select(r => new
                {
                    r.Name, r.Barcode, r.PricePool, r.ReadyQty, r.AddedQty, r.SoldQty, r.SoldAmount, r.SellPrice
                }),
                Summary = new
                {
                    ProductCount = rows.Count,
                    SoldQty = rows.Sum(r => r.SoldQty),
                    SoldAmount = rows.Sum(r => r.SoldAmount)
                }
            });
        }

        private async Task<IActionResult> SupplierReportAsync(
            string? period, string? date, string? from, string? to, int? supplierId)
        {
            var (startUtc, endUtc, label) = ResolveRange(from, to, period, date);

            var query = _context.StockBatches.AsNoTracking()
                .Include(b => b.Product)
                .Include(b => b.Supplier)
                .Where(b => b.CreatedAt >= startUtc && b.CreatedAt < endUtc);

            if (supplierId.HasValue)
                query = query.Where(b => b.SupplierId == supplierId.Value);

            var batches = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();

            var rows = batches.Select(b =>
            {
                var local = TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.SpecifyKind(b.CreatedAt, DateTimeKind.Utc), BizTz);
                var qty = b.PurchasePacks > 0 && b.UnitsPerPack > 0
                    ? b.PurchasePacks * b.UnitsPerPack
                    : b.Quantity;
                var gross = b.GrossPurchaseTotal > 0 ? b.GrossPurchaseTotal : b.PurchasePrice * qty;
                var net = Math.Max(0, gross - b.DiscountAmount);
                return new
                {
                    Date = local.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                    Supplier = b.Supplier?.Name ?? "—",
                    Product = b.Product?.Name ?? $"#{b.ProductId}",
                    Qty = qty,
                    UnitCost = b.PurchasePrice,
                    Gross = gross,
                    Discount = b.DiscountAmount,
                    Net = net
                };
            }).ToList();

            return Ok(new
            {
                Type = "suppliers",
                Title = "Tedarikçi / alış raporu",
                Label = label,
                Columns = new[] { "Tarih", "Tedarikçi", "Ürün", "Adet", "Birim maliyet", "Brüt", "İndirim", "Net" },
                Rows = rows,
                Summary = new
                {
                    BatchCount = rows.Count,
                    NetTotal = rows.Sum(r => r.Net)
                }
            });
        }

        private async Task<IActionResult> CustomerReportAsync(
            string? period, string? date, string? from, string? to,
            string? paymentMethod, string? customerNote)
        {
            var (startUtc, endUtc, label) = ResolveRange(from, to, period, date);

            // Müşteri = veresiye satışlar (Ortaklar / Personel / Öğrenci) + açıklama
            var query = _context.Sales.AsNoTracking()
                .Include(s => s.SaleItems)
                .ThenInclude(i => i.Product)
                .Where(s => s.CreatedAt >= startUtc && s.CreatedAt < endUtc)
                .Where(s => s.PaymentMethod == PaymentMethod.Partners
                    || s.PaymentMethod == PaymentMethod.Personnel
                    || s.PaymentMethod == PaymentMethod.Student);

            if (!string.IsNullOrWhiteSpace(paymentMethod) &&
                Enum.TryParse<PaymentMethod>(paymentMethod, true, out var pm) &&
                (pm == PaymentMethod.Partners || pm == PaymentMethod.Personnel || pm == PaymentMethod.Student))
                query = query.Where(s => s.PaymentMethod == pm);

            if (!string.IsNullOrWhiteSpace(customerNote))
            {
                var q = customerNote.Trim();
                query = query.Where(s => s.PaymentNote != null && s.PaymentNote.Contains(q));
            }

            var sales = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();

            var rows = sales.Select(s =>
            {
                var local = TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc), BizTz);
                var products = string.Join(", ",
                    (s.SaleItems ?? new List<SaleItem>())
                    .Select(i => $"{i.Product?.Name ?? "#" + i.ProductId}×{i.Quantity:0.##}"));
                return new
                {
                    Date = local.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                    Type = PayLabel(s.PaymentMethod),
                    Customer = string.IsNullOrWhiteSpace(s.PaymentNote) ? "—" : s.PaymentNote,
                    Products = products,
                    Total = s.TotalAmount
                };
            }).ToList();

            // Özet: müşteri (açıklama) bazında grup
            var byCustomer = rows
                .GroupBy(r => r.Customer + "|" + r.Type)
                .Select(g => new
                {
                    Customer = g.First().Customer,
                    Type = g.First().Type,
                    Count = g.Count(),
                    Total = g.Sum(x => x.Total)
                })
                .OrderByDescending(x => x.Total)
                .ToList();

            return Ok(new
            {
                Type = "customers",
                Title = "Müşteri / veresiye raporu",
                Label = label,
                Columns = new[] { "Tarih", "Tip", "Müşteri / açıklama", "Ürünler", "Tutar" },
                Rows = rows,
                Summary = new
                {
                    SaleCount = rows.Count,
                    Total = rows.Sum(r => r.Total),
                    ByCustomer = byCustomer
                }
            });
        }

        private async Task<IActionResult> ExpenseReportAsync(
            string? period, string? date, string? from, string? to, string? expenseType)
        {
            var (startUtc, endUtc, label) = ResolveRange(from, to, period, date);
            var startLocal = TimeZoneInfo.ConvertTimeFromUtc(startUtc, BizTz).Date;
            var endLocal = TimeZoneInfo.ConvertTimeFromUtc(endUtc, BizTz).Date;

            var query = _context.Expenses.AsNoTracking()
                .Where(e => e.Date >= startLocal && e.Date < endLocal);

            if (!string.IsNullOrWhiteSpace(expenseType) &&
                Enum.TryParse<ExpenseType>(expenseType, true, out var et))
                query = query.Where(e => e.ExpenseType == et);

            var list = await query.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).ToListAsync();

            string ExpLabel(ExpenseType t) => t switch
            {
                ExpenseType.Bank => "Banka",
                ExpenseType.Cash => "Kasa",
                ExpenseType.Partners => "Ortaklar",
                ExpenseType.Personnel => "Personel",
                _ => t.ToString()
            };

            var rows = list.Select(e => new
            {
                Date = e.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                Type = ExpLabel(e.ExpenseType),
                Description = e.Description ?? "",
                Amount = e.Amount
            }).ToList();

            return Ok(new
            {
                Type = "expenses",
                Title = "Harcama raporu",
                Label = label,
                Columns = new[] { "Tarih", "Tip", "Açıklama", "Tutar" },
                Rows = rows,
                Summary = new { Count = rows.Count, Total = rows.Sum(r => r.Amount) }
            });
        }

        private async Task<IActionResult> StockReportAsync(int? productId, int? pricePoolId)
        {
            var productsQuery = _context.Products.AsNoTracking()
                .Where(p => !p.Name.StartsWith("[SİLİNDİ]"));
            if (productId.HasValue) productsQuery = productsQuery.Where(p => p.Id == productId.Value);
            if (pricePoolId.HasValue) productsQuery = productsQuery.Where(p => p.PricePoolId == pricePoolId.Value);

            var products = await productsQuery.ToListAsync();
            var stock = await _context.StockBatches.AsNoTracking()
                .Where(b => b.Quantity > 0)
                .GroupBy(b => b.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Qty = g.Sum(x => x.Quantity),
                    Batches = g.Count(),
                    NearestExpiry = g.Where(x => x.ExpirationDate != null).Min(x => x.ExpirationDate)
                })
                .ToDictionaryAsync(x => x.ProductId);

            var pools = await _context.PricePools.AsNoTracking()
                .ToDictionaryAsync(p => p.Id, p => p.Name);

            var rows = products.Select(p =>
            {
                stock.TryGetValue(p.Id, out var s);
                return new
                {
                    Name = p.Name,
                    Barcode = p.Barcode ?? "",
                    PricePool = p.PricePoolId.HasValue && pools.ContainsKey(p.PricePoolId.Value)
                        ? pools[p.PricePoolId.Value] : "—",
                    Qty = s?.Qty ?? 0m,
                    Batches = s?.Batches ?? 0,
                    SellPrice = p.Price,
                    NearestExpiry = s?.NearestExpiry?.ToString("dd.MM.yyyy") ?? "—"
                };
            })
            .Where(r => r.Qty > 0 || productId.HasValue)
            .OrderBy(r => r.Name)
            .ToList();

            return Ok(new
            {
                Type = "stock",
                Title = "Stok durumu",
                Label = "Güncel",
                Columns = new[] { "Ürün", "Barkod", "Havuz", "Stok", "Parti", "Satış fiyatı", "En yakın SKT" },
                Rows = rows,
                Summary = new { ProductCount = rows.Count, TotalQty = rows.Sum(r => r.Qty) }
            });
        }
    }
}
