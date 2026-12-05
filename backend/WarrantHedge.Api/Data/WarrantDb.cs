using Dapper;
using Microsoft.Data.SqlClient;
using WarrantHedge.Api.Models;

namespace WarrantHedge.Api.Data
{
    public class WarrantDb
    {
        private readonly string _connectionString;

        public WarrantDb(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("找不到連線字串 ConnectionStrings:Default");
        }

        // 權證列表
        public async Task<IEnumerable<Warrant>> SearchWarrantsAsync(string? keyword)
        {
            const string sql = @"
                               SELECT  Warrant_ID      AS WarrantId,
                                Strike_Price                    AS StrikePrice,
                                Conversion_Ratio         AS ConversionRatio,
                                Warrant_Type                AS  WarrantType,
                                Position_Qty                  AS PositionQty
                FROM dbo.Warrant_Master
                WHERE Warrant_ID LIKE '%' + @Keyword + '%'
                ORDER BY Warrant_ID;
                ";

            using var conn = new SqlConnection(_connectionString);
            return await conn.QueryAsync<Warrant>(sql, new
            {
                Keyword = (keyword ?? "").Trim()
            });
        }

        // 取得單一權證，找不到回傳 null
        public async Task<Warrant?> GetWarrantAsync(string warrantId)
        {
            const string sql = @"
                               SELECT  Warrant_ID       AS WarrantId,
                                Strike_Price                     AS StrikePrice,
                                Conversion_Ratio          AS ConversionRatio,
                                Warrant_Type                 AS  WarrantType,
                                Position_Qty                   AS PositionQty
                FROM dbo.Warrant_Master
                WHERE Warrant_ID = @WarrantId;
            ";

            using var conn = new SqlConnection(_connectionString);
            return await conn.QuerySingleOrDefaultAsync<Warrant>(sql, new { WarrantId = warrantId });
        }

        // 寫入試算紀錄，Request_ID 重複時回傳 null
        public async Task<TrialLog?> InsertTrialAsync(CalculationResult result, Guid requestId)
        {
            const string sql = @"
                INSERT INTO dbo.Warrant_Trial_Log
                    (Warrant_ID, Market_Price, Theory_Price, Hedge_Qty, Request_ID)
                OUTPUT INSERTED.Log_ID       AS LogId,
                       INSERTED.Warrant_ID         AS WarrantId,
                       INSERTED.Market_Price      AS MarketPrice,
                       INSERTED.Theory_Price      AS TheoryPrice,
                       INSERTED.Hedge_Qty         AS HedgeQty,
                       INSERTED.Created_Time    AS CreatedTime
                VALUES
                    (@WarrantId, @MarketPrice, @TheoryPrice, @HedgeQty, @RequestId);
                ";

            using var conn = new SqlConnection(_connectionString);
            try
            {
                return await conn.QuerySingleAsync<TrialLog>(sql, new
                {
                    result.WarrantId,
                    result.MarketPrice,
                    result.TheoryPrice,
                    result.HedgeQty,
                    RequestId = requestId
                });
            }
            catch (SqlException ex) when (ex.Number== 2601 || ex.Number == 2627)
            {
                // 2601 / 2627 = 違反唯一索引 / 唯一條件約束
                return null;
            }
        }

        // 用 Request_ID 查出第一次存的紀錄
        public async Task<TrialLog?> GetTrialByRequestIdAsync(Guid requestId)
        {
            const string sql = @"
                SELECT Log_ID           AS LogId,
                       Warrant_ID          AS WarrantId,
                       Market_Price       AS MarketPrice,
                       Theory_Price       AS TheoryPrice,
                       Hedge_Qty          AS HedgeQty,
                       Created_Time     AS CreatedTime
                FROM dbo.Warrant_Trial_Log
                WHERE Request_ID = @RequestId;
                ";

            using var conn = new SqlConnection(_connectionString);
            return await conn.QuerySingleOrDefaultAsync<TrialLog>(sql, new
            {
                RequestId = requestId
            });
        }

        // 搜尋權證最近 10 筆試算紀錄
        public async Task<IEnumerable<TrialLog>> GetRecentTrialsAsync(string warrantId)
        {
            const string sql = @"
                SELECT TOP (10)
                       Log_ID                      AS LogId,
                       Warrant_ID              AS WarrantId,
                       Market_Price           AS MarketPrice,
                       Theory_Price           AS TheoryPrice,
                       Hedge_Qty              AS HedgeQty,
                       Created_Time         AS CreatedTime
                FROM dbo.Warrant_Trial_Log
                WHERE Warrant_ID = @WarrantId
                ORDER BY Created_Time DESC;
            ";

            using var conn = new SqlConnection(_connectionString);
            return await conn.QueryAsync<TrialLog>(sql, new
            {
                WarrantId = warrantId
            });
        }
    }
}
