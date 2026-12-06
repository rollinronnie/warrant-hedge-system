# 權證發行風險監控與避險試算系統

輸入標的股價，即時試算權證的理論價值與 Delta 避險張數，並將試算結果存檔。存檔 API 具備冪等性，重複送出不會重複寫入。

## 功能

- 左側：800 檔權證列表，可用代碼關鍵字搜尋
- 中間：輸入標的股價，即時顯示理論價值、Delta、建議避險張數，並標示避險方向（買進或賣出現股）
- 儲存試算結果：連點或網路重送都只會存一筆
- 底部：該權證最近 10 筆存檔紀錄，存檔後自動刷新

## 技術棧

| 層 | 技術 |
|---|---|
| 前端 | Vue 3 + Vite + Element Plus |
| 後端 | ASP.NET Core Web API（.NET 10） |
| 資料存取 | Dapper + 手寫參數化 SQL |
| 資料庫 | SQL Server |
| API 文件 | OpenAPI + Scalar |

## 專案結構

```
warrant-hedge-system/
├── backend/WarrantHedge.Api/
│   ├── Controllers/WarrantsController.cs   API 端點
│   ├── Services/HedgeCalculator.cs         計算邏輯（理論價值、Delta、避險張數）
│   ├── Data/WarrantDb.cs                   資料存取（Dapper + SQL）
│   ├── Models/                             資料模型
│   └── Program.cs                          DI、CORS、錯誤處理設定
├── frontend/src/
│   ├── components/WarrantList.vue          權證列表 + 搜尋
│   ├── components/CalcPanel.vue            試算面板 + 儲存
│   ├── components/TrialHistory.vue         最近 10 筆紀錄
│   ├── api.js                              呼叫後端 API
│   └── format.js                           數字、時間格式化
└── database/
    ├── 01_schema.sql                       建資料庫、資料表、索引
    └── 02_seed.sql                         產生 800 筆測試資料
```

## 執行方式

### 環境需求

- .NET 10 SDK
- Node.js 20.19 以上或 22.12 以上
- SQL Server（LocalDB、Express、Developer 皆可）
- SSMS 或 sqlcmd

### 1. 建立資料庫

用 SSMS 連線到 SQL Server，依序開啟並執行：

1. `database/01_schema.sql`：建立 `WarrantHedgeDb` 資料庫、資料表、索引
2. `database/02_seed.sql`：產生 800 筆權證資料

或用 sqlcmd（在 repo 根目錄執行）：

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -i database\01_schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -i database\02_seed.sql
```

> `01_schema.sql` 可以重複執行，但重跑會刪除兩張表的所有資料。

### 2. 啟動後端

```
cd backend/WarrantHedge.Api
dotnet run
```

- API：`http://localhost:5133`
- API 文件（Scalar）：`http://localhost:5133/scalar`

**連線字串**：`appsettings.json` 預設連到 LocalDB，使用 Windows 驗證，不含密碼。連到其他 SQL Server 時，不要修改 `appsettings.json`，請用以下方式覆蓋：

- 環境變數（PowerShell）：
  ```
  $env:ConnectionStrings__Default = "Server=.;Database=WarrantHedgeDb;Trusted_Connection=True;TrustServerCertificate=True"
  dotnet run
  ```
- 使用 SQL 帳號密碼登入時，用 user-secrets，密碼不會進 git：
  ```
  dotnet user-secrets init
  dotnet user-secrets set "ConnectionStrings:Default" "Server=<主機>;Database=WarrantHedgeDb;User Id=<帳號>;Password=<密碼>;TrustServerCertificate=True"
  ```

### 3. 啟動前端

另開一個終端機：

```
cd frontend
npm install
npm run dev
```

開啟 `http://localhost:5173`。

> 後端只允許 `http://localhost:5173` 的跨來源請求（CORS）。後端不在 `http://localhost:5133` 時，在 `frontend/.env.local` 設定 `VITE_API_BASE_URL=後端網址`。

### Demo 範例

