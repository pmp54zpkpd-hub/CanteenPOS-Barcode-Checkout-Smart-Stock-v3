using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Enums;
using KantinOtomasyon.Domain.Interfaces;
using KantinOtomasyon.Domain.Services;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SalesController : ControllerBase
    {
        private readonly IRepository<Sale> _saleRepository;
        private readonly IStockDeductionService _stockDeduction;
        private readonly IUnitOfWork _unitOfWork;
        private readonly AppDbContext _context;

        public SalesController(
            IRepository<Sale> saleRepository,
            IStockDeductionService stockDeduction,
            IUnitOfWork unitOfWork,
            AppDbContext context)
        {
            _saleRepository = saleRepository;
            _stockDeduction = stockDeduction;
            _unitOfWork = unitOfWork;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var items = await _saleRepository.GetAllAsync();
            return Ok(items);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Sale sale)
        {
            if (sale.SaleItems == null || !sale.SaleItems.Any())
                return BadRequest(new { Message = "Sepet boş olamaz." });

            // Sunucu tarafı fiyat: istemci tutarına güvenilmez
            decimal computedTotal = 0;
            foreach (var item in sale.SaleItems)
            {
                if (item.Quantity <= 0)
                    return BadRequest(new { Message = "Satır miktarı 0'dan büyük olmalı." });

                var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == item.ProductId);
                if (product == null)
                    return BadRequest(new { Message = $"Ürün bulunamadı: #{item.ProductId}" });
                if (product.Name.StartsWith("[SİLİNDİ]"))
                    return BadRequest(new { Message = $"'{product.Name.Replace("[SİLİNDİ] ", "")}' arşivlenmiş; satılamaz." });

                item.UnitPrice = product.Price;
                computedTotal += item.Quantity * product.Price;
            }

            sale.TotalAmount = Math.Round(computedTotal, 2);
            sale.CreatedAt = DateTime.UtcNow;

            var method = sale.PaymentMethod;
            // Kart yeni satışta kabul edilmez (eski kayıtlar kalır)
            if (method == PaymentMethod.Card)
                return BadRequest(new { Message = "Kart ödemesi kaldırıldı. Nakit, Ortaklar, Personel veya Öğrenci seç." });

            var needsNote = method == PaymentMethod.Partners
                || method == PaymentMethod.Personnel
                || method == PaymentMethod.Student;

            if (needsNote)
            {
                if (string.IsNullOrWhiteSpace(sale.PaymentNote))
                    return BadRequest(new { Message = "Bu ödeme tipi için açıklama zorunlu." });
                sale.PaymentNote = sale.PaymentNote.Trim();
                sale.GivenAmount = sale.TotalAmount;
                sale.ChangeAmount = 0;
            }
            else if (method == PaymentMethod.Cash)
            {
                if (sale.GivenAmount < sale.TotalAmount)
                    return BadRequest(new { Message = "Alınan para toplam tutardan küçük olamaz." });
                sale.ChangeAmount = sale.GivenAmount - sale.TotalAmount;
                sale.PaymentNote = null;
            }
            else
            {
                return BadRequest(new { Message = "Geçersiz ödeme tipi." });
            }

            var deduction = await _stockDeduction.DeductForSaleAsync(sale);
            if (!deduction.Success)
                return BadRequest(new { Message = deduction.ErrorMessage });

            await _saleRepository.AddAsync(sale);
            await _unitOfWork.CompleteAsync();

            return Ok(new
            {
                Message = "Satış başarıyla gerçekleşti.",
                Total = sale.TotalAmount,
                Given = sale.GivenAmount,
                Change = sale.ChangeAmount,
                PaymentMethod = sale.PaymentMethod.ToString(),
                PaymentNote = sale.PaymentNote
            });
        }
    }
}
