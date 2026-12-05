const BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5133";

async function request(path, options = {}) {
  let response;
  try {
    response = await fetch(BASE_URL + path, options);
  } catch {
    throw new Error("無法連線到伺服器，請確認後端已啟動");
  }

  const data = await response.json().catch(() => null);

  if (!response.ok) {
    const error = new Error(
      data?.detail || data?.title || `請求失敗（${response.status}）`,
    );
    error.status = response.status;
    throw error;
  }
  return data;
}

// 權證列表（代碼關鍵字搜尋）
export function getWarrants(keyword = "") {
  return request(`/api/warrants?keyword=${encodeURIComponent(keyword)}`);
}

// 即時試算（不存檔）
export function calculate(warrantId, marketPrice) {
  return request(
    `/api/warrants/${encodeURIComponent(warrantId)}/calculate?marketPrice=${marketPrice}`,
  );
}

// 儲存試算結果；idempotencyKey 放在 header，重送時後端不會重複寫入
export function saveTrial(warrantId, marketPrice, idempotencyKey) {
  return request(`/api/warrants/${encodeURIComponent(warrantId)}/trials`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      "Idempotency-Key": idempotencyKey,
    },
    body: JSON.stringify({ marketPrice }),
  });
}

// 最近 10 筆存檔紀錄
export function getTrials(warrantId) {
  return request(`/api/warrants/${encodeURIComponent(warrantId)}/trials`);
}