| 權證 | 類型 | 履約價 | 行使比例 | 庫存 | 輸入股價 | 理論價值 | Delta | 避險張數 |
|---|---|---|---|---|---|---|---|---|
| 030038 | CALL | 525 | 0.025 | 1,250 | 525 | 0.0000 | 0.5（價平） | 15.63（買進） |
| 030038 | CALL | 525 | 0.025 | 1,250 | 600 | 1.8750 | 0.8（價內） | 25.00（買進） |
| 03038P | PUT | 525 | 0.1 | 8,750 | 500 | 2.5000 | 0.8（價內） | 700.00（賣出） |

## API

| Method | Path | 用途 |
|---|---|---|
| GET | `/api/warrants?keyword=` | 權證列表，代碼關鍵字搜尋 |
| GET | `/api/warrants/{id}/calculate?marketPrice=` | 即時試算，不存檔 |
| POST | `/api/warrants/{id}/trials` | 儲存試算結果（header 需帶 `Idempotency-Key`） |
| GET | `/api/warrants/{id}/trials` | 最近 10 筆存檔紀錄 |

POST 回應狀態碼：

| 狀態碼 | 情況 |
|---|---|
| 201 | 第一次寫入 |
| 200 | 同一個 key 重送，未重複寫入，回傳第一次的結果 |
| 400 | 缺少 `Idempotency-Key`，或標的股價 <= 0 |
| 404 | 權證不存在 |
| 422 | 同一個 key 已用於不同的試算內容 |

所有錯誤回應都是 ProblemDetails（RFC 9457）格式。

## 計算邏輯

S = 標的股價，K = 履約價，R = 行使比例

- 理論價值：CALL = `Max(0, (S − K) × R)`，PUT = `Max(0, (K − S) × R)`
- Delta（簡化模型）：價內 0.8、價平（S = K）0.5、價外 0.2
- 避險張數 = 庫存張數 × 行使比例 × Delta
- S <= 0 時回傳 400，禁止存檔

## 四個開發重點

### 1. 金融數值精度（decimal）

- 後端所有金額、比例、計算一律使用 `decimal`，不使用 `double` / `float`，避免二進位浮點數誤差。
- 四捨五入明確指定 `MidpointRounding.AwayFromZero`。C# 預設是銀行家捨入：例如 030038 在股價 525 時，避險張數 15.625 用銀行家捨入會變 15.62，一般四捨五入是 15.63。
- 理論價值取 4 位、避險張數取 2 位，對應資料庫 `DECIMAL(18,4)`、`DECIMAL(18,2)`。
- 前端不做任何計算，只負責格式化顯示，畫面數字與資料庫一致。
- 相關程式：`Services/HedgeCalculator.cs`、`frontend/src/format.js`

### 2. API 冪等性

```
前端按「儲存」→ header 帶 Idempotency-Key（UUID）
後端：驗證 → 重新計算 → INSERT（含 Request_ID）
  ├─ 成功            → 201
  └─ 違反唯一索引     → 查出第一筆
        ├─ 內容相同   → 200，回傳第一筆
        └─ 內容不同   → 422
```

- `Warrant_Trial_Log` 新增 `Request_ID UNIQUEIDENTIFIER` 欄位並建 UNIQUE 索引，唯一性由資料庫保證。
- 直接 INSERT，撞到唯一索引（錯誤 2601 / 2627）才判定為重送，不採「先查再寫」，避免兩個同時到達的請求都通過檢查。
- 前端的 key 綁在「這一筆試算結果」上：股價沒改就沿用同一個 key（連點、失敗重按都一樣），算出新結果才換新的 key。
- 前端送出期間停用按鈕只是輔助。實測本機 API 回應比人連點還快，按鈕擋不住，真正防止重複寫入的是「同一個 key + 唯一索引」。
- 相關程式：`WarrantsController.SaveTrial`、`WarrantDb.InsertTrialAsync`、`CalcPanel.vue`

### 3. SQL 效能優化（set-based）

