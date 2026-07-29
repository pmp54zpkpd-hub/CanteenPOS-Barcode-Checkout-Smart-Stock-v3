using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Interfaces;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IRepository<Product> _productRepository;
        private readonly AppDbContext _context;
        private readonly IUnitOfWork _unitOfWork;

        public ProductsController(
            IRepository<Product> productRepository,
            AppDbContext context,
            IUnitOfWork unitOfWork)
        {
            _productRepository = productRepository;
            _context = context;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool? quickSale = null, [FromQuery] string? barcode = null, [FromQuery] bool includeDeleted = false)
        {
            var query = _context.Products.AsQueryable();

            if (!includeDeleted)
                query = query.Where(p => !p.Name.StartsWith("[SİLİNDİ]"));

            if (quickSale == true)
                query = query.Where(p => p.IsQuickSale);

            if (!string.IsNullOrWhiteSpace(barcode))
            {
                // Önce barkod; ID eşlemesi sadece barkod bulunamazsa ve açıkça sayıysa
                var byBarcode = query.Where(p => p.Barcode == barcode);
                var list = await byBarcode.OrderBy(p => p.Name).ToListAsync();
                if (list.Count == 0 && int.TryParse(barcode, out var idLookup))
                {
                    list = await query.Where(p => p.Id == idLookup).ToListAsync();
                }
                return Ok(list);
            }

            var products = await query.OrderBy(p => p.Name).ToListAsync();
            return Ok(products);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return NotFound();
            return Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Product product)
        {
            await _productRepository.AddAsync(product);
            await _unitOfWork.CompleteAsync();
            return Ok(product);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, Product updated)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            product.Name = updated.Name;
            product.Barcode = updated.Barcode;
            product.Price = updated.Price;
            product.CategoryId = updated.CategoryId;
            product.IsRecipeProduct = updated.IsRecipeProduct;
            // Reçeteli üründe stok takibi kapatılamaz (hammaddeler düşmeli)
            product.IsStockTracking = product.IsRecipeProduct || updated.IsStockTracking;
            product.IsQuickSale = updated.IsQuickSale;
            product.ButtonColor = updated.ButtonColor;
            if (updated.Gramaj != null)
                product.Gramaj = string.IsNullOrWhiteSpace(updated.Gramaj) ? null : updated.Gramaj.Trim();
            // PricePoolId: 0 veya null = temizle; pozitif = ata
            if (updated.PricePoolId.HasValue)
                product.PricePoolId = updated.PricePoolId.Value > 0 ? updated.PricePoolId : null;

            await _unitOfWork.CompleteAsync();
            return Ok(product);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound(new { Message = "Ürün bulunamadı." });

            // Stok: satış maliyetine bağlı partileri SİLME (COGS bozulmasın)
            var batches = await _context.StockBatches.Where(b => b.ProductId == id).ToListAsync();
            var batchIds = batches.Select(b => b.Id).ToList();
            var usedBatchIds = await _context.SaleItemBatches
                .Where(sib => batchIds.Contains(sib.StockBatchId))
                .Select(sib => sib.StockBatchId)
                .Distinct()
                .ToListAsync();

            foreach (var b in batches)
            {
                if (usedBatchIds.Contains(b.Id))
                    b.Quantity = 0; // geçmiş maliyet kalsın
                else
                    _context.StockBatches.Remove(b);
            }

            // Hammadde olarak kullanılıyorsa reçeteyi bozma
            var usedAsIngredient = await _context.ProductRecipes.AnyAsync(r => r.IngredientProductId == id);
            if (usedAsIngredient)
                return BadRequest(new { Message = "Bu ürün bir reçetede hammadde. Önce reçeteyi sil veya güncelle." });

            var recipes = await _context.ProductRecipes
                .Where(r => r.ParentProductId == id)
                .ToListAsync();
            _context.ProductRecipes.RemoveRange(recipes);

            var hasSales = await _context.SaleItems.AnyAsync(s => s.ProductId == id);
            var hasPurchaseHistory = await _context.PriceLogs.AnyAsync(p => p.ProductId == id);
            var hasLinkedBatches = usedBatchIds.Count > 0;

            if (hasSales || hasPurchaseHistory || hasLinkedBatches)
            {
                product.IsQuickSale = false;
                product.Barcode = null; // barkod yeniden kullanılsın
                product.Name = product.Name.StartsWith("[SİLİNDİ]")
                    ? product.Name
                    : $"[SİLİNDİ] {product.Name}";
                await _unitOfWork.CompleteAsync();
                return Ok(new
                {
                    Message = "Stok kapatıldı. Alış/satış geçmişi korundu; ürün arşivlendi.",
                    SoftDeleted = true,
                    Id = id
                });
            }

            _context.Products.Remove(product);
            await _unitOfWork.CompleteAsync();
            return Ok(new { Message = "Ürün ve stokları silindi.", SoftDeleted = false, Id = id });
        }
    }
}
