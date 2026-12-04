/* =========================================================
   建立資料庫、資料表、索引
   可重複執行，但重跑會刪掉兩張表的所有資料
   ========================================================= */

-- 如果不存在，建立資料庫
IF DB_ID(N'WarrantHedgeDb') IS NULL
	CREATE DATABASE WarrantHedgeDb;
GO

USE WarrantHedgeDb;
GO

-- 重跑時刪舊表，先刪子表，再刪主表
DROP TABLE IF EXISTS dbo.Warrant_Trial_Log;
DROP TABLE IF EXISTS dbo.Warrant_Master;
GO

-- 建立權證基本檔
CREATE TABLE dbo.Warrant_Master (
	Warrant_ID	VARCHAR(10)	NOT NULL,
	Strike_Price	DECIMAL(18,4)		NOT NULL,
	Conversion_Ratio		DECIMAL(18,4)		NOT NULL,
	Warrant_Type	VARCHAR(4)		NOT NULL,
	Position_Qty		INT		NOT NULL,

	CONSTRAINT PK_Warrant_Master	PRIMARY KEY	(Warrant_ID),
	CONSTRAINT CK_Warrant_Master_Type		CHECK (Warrant_Type IN ('CALL', 'PUT')),
	CONSTRAINT CK_Warrant_Master_Strike	CHECK (Strike_Price > 0),
	CONSTRAINT CK_Warrant_Master_Ratio		CHECK (Conversion_Ratio > 0),
	CONSTRAINT CK_Warrant_Master_Qty		CHECK (Position_Qty >= 0)
);
GO

-- 建立試算日誌
CREATE TABLE	dbo.Warrant_Trial_Log (
	Log_ID	INT IDENTITY(1,1)		NOT NULL,
	Warrant_ID	VARCHAR(10)	NOT NULL,
	Market_Price		DECIMAL(18,4)		NOT NULL,
	Theory_Price		DECIMAL(18,4)		NOT NULL,
	Hedge_Qty		DECIMAL(18,2)		NOT NULL,
	Created_Time	DATETIME		NOT NULL		CONSTRAINT	DF_Warrant_Trial_Log_Created_Time DEFAULT	(GETDATE()),
	Request_ID	UNIQUEIDENTIFIER		NOT NULL,		-- 擴充欄位，冪等性用

	CONSTRAINT	PK_Warrant_Trial_Log		PRIMARY KEY (Log_ID), 
	CONSTRAINT	FK_Warrant_Trial_Log_Warrant		FOREIGN KEY	 (Warrant_ID)	REFERENCES dbo.Warrant_Master(Warrant_ID),
	CONSTRAINT	CK_Warrant_Trial_Log_Market_Price	CHECK	(Market_Price > 0)
);
GO

-- 建立索引
CREATE INDEX IX_Warrant_Trial_Log_Warrant_Time
	ON dbo.Warrant_Trial_Log (Warrant_ID, Created_Time DESC)
	INCLUDE (Market_Price, Theory_Price, Hedge_Qty);
GO

-- 建立唯一索引
CREATE UNIQUE INDEX UX_Warrant_Trial_Log_Request_ID
	ON dbo.Warrant_Trial_Log (Request_ID);
GO