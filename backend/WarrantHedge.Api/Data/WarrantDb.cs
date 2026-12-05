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
    }
}
