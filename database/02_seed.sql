USE WarrantHedgeDb;
GO

-- 1. 清空舊資料
DELETE FROM dbo.Warrant_Trial_Log;
DELETE FROM dbo.Warrant_Master;
GO

-- 2. 用數字表一次產生 800 筆
WITH Numbers AS (
	-- 兩個系統表交叉相乘得到大量資料列，取前 800 列，編號 1~800
	SELECT TOP (800)
		CAST(ROW_NUMBER() OVER (ORDER BY(SELECT NULL)) AS INT) AS n
	FROM sys.all_objects AS a
	CROSS JOIN sys.all_objects AS b
)
INSERT INTO dbo.Warrant_Master (Warrant_ID, Strike_Price, Conversion_Ratio, Warrant_Type, Position_Qty)
SELECT
	-- 代碼：1 ~ 400 為 CALL (030001~030400)，401~800 為 PUT (03001P~03400P)
	CASE WHEN n <= 400
		THEN '03' + RIGHT('0000' + CAST(n AS VARCHAR(4)), 4)
		ELSE '03' + RIGHT('000' + CAST(n - 400 AS VARCHAR(3)), 3) + 'P'
	END,
	-- 履約價：50 ~ 537.5，每 12.5 元一級
	50 + (n % 40) * 12.5,
	-- 行使比例：0.1 / 0.05 / 0.025 輪流	
	CASE n % 3 WHEN 0 THEN 0.1 WHEN 1 THEN 0.05 ELSE 0.025 END,
	-- 類型
	CASE WHEN n <= 400 THEN 'CALL' ELSE 'PUT' END,
	-- 庫存：1,000 ~ 10,000 張
	1000 + (n % 37) * 250
FROM Numbers;
GO

-- 3. 驗證
SELECT Warrant_Type, COUNT(*) AS Cnt
FROM dbo.Warrant_Master
GROUP BY Warrant_Type;

SELECT TOP (5) * FROM dbo.Warrant_Master ORDER BY Warrant_ID;