// 數字固定小數位數+千分位。後端已用 decimal 計算並四捨五入，前端只負責顯示，不做計算
export function formatNumber(value, digits) {
  if (value === null || value === undefined) return "-";
  return Number(value).toLocaleString("zh-TW", {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  });
}

// 時間顯示成 2026/12/07 15:00:00
export function formatDateTime(value) {
  return new Date(value).toLocaleString("zh-TW", { hour12: false });
}
