using System.Collections.Generic;

namespace KantinOtomasyon.Domain.Entities
{
    public class SaleItem : BaseEntity
    {
        public int SaleId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public Sale? Sale { get; set; }
        public Product? Product { get; set; }

        public ICollection<SaleItemBatch> SaleItemBatches { get; set; } = new List<SaleItemBatch>();
    }
}