- 800 筆測試資料用數字表（`sys.all_objects` CROSS JOIN + `ROW_NUMBER`）一次 INSERT 產生，不用 WHILE 迴圈逐筆寫入。
- 「最近 10 筆」查詢搭配 covering index `(Warrant_ID, Created_Time DESC) INCLUDE (Market_Price, Theory_Price, Hedge_Qty)`：執行計畫為 Index Seek，不需要 Sort 和 Key Lookup。
- INSERT 使用 `OUTPUT INSERTED.*`，寫入的同時取回 `Log_ID`、`Created_Time`，一次往返完成。
- Dapper 的字串參數設為 `AnsiString`（VARCHAR），與欄位型別一致，避免 NVARCHAR 隱含轉換導致索引失效。
- 所有 SQL 皆為參數化查詢，防止 SQL Injection。
- 相關程式：`database/02_seed.sql`、`database/01_schema.sql`、`Data/WarrantDb.cs`

### 4. UI 易用性

- 選中的權證以底色、左側色條、粗體標示；CALL 紅色、PUT 綠色（台灣看盤習慣）
- 搜尋與試算輸入都有 debounce，停止輸入才呼叫 API；並以請求序號丟棄晚到的舊回應
- 股價格式錯誤時，直接在輸入框下方顯示錯誤；後端錯誤也顯示在同一位置
- 列表、試算、歷史紀錄都有載入中狀態
- 數字靠右對齊、等寬字型、固定小數位數、千分位
- 顯示避險方向（買進或賣出現股）
- 存檔成功跳 Toast，歷史表格自動刷新；重複送出時提示「已儲存過，未重複寫入」

## 架構設計理由

- **分層但不過度抽象**：Controller（接請求、驗證）→ Service（計算）→ Data（SQL）。系統只有四支 API，所以沒有使用 Repository + UnitOfWork + interface，保持程式碼直白。
- **計算邏輯獨立成 `HedgeCalculator`**：即時試算與存檔共用同一套算法，也方便單獨測試。
- **Dapper 而非 EF Core**：手寫 SQL 能完整掌握查詢內容與索引使用，也方便展示 set-based 寫法。
- **存檔時後端重新計算**：前端只送股價，不信任前端傳來的計算結果，避免被竄改。
- **冪等性用加欄位，不另開表**：只有一個寫入端點，試算紀錄本身就是請求的結果，一次 INSERT 同時完成存資料與記錄 key，不需要跨表 transaction。若寫入端點變多，會改用獨立的冪等紀錄表或 Redis 搭配 middleware。記憶體快取不適用：重啟即消失、多台伺服器不共享、同時到達的重複請求可能都被放行。
- **統一錯誤格式**：Controller 用 `Problem()` 回傳 400 / 404 / 422；`UseExceptionHandler` 把未預期的例外轉成 500 ProblemDetails，不洩漏 stack trace；`UseStatusCodePages` 補上無 body 的錯誤。
- **CORS 只開放前端來源**：只允許 `http://localhost:5173`，並只開放實際用到的 header（`Content-Type`、`Idempotency-Key`）與方法（GET、POST）。
- **Scalar 取代 Swagger UI**：.NET 9 起官方範本改用內建 OpenAPI 文件，不再內建 Swashbuckle。

### 對題目 schema 的擴充

- `Warrant_Trial_Log.Request_ID`（UNIQUEIDENTIFIER + UNIQUE 索引）：冪等性用。
- 兩張表加上 CHECK 條件約束（類型只能是 CALL / PUT、履約價與行使比例 > 0、庫存 >= 0、股價 > 0），作為最後一道資料防線。

## 假設與限制

- **PUT 的 Delta 依題目使用正值**。真實市場 PUT 的 Delta 為負值，避險方向會反映在正負號上；本系統保留題目公式，另以「買進／賣出現股」文字標示方向（券商為發行方：賣出 CALL 需買進現股避險，賣出 PUT 需賣出現股避險）。
- Delta 為題目給定的簡化模型（0.8 / 0.5 / 0.2），未考慮波動度、到期時間、利率（例如 Black-Scholes）。
- 權證搜尋使用 `LIKE '%關鍵字%'`，無法使用索引搜尋；800 筆資料量下掃描成本可忽略，資料量大時可改為前綴搜尋或全文檢索。
- 未實作登入與權限控管。
- `Created_Time` 使用資料庫伺服器本地時間（`GETDATE()`）。