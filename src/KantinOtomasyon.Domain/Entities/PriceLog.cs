namespace KantinOtomasyon.Domain.Entities
{
    public class PriceLog : BaseEntity
    {
        public int ProductId { get; set; }
        public int SupplierId { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal UnitCost { get; set; }

        public Product? Product { get; set; }
        public Supplier? Supplier { get; set; }
    }
}
