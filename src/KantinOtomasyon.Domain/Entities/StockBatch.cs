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

        /// <summary>Opsiyonel gramaj (örn: 500g, 1kg) — mal girişinde.</summary>
        public string? Gramaj { get; set; }

        /// <summary>Alış paket/koli adedi.</summary>
        public decimal PurchasePacks { get; set; } = 1;

        /// <summary>1 paketten üretilen satış birimi (dilim vb.).</summary>
        public decimal UnitsPerPack { get; set; } = 1;

        /// <summary>İndirim öncesi toplam alış tutarı.</summary>
        public decimal GrossPurchaseTotal { get; set; }

        /// <summary>O güne ait indirim tutarı.</summary>
        public decimal DiscountAmount { get; set; }

        public int? PricePoolId { get; set; }
        public PricePool? PricePool { get; set; }
    }
}
