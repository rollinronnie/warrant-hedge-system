namespace WarrantHedge.Api.Models
{
    public class Warrant
    {
        public string WarrantId { get; set; } = "";
        public decimal StrikePrice { get; set; }    // 履約價
        public decimal ConversionRatio { get; set; }    // 行使比例
        public string WarrantType { get; set; } = "";   // CALL or PUT
        public int PositionQty { get; set; }    // 庫存張數
    }
}
