using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Services;
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.Infrastructure.Services
{
    public class PricingService : IPricingService
    {
        private readonly AppDbContext _context;

        public PricingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PriceSuggestion> SuggestAsync(decimal casePrice, decimal quantityInCase, decimal markup = 1.5m)
        {
            if (quantityInCase <= 0)
                throw new ArgumentException("Koli adedi 0'dan büyük olmalıdır.", nameof(quantityInCase));

            // Varsayılan 1.5; UI'dan gelen çarpan geçersizse aynı kalır
            if (markup <= 0) markup = 1.5m;

            var unitCost = casePrice / quantityInCase;
            var rawSell = unitCost * markup;
            var suggested = await RoundUpAsync(rawSell);

            return new PriceSuggestion
            {
                UnitCost = Math.Round(unitCost, 4),
                RawSellPrice = Math.Round(rawSell, 2),
                SuggestedSellPrice = suggested
            };
        }

        public decimal RoundUp(decimal amount)
        {
            return RoundUpAsync(amount).GetAwaiter().GetResult();
        }

        private async Task<decimal> RoundUpAsync(decimal amount)
        {
            if (amount <= 0) return 0;

            var rules = await _context.RoundingRules
                .OrderBy(r => r.MinAmount)
                .ToListAsync();

            var rule = rules.FirstOrDefault(r => amount >= r.MinAmount && amount < r.MaxAmount)
                       ?? rules.LastOrDefault();

            if (rule == null || rule.Step <= 0)
            {
                // Varsayılan: 0-50 → 5, 50+ → 10
                var step = amount < 50m ? 5m : 10m;
                return CeilingToStep(amount, step);
            }

            return CeilingToStep(amount, rule.Step);
        }

        private static decimal CeilingToStep(decimal amount, decimal step)
        {
            if (step <= 0) return amount;
            var steps = Math.Ceiling(amount / step);
            return steps * step;
        }
    }
}
