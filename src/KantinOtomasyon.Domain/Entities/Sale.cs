using System.Collections.Generic;
using KantinOtomasyon.Domain.Enums;

namespace KantinOtomasyon.Domain.Entities
{
    public class Sale : BaseEntity
    {
        public decimal TotalAmount { get; set; }
        public decimal GivenAmount { get; set; }
        public decimal ChangeAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    }
}
