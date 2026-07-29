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

        public SettingsController(AppDbContext context)
        {
            _context = context;
        }

        private async Task<AppSettings> GetOrCreateAsync()
        {
            var row = await _context.AppSettings.FirstOrDefaultAsync(s => s.Id == 1);
            if (row != null) return row;

            row = new AppSettings { Id = 1, DefaultMarkup = 1.5m, CreatedAt = DateTime.UtcNow };
            _context.AppSettings.Add(row);
            await _context.SaveChangesAsync();
            return row;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var s = await GetOrCreateAsync();
            return Ok(new { s.Id, DefaultMarkup = s.DefaultMarkup });
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] SettingsUpdateRequest request)
        {
            if (request.DefaultMarkup <= 0)
                return BadRequest(new { Message = "Çarpan 0'dan büyük olmalı." });

            var s = await GetOrCreateAsync();
            s.DefaultMarkup = request.DefaultMarkup;
            await _context.SaveChangesAsync();
            return Ok(new { s.Id, DefaultMarkup = s.DefaultMarkup });
        }
    }

    public class SettingsUpdateRequest
    {
        public decimal DefaultMarkup { get; set; } = 1.5m;
    }
}
