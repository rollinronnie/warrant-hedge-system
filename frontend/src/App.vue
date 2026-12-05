<script setup>
import { ref } from "vue";
import WarrantList from "./components/WarrantList.vue";
import CalcPanel from "./components/CalcPanel.vue";

const selected = ref(null);

function onSelect(warrant) {
  selected.value = warrant;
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
      <CalcPanel v-else :key="selected.warrantId" :warrant="selected" />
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
</style>
