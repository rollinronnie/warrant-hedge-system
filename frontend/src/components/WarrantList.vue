<script setup>
import { ref, onMounted } from "vue";
import { ElMessage } from "element-plus";
import { getWarrants } from "../api";
import { formatNumber } from "../format";

const props = defineProps({
  selectedId: {
    type: String,
    default: "",
  },
});

const emit = defineEmits(["select"]);

const keyword = ref("");
const warrants = ref([]);
const loading = ref(false);
let searchTimer = null;

async function loadWarrants() {
  loading.value = true;
  try {
    warrants.value = await getWarrants(keyword.value);
  } catch (err) {
    ElMessage.error(err.message);
  } finally {
    loading.value = false;
  }
}

function onSearchInput() {
  clearTimeout(searchTimer);
  searchTimer = setTimeout(loadWarrants, 300);
}

function rowClassName({ row }) {
  return row.warrantId === props.selectedId ? "selected-row" : "";
}

onMounted(loadWarrants);
</script>

<template>
  <div class="warrant-list">
    <el-input
      v-model="keyword"
      placeholder="搜尋權證代碼，例如 038"
      clearable
      @input="onSearchInput"
    />
    <div class="count">共 {{ warrants.length }} 檔</div>

    <div class="table-wrap">
      <el-table
        v-loading="loading"
        :data="warrants"
        height="100%"
        :row-class-name="rowClassName"
        @row-click="(row) => emit('select', row)"
      >
        <el-table-column prop="warrantId" label="代碼" width="90" />
        <el-table-column label="類型" width="80">
          <template #default="{ row }">
            <el-tag
              :type="row.warrantType === 'CALL' ? 'danger' : 'success'"
              size="small"
            >
              {{ row.warrantType }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="履約價" align="right">
          <template #default="{ row }">{{
            formatNumber(row.strikePrice, 2)
          }}</template>
        </el-table-column>
      </el-table>
    </div>
  </div>
</template>

<style scoped>
.warrant-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
  height: 100%;
}
.count {
  font-size: 13px;
  color: #909399;
}
.table-wrap {
  flex: 1;
  min-height: 0;
}
.table-wrap :deep(.el-table__row) {
  cursor: pointer;
}
.table-wrap :deep(.selected-row > td.el-table__cell) {
  background-color: var(--el-color-primary-light-8) !important;
  font-weight: 600;
}
.table-wrap :deep(.selected-row > td.el-table__cell:first-child) {
  box-shadow: inset 4px 0 0 var(--el-color-primary);
}
</style>
