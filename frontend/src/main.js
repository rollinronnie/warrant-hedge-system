import { createApp } from "vue";
import ElementPlus from "element-plus";
import "element-plus/dist/index.css";
import zhTw from "element-plus/es/locale/lang/zh-tw";
import App from "./App.vue";

createApp(App).use(ElementPlus, { locale: zhTw }).mount("#app");
