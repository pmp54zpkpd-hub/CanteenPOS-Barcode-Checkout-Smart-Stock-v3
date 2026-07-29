using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Interfaces;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    public class StockIntakeRequest
    {
        public int ProductId { get; set; }
        /// <summary>Satışa hazır adet (stoğa yazılır). Yoksa packs×unitsPerPack.</summary>
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public int? SupplierId { get; set; }
        public string? SupplierName { get; set; }
        public decimal? OverrideSellPrice { get; set; }
        public bool UpdateProductPrice { get; set; } = true;
        public string? Gramaj { get; set; }
        public decimal? PurchasePacks { get; set; }
        public decimal? UnitsPerPack { get; set; }
        public decimal? GrossPurchaseTotal { get; set; }
        public decimal? DiscountAmount { get; set; }
        public int? PricePoolId { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class StockBatchesController : ControllerBase
    {
        private readonly IRepository<StockBatch> _stockBatchRepository;
        private readonly AppDbContext _context;
        private readonly IUnitOfWork _unitOfWork;

        public StockBatchesController(
            IRepository<StockBatch> stockBatchRepository,
            AppDbContext context,
            IUnitOfWork unitOfWork)
        {
            _stockBatchRepository = stockBatchRepository;
            _context = context;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool onlyActive = true)
        {
            var query = _context.StockBatches
                .Include(b => b.Product)
                .Include(b => b.Supplier)
                .AsQueryable();

            if (onlyActive)
                query = query.Where(b => b.Quantity > 0);

            var batches = await query
                .OrderBy(b => b.Product!.Name)
                .ThenBy(b => b.ExpirationDate == null)
                .ThenBy(b => b.ExpirationDate)
                .Select(b => new
                {
                    b.Id,
                    b.ProductId,
                    ProductName = b.Product != null ? b.Product.Name : $"#{b.ProductId}",
                    b.Quantity,
                    b.PurchasePrice,
                    b.ExpirationDate,
                    b.Gramaj,
                    b.PurchasePacks,
                    b.UnitsPerPack,
                    b.GrossPurchaseTotal,
                    b.DiscountAmount,
                    b.PricePoolId,
                    b.CreatedAt,
                    b.SupplierId,
                    SupplierName = b.Supplier != null ? b.Supplier.Name : "—"
                })
                .ToListAsync();

            return Ok(batches);
        }

        /// <summary>Ürün bazında toplam stok özeti</summary>
        [HttpGet("summary")]
        public async Task<IActionResult> Summary()
        {
            var batches = await _context.StockBatches
                .AsNoTracking()
                .Where(b => b.Quantity > 0)
                .Select(b => new
                {
                    b.ProductId,
                    ProductName = b.Product != null ? b.Product.Name : ("#" + b.ProductId),
                    b.Quantity,
                    b.PurchasePrice,
                    b.ExpirationDate
                })
                .ToListAsync();

            var summary = batches
                .GroupBy(b => b.ProductId)
                .Select(g =>
                {
                    var first = g.First();
                    return new
                    {
                        ProductId = g.Key,
                        ProductName = first.ProductName,
                        TotalQuantity = g.Sum(x => x.Quantity),
                        BatchCount = g.Count(),
                        AvgPurchasePrice = g.Average(x => x.PurchasePrice),
                        NearestExpiry = g.Where(x => x.ExpirationDate != null).Select(x => x.ExpirationDate).DefaultIfEmpty().Min()
                    };
                })
                .OrderBy(x => x.ProductName)
                .ToList();

            return Ok(summary);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] StockIntakeRequest request)
        {
            var packs = request.PurchasePacks is > 0 ? request.PurchasePacks.Value : 0m;
            var units = request.UnitsPerPack is > 0 ? request.UnitsPerPack.Value : 0m;
            var readyQty = request.Quantity > 0
                ? request.Quantity
                : (packs > 0 && units > 0 ? packs * units : 0m);

            if (readyQty <= 0)
                return BadRequest(new { Message = "Satışa hazır adet 0'dan büyük olmalıdır." });
            if (request.PurchasePrice < 0)
                return BadRequest(new { Message = "Alış tutarı negatif olamaz." });
            if (string.IsNullOrWhiteSpace(request.SupplierName) && !(request.SupplierId > 0))
                return BadRequest(new { Message = "Tedarikçi zorunlu (örn: Migros)." });

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
                return BadRequest(new { Message = "Ürün bulunamadı." });
            if (product.IsRecipeProduct)
                return BadRequest(new { Message = "Reçeteli ürüne stok girilmez; hammadde stoğu gir." });

            var supplierId = await ResolveSupplierIdAsync(request.SupplierId, request.SupplierName);

            var gross = request.GrossPurchaseTotal ?? (request.PurchasePrice * readyQty);
            var discount = request.DiscountAmount ?? 0m;
            if (discount < 0) discount = 0;
            if (packs <= 0) packs = readyQty;
            if (units <= 0) units = 1;

            var batch = new StockBatch
            {
                ProductId = request.ProductId,
                Quantity = readyQty,
                PurchasePrice = request.PurchasePrice,
                ExpirationDate = request.ExpirationDate,
                SupplierId = supplierId,
                Gramaj = string.IsNullOrWhiteSpace(request.Gramaj) ? null : request.Gramaj.Trim(),
                PurchasePacks = packs,
                UnitsPerPack = units,
                GrossPurchaseTotal = gross,
                DiscountAmount = discount,
                PricePoolId = request.PricePoolId,
                CreatedAt = DateTime.UtcNow
            };

            await _stockBatchRepository.AddAsync(batch);

            if (request.UpdateProductPrice && request.OverrideSellPrice.HasValue)
                product.Price = request.OverrideSellPrice.Value;

            if (!string.IsNullOrWhiteSpace(request.Gramaj))
                product.Gramaj = request.Gramaj.Trim();

            if (request.PricePoolId.HasValue)
                product.PricePoolId = request.PricePoolId.Value;

            // Kalıcı alış geçmişi: net toplam (indirim sonrası)
            var totalPaid = Math.Max(0, gross - discount);
            if (totalPaid <= 0)
                totalPaid = request.PurchasePrice * readyQty;

            _context.PriceLogs.Add(new PriceLog
            {
                ProductId = request.ProductId,
                SupplierId = supplierId,
                PurchasePrice = totalPaid,
                UnitCost = request.PurchasePrice,
                CreatedAt = DateTime.UtcNow
            });

            await _unitOfWork.CompleteAsync();
            return Ok(new
            {
                Batch = batch,
                Log = new
                {
                    ProductId = request.ProductId,
                    ProductName = product.Name,
                    SupplierId = supplierId,
                    Quantity = readyQty,
                    UnitCost = request.PurchasePrice,
                    TotalPaid = totalPaid
                },
                Message = "Stok ve alış geçmişi kaydedildi."
            });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var batch = await _context.StockBatches.FindAsync(id);
            if (batch == null) return NotFound(new { Message = "Parti bulunamadı." });

            // Satış maliyet satırına bağlıysa silme — miktarı sıfırla (kâr hesabı bozulmasın)
            var usedInSales = await _context.SaleItemBatches.AnyAsync(s => s.StockBatchId == id);
            if (usedInSales)
            {
                batch.Quantity = 0;
                await _unitOfWork.CompleteAsync();
                return Ok(new { Message = "Parti satışta kullanılmış; silinmedi, miktar 0 yapıldı (maliyet korundu).", Id = id, Zeroed = true });
            }

            _context.StockBatches.Remove(batch);
            await _unitOfWork.CompleteAsync();
            return Ok(new { Message = "Parti silindi.", Id = id, Zeroed = false });
        }

        /// <summary>Elle stok artır / azalt (adet değişimi). Pozitif = ekle, negatif = düş.</summary>
        [HttpPost("adjust")]
        public async Task<IActionResult> Adjust([FromBody] StockAdjustRequest request)
        {
            if (request.ProductId <= 0)
                return BadRequest(new { Message = "Ürün seçilmedi." });
            if (request.QuantityDelta == 0)
                return BadRequest(new { Message = "Miktar 0 olamaz." });

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
                return BadRequest(new { Message = "Ürün bulunamadı." });

            if (product.IsRecipeProduct)
                return BadRequest(new { Message = "Reçeteli ürünün kendi stoğu yok; hammadde stoğunu ayarla." });

            if (request.QuantityDelta > 0)
            {
                if ((request.UnitCost ?? 0) < 0)
                    return BadRequest(new { Message = "Birim maliyet negatif olamaz." });
                // Yeni parti olarak ekle (elle artırma)
                var unitCost = request.UnitCost ?? 0;
                var batch = new StockBatch
                {
                    ProductId = request.ProductId,
                    Quantity = request.QuantityDelta,
                    PurchasePrice = unitCost,
                    ExpirationDate = request.ExpirationDate,
                    SupplierId = await ResolveSupplierIdAsync(null, request.Note ?? "Elle ekleme"),
                    CreatedAt = DateTime.UtcNow
                };
                await _stockBatchRepository.AddAsync(batch);
                await _unitOfWork.CompleteAsync();
                return Ok(new { Message = $"Stok +{request.QuantityDelta} eklendi.", Batch = batch });
            }

            // Negatif: FIFO ile düş
            var need = Math.Abs(request.QuantityDelta);
            var batches = await _context.StockBatches
                .Where(b => b.ProductId == request.ProductId && b.Quantity > 0)
                .OrderBy(b => b.ExpirationDate == null)
                .ThenBy(b => b.ExpirationDate)
                .ThenBy(b => b.CreatedAt)
                .ToListAsync();

            var available = batches.Sum(b => b.Quantity);
            if (available < need)
                return BadRequest(new { Message = $"Yetersiz stok. Mevcut: {available}, istenen düşüş: {need}" });

            var left = need;
            foreach (var b in batches)
            {
                if (left <= 0) break;
                var take = Math.Min(b.Quantity, left);
                b.Quantity -= take;
                left -= take;
            }

            await _unitOfWork.CompleteAsync();
            return Ok(new { Message = $"Stok -{need} düşüldü." });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateQuantity(int id, [FromBody] StockQuantityUpdate request)
        {
            var batch = await _context.StockBatches.FindAsync(id);
            if (batch == null) return NotFound(new { Message = "Parti bulunamadı." });
            if (request.Quantity < 0)
                return BadRequest(new { Message = "Miktar negatif olamaz." });

            batch.Quantity = request.Quantity;
            if (request.ExpirationDate.HasValue)
                batch.ExpirationDate = request.ExpirationDate;

            await _unitOfWork.CompleteAsync();
            return Ok(batch);
        }

        private async Task<int> ResolveSupplierIdAsync(int? supplierId, string? supplierName)
        {
            if (supplierId.HasValue && supplierId.Value > 0)
            {
                var exists = await _context.Suppliers.AnyAsync(s => s.Id == supplierId.Value);
                if (exists) return supplierId.Value;
            }

            var name = string.IsNullOrWhiteSpace(supplierName) ? "Belirtilmedi" : supplierName.Trim();
            var existing = await _context.Suppliers.FirstOrDefaultAsync(s => s.Name == name);
            if (existing != null) return existing.Id;

            var supplier = new Supplier { Name = name, CreatedAt = DateTime.UtcNow };
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();
            return supplier.Id;
        }
    }

    public class StockAdjustRequest
    {
        public int ProductId { get; set; }
        public decimal QuantityDelta { get; set; }
        public decimal? UnitCost { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public string? Note { get; set; }
    }

    public class StockQuantityUpdate
    {
        public decimal Quantity { get; set; }
        public DateTime? ExpirationDate { get; set; }
    }
}
