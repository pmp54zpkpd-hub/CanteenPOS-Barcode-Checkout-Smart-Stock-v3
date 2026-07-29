namespace KantinOtomasyon.Domain.Services
{
    public class PriceSuggestion
    {
        public decimal UnitCost { get; set; }
        public decimal RawSellPrice { get; set; }
        public decimal SuggestedSellPrice { get; set; }
    }

    public interface IPricingService
    {
        Task<PriceSuggestion> SuggestAsync(decimal casePrice, decimal quantityInCase);
        decimal RoundUp(decimal amount);
    }
}
