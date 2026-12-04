using WarrantHedge.Api.Models;

namespace WarrantHedge.Api.Services
{
    public class HedgeCalculator
    {
        private const decimal DeltaItm = 0.8m;      // 價內
        private const decimal DeltaAtm = 0.5m;      // 價平
        private const decimal DeltaOtm = 0.2m;      // 價外

        public CalculationResult Calculate(Warrant warrant, decimal marketPrice)
        {
            // 防禦性檢查，標的價 <=0 回傳錯誤
            if (marketPrice <= 0)
                throw new ArgumentOutOfRangeException(nameof(marketPrice), "標的股價必須大於 0");

            // 股價先統一成 4 位小數，與 DB 的 Market_Price DECIMAL(18,4) 一致
            decimal s = Math.Round(marketPrice, 4, MidpointRounding.AwayFromZero);      // 標的價
            decimal k = warrant.StrikePrice;                                                                                           // 履約價
            decimal r = warrant.ConversionRatio;                                                                                 // 行使比例
            bool isCall = warrant.WarrantType == "CALL";

            // 理論價值：CALL = Max(0, (S-K)×R)，PUT = Max(0, (K-S)×R)
            decimal value = isCall ? (s - k) * r : (k - s) * r;
            decimal theoryPrice = Math.Max(0m, value);

            // 判斷價內、價平、價外，決定 Delta
            string moneyness;
            decimal delta;
            if (s == k)
            {
                moneyness = "ATM";
                delta = DeltaAtm;
            }
            else if ((isCall && s > k) || (!isCall && s < k))
            {
                moneyness = "ITM";
                delta = DeltaItm;
            }
            else
            {
                moneyness = "OTM";
                delta = DeltaOtm;
            }

            // 避險張數 = 庫存張數 × 行使比例 × Delta
            decimal hedgeQty = warrant.PositionQty * r * delta;

            // 四捨五入：明確指定 AwayFromZero（C#預設銀行家捨入）
            return new CalculationResult
            {
                WarrantId = warrant.WarrantId,
                MarketPrice = s,
                TheoryPrice = Math.Round(theoryPrice, 4, MidpointRounding.AwayFromZero),
                Delta = delta,
                HedgeQty = Math.Round(hedgeQty, 2, MidpointRounding.AwayFromZero),
                Moneyness = moneyness
            };
        }
    }
}
