# Central Search Bar

按 Ctrl+F 在畫面下方中央開啟搜尋列的 Dalamud plugin，目標是台服（遊戲 7.3、Dalamud API 13）。

輸入道具名稱（一個字就夠），所有開著的背包、兵裝庫、陸行鳥鞍囊與僱員視窗會同時調暗不符合的格子，並點亮有符合道具的分頁。搜尋列上方列出你持有的符合道具：總數，以及各放在哪裡、每處有多少。

## 使用方式

- **Ctrl+F** 或 `/csb`：開啟搜尋列，游標直接在輸入框裡。
- 搜尋列開著、但游標不在裡面時，Ctrl+F 把游標移回去；游標在裡面時，Ctrl+F 關閉搜尋列。
- **Esc** 關閉搜尋列。關閉、清空文字或登出後，所有視窗恢復原本的顏色。
- **Enter** 離開輸入框但保留搜尋結果，可以一邊看著標示一邊操作遊戲。
- 右側的 ✕ 清空文字。
- 遊戲自己的輸入框（聊天、市場搜尋等）正在輸入時，Ctrl+F 不作用。

沒有設定視窗。

## 清單的資料來源

- 安裝並啟用 [Allagan Tools](https://github.com/Critical-Impact/InventoryTools) 時，清單也包含僱員、收藏櫃、投影台、公會儲物櫃與房屋倉庫。僱員那幾項前面有時鐘圖示，數量是上次開啟該僱員時的紀錄。
- 沒有 Allagan Tools，或它還沒準備好時，只列出遊戲目前載入的背包、兵裝庫、裝備中、水晶、鞍囊與開啟中的僱員，清單下方會註明原因。
- 僱員名字讀到後會記住。還沒讀到的顯示「僱員（名稱未知）」，使用一次傳喚鈴就會補上。
- 「鞍囊 1」是一般鞍囊，「鞍囊 2」是付費的追加鞍囊，左、右是視窗裡的兩頁。

## 和其他搜尋列一起使用

Inventory Search Bar，以及 VanillaPlus 的各種搜尋列，也會改變同一批格子的顏色。它們啟用時，清單下方會提醒，建議只留一個。

## 來源與授權

搜尋時調暗格子、點亮分頁的構想，以及各視窗的格子、分頁節點位置，來自 [Inventory Search Bar](https://github.com/Tischel/InventorySearchBar)（Tischel）和 [VanillaPlus](https://github.com/MidoriKami/VanillaPlus)（MidoriKami）。程式碼是重新寫的，以 AGPL-3.0 授權，見 `LICENSE`。
