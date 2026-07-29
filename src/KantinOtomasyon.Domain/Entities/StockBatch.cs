namespace KantinOtomasyon.Domain.Entities
{
    public class StockBatch : BaseEntity
    {
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public int? SupplierId { get; set; }
        public Supplier? Supplier { get; set; }
    }
}
