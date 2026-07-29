using KantinOtomasyon.Domain.Services;
using Microsoft.AspNetCore.Mvc;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PricingController : ControllerBase
    {
        private readonly IPricingService _pricingService;

        public PricingController(IPricingService pricingService)
        {
            _pricingService = pricingService;
        }

        [HttpGet("suggest")]
        public async Task<IActionResult> Suggest(
            [FromQuery] decimal casePrice,
            [FromQuery] decimal qty,
            [FromQuery] decimal markup = 1.5m)
        {
            if (qty <= 0)
                return BadRequest(new { Message = "Adet 0'dan büyük olmalıdır." });

            try
            {
                var suggestion = await _pricingService.SuggestAsync(casePrice, qty, markup);
                return Ok(suggestion);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }
    }
}
