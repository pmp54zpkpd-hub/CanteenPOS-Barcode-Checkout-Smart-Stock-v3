using KantinOtomasyon.Domain.Entities;

namespace KantinOtomasyon.Domain.Services
{
    public class StockDeductionResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }

        public static StockDeductionResult Ok() => new() { Success = true };
        public static StockDeductionResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    }

    public interface IStockDeductionService
    {
        /// <summary>
        /// Satış kalemleri için stok düşer ve SaleItemBatch kayıtlarını SaleItem navigasyonuna ekler.
        /// SaveChanges çağırmaz; UnitOfWork tamamlar.
        /// </summary>
        Task<StockDeductionResult> DeductForSaleAsync(Sale sale);
    }
}
