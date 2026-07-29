namespace KantinOtomasyon.Domain.Entities
{
    public class ProductRecipe : BaseEntity
    {
        // Ana ürün (Örn: Kaşarlı Tost - ID'si)
        public int ParentProductId { get; set; }
        public Product ParentProduct { get; set; } = null!;

        // Kullanılan hammadde (Örn: Kaşar Peyniri veya Dilim Ekmek - ID'si)
        public int IngredientProductId { get; set; }
        public Product IngredientProduct { get; set; } = null!;

        // Ne kadar gerekiyor? (Örn: 2 Dilim, 50 Gram vb.)
        public decimal QuantityNeeded { get; set; }
    }
}
