namespace KantinOtomasyon.Domain.Entities
{
    public class SaleItemBatch : BaseEntity
    {
        public int SaleItemId { get; set; }
        public int StockBatchId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }

        public SaleItem? SaleItem { get; set; }
        public StockBatch? StockBatch { get; set; }
    }
}
