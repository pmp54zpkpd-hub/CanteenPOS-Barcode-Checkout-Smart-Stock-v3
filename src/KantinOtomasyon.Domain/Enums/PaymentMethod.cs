namespace KantinOtomasyon.Domain.Enums
{
    public enum PaymentMethod
    {
        Cash = 0,
        /// <summary>Eski kayıtlar; yeni satışta kullanılmaz.</summary>
        Card = 1,
        Partners = 2,
        Personnel = 3,
        /// <summary>Öğrenci ön ödemeli — kasaya nakit girmez.</summary>
        Student = 4
    }
}
