namespace KantinOtomasyon.Domain.Entities
{
    /// <summary>Excel KASA — günlük kasa takibi (manuel + hesaplanan alanlar).</summary>
    public class CashDay : BaseEntity
    {
        /// <summary>İş günü (İstanbul takvim günü, Unspecified midnight). Unique.</summary>
        public DateTime Date { get; set; }

        public decimal OpeningCash { get; set; }

        public decimal BankDeposit { get; set; }

        public decimal CashSurplusShortage { get; set; }

        public string? SurplusNote { get; set; }

        /// <summary>Sayım yapılan gün sonu kasa (manuel).</summary>
        public decimal? CountedEndCash { get; set; }
    }
}
