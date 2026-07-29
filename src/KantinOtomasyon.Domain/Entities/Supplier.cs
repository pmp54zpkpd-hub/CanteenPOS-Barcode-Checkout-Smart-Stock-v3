using System.Collections.Generic;

namespace KantinOtomasyon.Domain.Entities
{
    public class Supplier : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }

        public ICollection<StockBatch> StockBatches { get; set; } = new List<StockBatch>();
        public ICollection<PriceLog> PriceLogs { get; set; } = new List<PriceLog>();
    }
}
