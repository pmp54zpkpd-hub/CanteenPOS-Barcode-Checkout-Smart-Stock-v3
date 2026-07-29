using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PricePoolsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PricePoolsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool onlyActive = false)
        {
            var q = _context.PricePools.AsNoTracking().AsQueryable();
            if (onlyActive) q = q.Where(p => p.IsActive);
            var rows = await q.OrderBy(p => p.BasePrice).ThenBy(p => p.Name).ToListAsync();
            return Ok(rows.Select(p => new
            {
                p.Id,
                p.Name,
                p.BasePrice,
                p.BasketCount,
                p.IsActive,
                Label = $"{p.Name} ({p.BasePrice:0.##} TL · {p.BasketCount} sepet)"
            }));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PricePoolRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { Message = "Havuz adı gerekli." });
            if (request.BasePrice <= 0)
                return BadRequest(new { Message = "Taban fiyat 0'dan büyük olmalı." });
            if (request.BasketCount <= 0)
                return BadRequest(new { Message = "Sepet sayısı 0'dan büyük olmalı." });

            var entity = new PricePool
            {
                Name = request.Name.Trim(),
                BasePrice = request.BasePrice,
                BasketCount = request.BasketCount,
                IsActive = request.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            _context.PricePools.Add(entity);
            await _context.SaveChangesAsync();
            return Ok(entity);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] PricePoolRequest request)
        {
            var entity = await _context.PricePools.FindAsync(id);
            if (entity == null) return NotFound(new { Message = "Havuz bulunamadı." });

            if (!string.IsNullOrWhiteSpace(request.Name))
                entity.Name = request.Name.Trim();
            if (request.BasePrice > 0) entity.BasePrice = request.BasePrice;
            if (request.BasketCount > 0) entity.BasketCount = request.BasketCount;
            entity.IsActive = request.IsActive;

            await _context.SaveChangesAsync();
            return Ok(entity);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.PricePools.FindAsync(id);
            if (entity == null) return NotFound(new { Message = "Havuz bulunamadı." });
            entity.IsActive = false;
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Pasifleştirildi.", Id = id });
        }
    }

    public class PricePoolRequest
    {
        public string Name { get; set; } = "";
        public decimal BasePrice { get; set; }
        public int BasketCount { get; set; } = 1;
        public bool IsActive { get; set; } = true;
    }
}
