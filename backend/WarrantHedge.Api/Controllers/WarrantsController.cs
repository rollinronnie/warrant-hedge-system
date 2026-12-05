using Microsoft.AspNetCore.Mvc;
using WarrantHedge.Api.Data;
using WarrantHedge.Api.Models;
using WarrantHedge.Api.Services;

namespace WarrantHedge.Api.Controllers
{
    [Route("api/warrants")]
    [ApiController]
    public class WarrantsController : ControllerBase
    {
        private readonly WarrantDb _db;
        private readonly HedgeCalculator _calculator;

        public WarrantsController(WarrantDb db, HedgeCalculator calculator)
        {
            _db = db;
            _calculator = calculator;
        }

        // GET /api/warrants?keyword=038
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Warrant>>> GetWarrants([FromQuery] string? keyword)
        {
            var warrants = await _db.SearchWarrantsAsync(keyword);
            return Ok(warrants);
        }

        // GET /api/warrants/030038/calculate?marketPrice=525
        // 即時試算
        [HttpGet("{id}/calculate")]
        public async Task<ActionResult<CalculationResult>> Calculate(string id, [FromQuery] decimal marketPrice)
        {
            if (marketPrice <= 0)
                return Problem(statusCode: 400, title: "標的股價不正確", detail: "標的股價必須大於 0");

            var warrant = await _db.GetWarrantAsync(id);
            if (warrant == null)
                return Problem(statusCode: 404, title: "找不到權證", detail: $"權證代碼 {id} 不存在");

            return Ok(_calculator.Calculate(warrant, marketPrice));
        }

    }
}
