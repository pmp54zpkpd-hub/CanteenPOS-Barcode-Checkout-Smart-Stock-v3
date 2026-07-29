using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace KantinOtomasyon.Domain.Entities
{
    public class Product : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public decimal Price { get; set; }
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        /// <summary>Reçeteli ürün (ör. tost) — kendi stoğu düşülmez, hammaddeler düşülür.</summary>
        public bool IsRecipeProduct { get; set; }

        /// <summary>false ise satışta stok düşülmez (jenerik hızlı ürün).</summary>
        public bool IsStockTracking { get; set; } = true;

        /// <summary>POS hızlı satış butonunda gösterilsin mi.</summary>
        public bool IsQuickSale { get; set; }

        public string? ButtonColor { get; set; }

        /// <summary>Opsiyonel gramaj (son stok girişinden); Stok listesinde gösterilir.</summary>
        public string? Gramaj { get; set; }

        /// <summary>Fiyat havuzu (ürün cinsi); son girişte güncellenir.</summary>
        public int? PricePoolId { get; set; }
        public PricePool? PricePool { get; set; }

        public ICollection<ProductRecipe> Recipes { get; set; } = new List<ProductRecipe>();

        [NotMapped]
        public object? RecipeIngredients { get; set; }
    }
}
