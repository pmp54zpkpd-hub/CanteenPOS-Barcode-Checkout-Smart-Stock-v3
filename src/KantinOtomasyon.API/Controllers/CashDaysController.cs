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
    public class CashDaysController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static readonly TimeZoneInfo BizTz = ResolveBizTz();

        public CashDaysController(AppDbContext context)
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

        private static (DateTime startUtc, DateTime endUtc, DateTime localDay) DayRange(string? date)
        {
            DateTime localDay;
            if (!string.IsNullOrWhiteSpace(date) &&
                DateTime.TryParseExact(date.Trim(), new[] { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                localDay = DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified);
            else
                localDay = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;

            var startUtc = TimeZoneInfo.ConvertTimeToUtc(localDay, BizTz);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(localDay.AddDays(1), BizTz);
            return (startUtc, endUtc, localDay);
        }

        private async Task<decimal> ComputeEndCashAsync(CashDay cash, DateTime localDay, DateTime startUtc, DateTime endUtc)
        {
            var cashSales = await _context.Sales.AsNoTracking()
                .Where(s => s.CreatedAt >= startUtc && s.CreatedAt < endUtc && s.PaymentMethod == PaymentMethod.Cash)
                .SumAsync(s => (decimal?)s.TotalAmount) ?? 0m;

            var expenses = await _context.Expenses.AsNoTracking()
                .Where(e => e.Date == localDay)
                .ToListAsync();

            var cashExpense = expenses.Where(e => e.ExpenseType == ExpenseType.Cash).Sum(e => e.Amount);
            var partners = expenses.Where(e => e.ExpenseType == ExpenseType.Partners).Sum(e => e.Amount);
            var personnel = expenses.Where(e => e.ExpenseType == ExpenseType.Personnel).Sum(e => e.Amount);

            return cash.OpeningCash + cashSales - cash.BankDeposit - cashExpense - partners - personnel;
        }

        private async Task<CashDay> GetOrCreateAsync(DateTime localDay)
        {
            var row = await _context.CashDays.FirstOrDefaultAsync(c => c.Date == localDay);
            if (row != null) return row;

            // Önceki günün net gün sonu → bu günün başlangıcı
            var prevDay = localDay.AddDays(-1);
            var prev = await _context.CashDays.AsNoTracking().FirstOrDefaultAsync(c => c.Date == prevDay);
            decimal opening = 0;
            if (prev != null)
            {
                var prevStart = TimeZoneInfo.ConvertTimeToUtc(prevDay, BizTz);
                var prevEnd = TimeZoneInfo.ConvertTimeToUtc(prevDay.AddDays(1), BizTz);
                var prevEndCash = await ComputeEndCashAsync(prev, prevDay, prevStart, prevEnd);
                opening = prev.CountedEndCash ?? prevEndCash;
            }

            row = new CashDay
            {
                Date = localDay,
                OpeningCash = opening,
                BankDeposit = 0,
                CashSurplusShortage = 0,
                SurplusNote = null,
                CountedEndCash = null,
                CreatedAt = DateTime.UtcNow
            };
            _context.CashDays.Add(row);
            await _context.SaveChangesAsync();
            return row;
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? date = null)
        {
            var (startUtc, endUtc, localDay) = DayRange(date);
            var cash = await GetOrCreateAsync(localDay);

            var sales = await _context.Sales
                .AsNoTracking()
                .Where(s => s.CreatedAt >= startUtc && s.CreatedAt < endUtc)
                .ToListAsync();

            var salesTotal = sales.Sum(s => s.TotalAmount);
            var cashSales = sales.Where(s => s.PaymentMethod == PaymentMethod.Cash).Sum(s => s.TotalAmount);
            var cardSales = sales.Where(s => s.PaymentMethod == PaymentMethod.Card).Sum(s => s.TotalAmount);
            var partnersSales = sales.Where(s => s.PaymentMethod == PaymentMethod.Partners).Sum(s => s.TotalAmount);
            var personnelSales = sales.Where(s => s.PaymentMethod == PaymentMethod.Personnel).Sum(s => s.TotalAmount);
            var studentSales = sales.Where(s => s.PaymentMethod == PaymentMethod.Student).Sum(s => s.TotalAmount);

            var expenses = await _context.Expenses
                .AsNoTracking()
                .Where(e => e.Date == localDay)
                .ToListAsync();

            var cashExpense = expenses.Where(e => e.ExpenseType == ExpenseType.Cash).Sum(e => e.Amount);
            var partners = expenses.Where(e => e.ExpenseType == ExpenseType.Partners).Sum(e => e.Amount);
            var personnel = expenses.Where(e => e.ExpenseType == ExpenseType.Personnel).Sum(e => e.Amount);
            var bankExpense = expenses.Where(e => e.ExpenseType == ExpenseType.Bank).Sum(e => e.Amount);

            var endCash = cash.OpeningCash + cashSales - cash.BankDeposit - cashExpense - partners - personnel;
            var counted = cash.CountedEndCash;
            var variance = counted.HasValue ? counted.Value - endCash : (decimal?)null;
            // Net: sayım varsa sayım, yoksa hesaplanan
            var netEnd = counted ?? endCash;

            string status;
            if (!counted.HasValue) status = "Sayım girilmedi";
            else if (variance == 0) status = "Denk";
            else if (variance > 0) status = $"Fazla {variance.Value:0.00} TL";
            else status = $"Eksik {Math.Abs(variance!.Value):0.00} TL";

            return Ok(new
            {
                Date = localDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                OpeningCash = cash.OpeningCash,
                SalesTotal = salesTotal,
                CashSales = cashSales,
                CardSales = cardSales,
                PartnersSales = partnersSales,
                PersonnelSales = personnelSales,
                StudentSales = studentSales,
                BankDeposit = cash.BankDeposit,
                CashExpense = cashExpense,
                Partners = partners,
                Personnel = personnel,
                BankExpense = bankExpense,
                EndCash = endCash,
                CountedEndCash = counted,
                NetEndCash = netEnd,
                Variance = variance,
                CashStatus = status,
                CashSurplusShortage = cash.CashSurplusShortage,
                SurplusNote = cash.SurplusNote ?? "",
                SaleCount = sales.Count,
                ExpenseCount = expenses.Count
            });
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] CashDayUpdateRequest request)
        {
            var (startUtc, endUtc, localDay) = DayRange(request.Date);
            var cash = await GetOrCreateAsync(localDay);

            if (request.OpeningCash.HasValue) cash.OpeningCash = request.OpeningCash.Value;
            if (request.BankDeposit.HasValue) cash.BankDeposit = request.BankDeposit.Value;
            if (request.SurplusNote != null) cash.SurplusNote = request.SurplusNote.Trim();

            if (request.CountedEndCash.HasValue)
            {
                cash.CountedEndCash = request.CountedEndCash.Value;
                var endCash = await ComputeEndCashAsync(cash, localDay, startUtc, endUtc);
                cash.CashSurplusShortage = cash.CountedEndCash.Value - endCash;
            }
            else if (request.ClearCounted == true)
            {
                cash.CountedEndCash = null;
            }

            if (request.CashSurplusShortage.HasValue && !request.CountedEndCash.HasValue)
                cash.CashSurplusShortage = request.CashSurplusShortage.Value;

            await _context.SaveChangesAsync();
            return await Get(localDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
    }

    public class CashDayUpdateRequest
    {
        public string? Date { get; set; }
        public decimal? OpeningCash { get; set; }
        public decimal? BankDeposit { get; set; }
        public decimal? CashSurplusShortage { get; set; }
        public string? SurplusNote { get; set; }
        public decimal? CountedEndCash { get; set; }
        public bool? ClearCounted { get; set; }
    }
}
