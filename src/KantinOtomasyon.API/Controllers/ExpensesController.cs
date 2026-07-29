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
    public class ExpensesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static readonly TimeZoneInfo BizTz = ResolveBizTz();

        public ExpensesController(AppDbContext context)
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

        private static DateTime ParseDay(string? date)
        {
            if (!string.IsNullOrWhiteSpace(date) &&
                DateTime.TryParseExact(date.Trim(), new[] { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified);

            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? date = null, [FromQuery] string? type = null, [FromQuery] int take = 200)
        {
            var query = _context.Expenses.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(date))
            {
                var day = ParseDay(date);
                query = query.Where(e => e.Date == day);
            }

            if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<ExpenseType>(type, true, out var et))
                query = query.Where(e => e.ExpenseType == et);

            var rows = await query
                .OrderByDescending(e => e.Date)
                .ThenByDescending(e => e.Id)
                .Take(Math.Clamp(take, 1, 1000))
                .Select(e => new
                {
                    e.Id,
                    Date = e.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ExpenseType = e.ExpenseType.ToString(),
                    ExpenseTypeLabel = e.ExpenseType == ExpenseType.Bank ? "Banka"
                        : e.ExpenseType == ExpenseType.Cash ? "Kasa"
                        : e.ExpenseType == ExpenseType.Partners ? "Ortaklar"
                        : "Personel",
                    e.Description,
                    e.Amount,
                    e.CreatedAt
                })
                .ToListAsync();

            return Ok(rows);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ExpenseCreateRequest request)
        {
            if (request.Amount <= 0)
                return BadRequest(new { Message = "Tutar 0'dan büyük olmalı." });

            if (!Enum.TryParse<ExpenseType>(request.ExpenseType, true, out var et))
                return BadRequest(new { Message = "Harcama tipi: Bank, Cash, Partners, Personnel." });

            var day = ParseDay(request.Date);
            var entity = new Expense
            {
                Date = day,
                ExpenseType = et,
                Description = (request.Description ?? "").Trim(),
                Amount = request.Amount,
                CreatedAt = DateTime.UtcNow
            };
            _context.Expenses.Add(entity);
            await _context.SaveChangesAsync();
            return Ok(new
            {
                entity.Id,
                Date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ExpenseType = et.ToString(),
                entity.Description,
                entity.Amount
            });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var row = await _context.Expenses.FindAsync(id);
            if (row == null) return NotFound(new { Message = "Harcama bulunamadı." });
            _context.Expenses.Remove(row);
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Silindi.", Id = id });
        }
    }

    public class ExpenseCreateRequest
    {
        public string? Date { get; set; }
        public string ExpenseType { get; set; } = "Cash";
        public string? Description { get; set; }
        public decimal Amount { get; set; }
    }
}
