using System.Globalization;
using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SettingsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static readonly TimeZoneInfo BizTz = ResolveBizTz();

        public SettingsController(AppDbContext context)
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

        private async Task<AppSettings> GetOrCreateAsync()
        {
            var row = await _context.AppSettings.FirstOrDefaultAsync(s => s.Id == 1);
            if (row != null) return row;

            row = new AppSettings
            {
                Id = 1,
                DefaultMarkup = 1.5m,
                OpeningCash = 0m,
                CreatedAt = DateTime.UtcNow
            };
            _context.AppSettings.Add(row);
            await _context.SaveChangesAsync();
            return row;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var s = await GetOrCreateAsync();
            return Ok(new
            {
                s.Id,
                DefaultMarkup = s.DefaultMarkup,
                OpeningCash = s.OpeningCash
            });
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] SettingsUpdateRequest request)
        {
            var s = await GetOrCreateAsync();

            if (request.DefaultMarkup.HasValue)
            {
                if (request.DefaultMarkup.Value <= 0)
                    return BadRequest(new { Message = "Çarpan 0'dan büyük olmalı." });
                s.DefaultMarkup = request.DefaultMarkup.Value;
            }

            if (request.OpeningCash.HasValue)
            {
                if (request.OpeningCash.Value < 0)
                    return BadRequest(new { Message = "Başlangıç kasa negatif olamaz." });
                s.OpeningCash = request.OpeningCash.Value;

                // Bugünün kasa kaydına da yansıt
                var todayLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BizTz).Date;
                var cash = await _context.CashDays.FirstOrDefaultAsync(c => c.Date == todayLocal);
                if (cash != null)
                    cash.OpeningCash = s.OpeningCash;
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                s.Id,
                DefaultMarkup = s.DefaultMarkup,
                OpeningCash = s.OpeningCash
            });
        }
    }

    public class SettingsUpdateRequest
    {
        public decimal? DefaultMarkup { get; set; }
        public decimal? OpeningCash { get; set; }
    }
}
