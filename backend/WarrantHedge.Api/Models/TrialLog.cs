namespace WarrantHedge.Api.Models
{
    public class TrialLog
    {
        public int LogId { get; set; }
        public string WarrantId { get; set; } = "";
        public decimal MarketPrice { get; set; }    // 標的股價
        public decimal TheoryPrice { get; set; }    // 理論價值
        public decimal HedgeQty { get; set; }       // 建議避險張數
        public DateTime CreatedTime { get; set; }      // 存檔時間
    }
}
