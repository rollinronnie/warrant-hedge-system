namespace WarrantHedge.Api.Models
{
    public class CalculationResult
    {
        public string WarrantId { get; set; } = "";
        public decimal MarketPrice { get; set; }    // 標的股價
        public decimal TheoryPrice { get; set; }    // 理論價值
        public decimal Delta {  get; set; }     // 0.8 , 0.5 , 0.2
        public decimal HedgeQty { get; set; }       // 建議避險張數
        public string Moneyness { get; set; } = "";     // ITM價內，ATM價平，OTM價外
    }
}
