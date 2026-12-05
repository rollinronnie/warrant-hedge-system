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

        // POST /api/warrants/030038/trials
        // Header: Idempotency-Key: <UUID> Body: { "marketPrice": 525 }
        [HttpPost("{id}/trials")]
        public async Task<ActionResult<TrialLog>> SaveTrial(
            string id, 
            [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
            [FromBody] SaveTrialRequest request)
        {
            if (idempotencyKey is null || idempotencyKey == Guid.Empty)
                return Problem(statusCode: 400, title: "缺少 Idempotency-Key", detail: "請在 header 帶入 Idempotency-Key (UUID)");

            if (request.MarketPrice <= 0)
                return Problem(statusCode: 400, title: "標的股價不正確", detail: "標的股價必須大於 0");

            var warrant = await _db.GetWarrantAsync(id);
            if (warrant == null)
                return Problem(statusCode: 404, title: "找不到權證", detail: $"權證代碼 {id} 不存在");

            // 後端重新計算，不信任前端傳來的結果
            var result = _calculator.Calculate(warrant, request.MarketPrice);

            // 第一次：寫入成功，回 201
            var log = await _db.InsertTrialAsync(result, idempotencyKey.Value);
            if (log is not null)
                return StatusCode(StatusCodes.Status201Created, log);

            // 重送：同一個 key 已經存過，查出第一筆
            var existing = await _db.GetTrialByRequestIdAsync(idempotencyKey.Value);
            if (existing is null)
                return Problem(statusCode: 500, title: "存檔失敗", detail: "請稍候再試");

            // 同一個 key 但內容不同 → 422
            if (existing.WarrantId != result.WarrantId || existing.MarketPrice != result.MarketPrice)
                return Problem(statusCode: 422, title: "Idempotency-Key 重複使用", detail: "這個 Idempotency-Key 已用於不同的試算內容");

            // 內容相同 → 回傳第一次的結果，不重複寫入
            return Ok(existing);
        }

        // GET /api/warrants/030038/trials
        // 最近 10 筆存檔紀錄
        [HttpGet("{id}/trials")]
        public async Task<ActionResult<IEnumerable<TrialLog>>> GetTrials(string id)
        {
            var trials = await _db.GetRecentTrialsAsync(id);
            return Ok(trials);
        }
    }
}
