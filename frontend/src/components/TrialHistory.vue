<script setup>
import { formatNumber, formatDateTime } from "../format";

// 只負責顯示，資料由父元件 App 傳進來
defineProps({
  trials: { type: Array, required: true },
  loading: { type: Boolean, default: false },
});
</script>

<template>
  <el-card shadow="never">
    <template #header>最近 10 筆存檔紀錄</template>

    <el-table
      v-loading="loading"
      :data="trials"
      empty-text="尚無存檔紀錄"
      size="small"
    >
      <el-table-column label="存檔時間" min-width="170">
        <template #default="{ row }">{{
          formatDateTime(row.createdTime)
        }}</template>
      </el-table-column>
      <el-table-column label="標的股價" align="right">
        <template #default="{ row }">{{
          formatNumber(row.marketPrice, 4)
        }}</template>
      </el-table-column>
      <el-table-column label="理論價值" align="right">
        <template #default="{ row }">{{
          formatNumber(row.theoryPrice, 4)
        }}</template>
      </el-table-column>
      <el-table-column label="避險張數" align="right">
        <template #default="{ row }">{{
          formatNumber(row.hedgeQty, 2)
        }}</template>
      </el-table-column>
    </el-table>
  </el-card>
</template>

<style scoped>
/* 等寬數字，上下對齊方便比較 */
:deep(.el-table .cell) {
  font-variant-numeric: tabular-nums;
}
</style>
