namespace KantinOtomasyon.Domain.Entities
{
    public class RoundingRule : BaseEntity
    {
        public decimal MinAmount { get; set; }
        public decimal MaxAmount { get; set; }
        public decimal Step { get; set; } // Örn: 5.00 veya 10.00
    }
}