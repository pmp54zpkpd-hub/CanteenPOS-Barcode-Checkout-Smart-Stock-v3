namespace KantinOtomasyon.Domain.Entities
{
    /// <summary>Tek satırlık uygulama ayarları (Id=1).</summary>
    public class AppSettings : BaseEntity
    {
        /// <summary>Varsayılan satış fiyat çarpanı (maliyet × markup).</summary>
        public decimal DefaultMarkup { get; set; } = 1.5m;
    }
}
