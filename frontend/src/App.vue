<script setup>
import { ref } from "vue";
import { ElMessage } from "element-plus";
import { getTrials } from "./api";
import WarrantList from "./components/WarrantList.vue";
import CalcPanel from "./components/CalcPanel.vue";
import TrialHistory from "./components/TrialHistory.vue";

const selected = ref(null); // 目前選中的權證
const trials = ref([]); // 最近 10 筆存檔紀錄
const trialsLoading = ref(false);

function onSelect(warrant) {
  selected.value = warrant;
  trials.value = [];
  loadTrials();
}

// 載入最近 10 筆；選權證時和存檔成功後都會呼叫
async function loadTrials() {
  const id = selected.value.warrantId;
  trialsLoading.value = true;
  try {
    const data = await getTrials(id);
    // 查詢期間使用者換了權證，就丟掉舊的結果
    if (selected.value?.warrantId === id) trials.value = data;
  } catch (err) {
    ElMessage.error(err.message);
  } finally {
    trialsLoading.value = false;
  }
}
</script>

<template>
  <div class="layout">
    <header class="header">權證發行風險監控與避險試算系統</header>

    <aside class="sidebar">
      <WarrantList
        :selected-id="selected?.warrantId ?? ''"
        @select="onSelect"
      />
    </aside>

    <main class="main">
      <el-empty v-if="!selected" description="請從左側選擇一檔權證" />
      <template v-else>
        <CalcPanel
          :key="selected.warrantId"
          :warrant="selected"
          @saved="loadTrials"
        />
        <TrialHistory
          :trials="trials"
          :loading="trialsLoading"
          class="history"
        />
      </template>
    </main>
  </div>
</template>

<style>
html,
body,
#app {
  height: 100%;
  margin: 0;
}
body {
  font-family: "Microsoft JhengHei", "PingFang TC", sans-serif;
  background: #f5f7fa;
  color: #303133;
}
</style>

<style scoped>
.layout {
  display: grid;
  grid-template-columns: 340px 1fr;
  grid-template-rows: 56px 1fr;
  height: 100vh;
}
.header {
  grid-column: 1 / 3;
  display: flex;
  align-items: center;
  padding: 0 20px;
  background: #1f2d3d;
  color: #fff;
  font-size: 18px;
  font-weight: 600;
}
.sidebar {
  min-height: 0;
  padding: 12px;
  background: #fff;
  border-right: 1px solid #e4e7ed;
}
.main {
  min-height: 0;
  padding: 20px;
  overflow: auto;
}
.history {
  margin-top: 16px;
}
</style>
