<script setup>
import { ref, computed, onBeforeUnmount } from "vue";
import { calculate } from "../api";
import { formatNumber } from "../format";

const props = defineProps({
  warrant: { type: Object, required: true },
});

const priceText = ref(""); // 輸入框的文字
const priceError = ref(""); // 就地錯誤提示（顯示在輸入框下方）
const result = ref(null); // 試算結果
const calculating = ref(false);
let debounceTimer = null;
let requestSeq = 0; // 請求序號：只採用最新一次請求的結果

const isCall = computed(() => props.warrant.warrantType === "CALL");

// 券商是發行方（賣出權證）：CALL 要買進現股避險，PUT 要賣出現股避險
const hedgeDirection = computed(() => (isCall.value ? "買進" : "賣出"));

const moneynessText = { ITM: "價內", ATM: "價平", OTM: "價外" };

// 檢查股價格式；有錯回傳錯誤訊息，沒錯回傳空字串
function validatePrice(text) {
  if (!/^\d+(\.\d{0,4})?$/.test(text)) return "請輸入數字，最多 4 位小數";
  if (Number(text) <= 0) return "標的股價必須大於 0";
  return "";
}

function onPriceInput() {
  clearTimeout(debounceTimer);
  requestSeq++; // 輸入變了，還沒回來的舊請求一律作廢
  calculating.value = false;

  const text = priceText.value.trim();
  if (text === "") {
    priceError.value = "";
    result.value = null;
    return;
  }

  priceError.value = validatePrice(text);
  if (priceError.value) {
    result.value = null;
    return;
  }

  // debounce：停止輸入 400 毫秒才試算
  debounceTimer = setTimeout(() => runCalculate(Number(text)), 400);
}

async function runCalculate(price) {
  const seq = ++requestSeq;
  calculating.value = true;
  try {
    const data = await calculate(props.warrant.warrantId, price);
    if (seq === requestSeq) result.value = data;
  } catch (err) {
    if (seq === requestSeq) {
      result.value = null;
      priceError.value = err.message; // 後端錯誤也顯示在同一個位置
    }
  } finally {
    if (seq === requestSeq) calculating.value = false;
  }
}

// 元件被移除時清掉計時器
onBeforeUnmount(() => clearTimeout(debounceTimer));
</script>

<template>
  <el-card shadow="never">
    <template #header>
      <div class="card-header">
        <span class="title">{{ warrant.warrantId }}</span>
        <el-tag :type="isCall ? 'danger' : 'success'">{{
          warrant.warrantType
        }}</el-tag>
      </div>
    </template>

    <!-- 權證基本資料 -->
    <el-descriptions :column="3" border size="small">
      <el-descriptions-item label="履約價">
        {{ formatNumber(warrant.strikePrice, 2) }}
      </el-descriptions-item>
      <el-descriptions-item label="行使比例">
        {{ formatNumber(warrant.conversionRatio, 4) }}
      </el-descriptions-item>
      <el-descriptions-item label="庫存張數">
        {{ formatNumber(warrant.positionQty, 0) }}
      </el-descriptions-item>
    </el-descriptions>

    <!-- 股價輸入：:error 會在輸入框下方顯示紅字 -->
    <el-form label-position="top" class="price-form" @submit.prevent>
      <el-form-item label="標的股價" :error="priceError">
        <el-input
          v-model="priceText"
          placeholder="例如 525"
          clearable
          class="price-input"
          @input="onPriceInput"
        >
          <template #append>元</template>
        </el-input>
      </el-form-item>
    </el-form>

    <!-- 試算結果 -->
    <div v-loading="calculating" class="result">
      <div class="result-item">
        <div class="label">理論價值</div>
        <div class="value">
          {{ result ? formatNumber(result.theoryPrice, 4) : "-" }}
        </div>
      </div>
      <div class="result-item">
        <div class="label">
          Delta
          <el-tag v-if="result" size="small" type="info">{{
            moneynessText[result.moneyness]
          }}</el-tag>
        </div>
        <div class="value">
          {{ result ? formatNumber(result.delta, 1) : "-" }}
        </div>
      </div>
      <div class="result-item highlight">
        <div class="label">建議避險張數（{{ hedgeDirection }}現股）</div>
        <div class="value">
          {{ result ? formatNumber(result.hedgeQty, 2) : "-" }}
        </div>
      </div>
    </div>
  </el-card>
</template>

<style scoped>
.card-header {
  display: flex;
  align-items: center;
  gap: 8px;
}
.title {
  font-size: 20px;
  font-weight: 600;
}
.price-form {
  margin-top: 20px;
}
.price-input {
  width: 260px;
}
.result {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 12px;
}
.result-item {
  padding: 16px;
  border: 1px solid #ebeef5;
  border-radius: 6px;
  background: #fafafa;
}
.label {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  color: #909399;
}
/* 數字靠右、等寬數字，方便比較大小 */
.value {
  margin-top: 8px;
  font-size: 24px;
  font-weight: 600;
  text-align: right;
  font-variant-numeric: tabular-nums;
}
.highlight {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}
.highlight .value {
  color: var(--el-color-primary);
}
</style>
