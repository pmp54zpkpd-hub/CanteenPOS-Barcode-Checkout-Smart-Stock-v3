using KantinOtomasyon.Domain.Enums;

namespace KantinOtomasyon.Domain.Entities
{
    public class Expense : BaseEntity
    {
        /// <summary>İş günü (İstanbul takvim günü, Unspecified midnight).</summary>
        public DateTime Date { get; set; }

        public ExpenseType ExpenseType { get; set; }

        public string Description { get; set; } = string.Empty;

        public decimal Amount { get; set; }
    }
}
