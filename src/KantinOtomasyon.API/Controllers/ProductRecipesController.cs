using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Interfaces;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    public class RecipeCreateRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public decimal Price { get; set; }
        public int CategoryId { get; set; } = 1;
        public bool IsQuickSale { get; set; } = false;
        public string? ButtonColor { get; set; } = "#fd7e14";
        public List<RecipeLineDto> Ingredients { get; set; } = new();
    }

    public class RecipeLineDto
    {
        public int IngredientProductId { get; set; }
        public decimal QuantityNeeded { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class ProductRecipesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IUnitOfWork _unitOfWork;

        public ProductRecipesController(AppDbContext context, IUnitOfWork unitOfWork)
        {
            _context = context;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var recipes = await _context.ProductRecipes
                .Include(r => r.ParentProduct)
                .Include(r => r.IngredientProduct)
                .ToListAsync();
            return Ok(recipes);
        }

        [HttpGet("by-product/{productId:int}")]
        public async Task<IActionResult> GetByProduct(int productId)
        {
            var recipes = await _context.ProductRecipes
                .Include(r => r.IngredientProduct)
                .Where(r => r.ParentProductId == productId)
                .ToListAsync();
            return Ok(recipes);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRecipeProduct([FromBody] RecipeCreateRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { Message = "Ürün adı zorunlu." });

            if (request.Ingredients == null || request.Ingredients.Count == 0)
                return BadRequest(new { Message = "En az bir hammadde ekleyin." });

            var categoryId = request.CategoryId;
            var categoryExists = await _context.Categories.AnyAsync(c => c.Id == categoryId);
            if (!categoryExists)
            {
                var cat = new Category { Name = "Genel", CreatedAt = DateTime.UtcNow };
                _context.Categories.Add(cat);
                await _context.SaveChangesAsync();
                categoryId = cat.Id;
            }

            var barcode = string.IsNullOrWhiteSpace(request.Barcode)
                ? null
                : request.Barcode.Trim();

            if (string.IsNullOrEmpty(barcode))
                return BadRequest(new { Message = "Reçete barkodu zorunlu (sen yaz)." });

            if (request.Price <= 0)
                return BadRequest(new { Message = "Satış fiyatı zorunlu (sen yaz). Hammadde fiyatı kullanılmaz." });

            var barcodeTaken = await _context.Products.AnyAsync(p => p.Barcode == barcode);
            if (barcodeTaken)
                return BadRequest(new { Message = "Bu barkod başka üründe kayıtlı." });

            var validLines = request.Ingredients
                .Where(l => l.IngredientProductId > 0 && l.QuantityNeeded > 0)
                .ToList();
            if (validLines.Count == 0)
                return BadRequest(new { Message = "En az bir geçerli hammadde ve miktar girin." });

            foreach (var line in validLines)
            {
                var exists = await _context.Products.AnyAsync(p => p.Id == line.IngredientProductId && !p.IsRecipeProduct);
                if (!exists)
                    return BadRequest(new { Message = $"Hammadde bulunamadı (#{line.IngredientProductId}). Önce Giriş’ten stoğa ekleyin." });
            }

            var product = new Product
            {
                Name = request.Name.Trim(),
                Barcode = barcode,
                Price = request.Price, // elle girilen satış fiyatı — hammadde maliyetinden hesaplanmaz
                CategoryId = categoryId,
                IsRecipeProduct = true,
                IsStockTracking = true,
                IsQuickSale = request.IsQuickSale,
                ButtonColor = request.ButtonColor,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            foreach (var line in validLines)
            {
                _context.ProductRecipes.Add(new ProductRecipe
                {
                    ParentProductId = product.Id,
                    IngredientProductId = line.IngredientProductId,
                    QuantityNeeded = line.QuantityNeeded,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _unitOfWork.CompleteAsync();

            var created = await _context.ProductRecipes
                .AsNoTracking()
                .Include(r => r.IngredientProduct)
                .Where(r => r.ParentProductId == product.Id)
                .Select(r => new
                {
                    r.Id,
                    r.ParentProductId,
                    r.IngredientProductId,
                    IngredientName = r.IngredientProduct != null ? r.IngredientProduct.Name : null,
                    r.QuantityNeeded
                })
                .ToListAsync();

            return Ok(new
            {
                Product = new
                {
                    product.Id,
                    product.Name,
                    product.Barcode,
                    product.Price,
                    product.IsRecipeProduct
                },
                Recipes = created,
                Message = $"Reçete kaydedildi. Barkod: {product.Barcode} · Fiyat: {product.Price:0.##} TL"
            });
        }

        /// <summary>Reçeteli ürünü ve reçete satırlarını siler.</summary>
        [HttpDelete("{parentProductId:int}")]
        public async Task<IActionResult> DeleteRecipeProduct(int parentProductId)
        {
            var product = await _context.Products.FindAsync(parentProductId);
            if (product == null)
                return NotFound(new { Message = "Reçete ürünü bulunamadı." });
            if (!product.IsRecipeProduct)
                return BadRequest(new { Message = "Bu ürün reçeteli değil." });

            var lines = await _context.ProductRecipes
                .Where(r => r.ParentProductId == parentProductId)
                .ToListAsync();
            _context.ProductRecipes.RemoveRange(lines);

            var hasSales = await _context.SaleItems.AnyAsync(s => s.ProductId == parentProductId);
            if (hasSales)
            {
                product.IsQuickSale = false;
                product.Name = product.Name.StartsWith("[SİLİNDİ]")
                    ? product.Name
                    : $"[SİLİNDİ] {product.Name}";
                product.Barcode = null;
                await _unitOfWork.CompleteAsync();
                return Ok(new
                {
                    Message = "Reçete silindi. Satış geçmişi olduğu için ürün kartı arşivlendi.",
                    SoftDeleted = true,
                    Id = parentProductId
                });
            }

            _context.Products.Remove(product);
            await _unitOfWork.CompleteAsync();
            return Ok(new { Message = "Reçete silindi.", SoftDeleted = false, Id = parentProductId });
        }
    }
}
