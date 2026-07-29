namespace KantinOtomasyon.Domain.Entities
{
    /// <summary>Fiyat havuzu / ürün cinsi (örn: 10 TL katları → 5 sepet).</summary>
    public class PricePool : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public int BasketCount { get; set; } = 1;
        public bool IsActive { get; set; } = true;
    }
}
