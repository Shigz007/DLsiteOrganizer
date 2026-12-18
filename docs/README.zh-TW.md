# DLsite Organizer

[简体中文](../README.md) | **繁體中文** | [日本語](README.ja.md) | [English](README.en.md) | [한국어](README.ko.md)

**[下載 Windows 版](https://github.com/Shigz007/DLsiteOrganizer/releases/latest)**

一個自動查詢、解壓縮並還原 DLsite Nest 目錄結構的作品整理工具。

使用 Nest 下載時，它會依照「分類 → 社團名稱 → 作品名稱」自動建好資料夾；但自己從網頁下載時，拿到的往往是一堆像 `RJ01169914.zip` 這樣的壓縮檔，每次都要一個個查名稱、建資料夾，相當麻煩，所以就做了這個小工具。

> 這是個人開發的**非官方工具**，與 DLsite 官方沒有隸屬關係。它只整理本地檔案，不會修改 Nest 程式或資料庫。

<a href="main.zh-TW.png"><img src="main.zh-TW.png" alt="主介面" width="600"></a>

點擊右上角的地球圖示即可切換介面語言（預設跟隨系統，支援简体中文、繁體中文、日本語、English、한국어），選完立即生效。作品名稱、社團名稱與解壓縮路徑本身不會跟著翻譯或更動。

## 使用方式

在 Windows 11 x64 或 [.NET 10 支援的 Windows 10 版本](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions)下載 `DLsiteOrganizer.exe`，放到任意資料夾雙擊即可執行。.NET 桌面執行階段與 7-Zip 都已打包在單一執行檔內，不需額外安裝。

1. 選好「解壓到」的目標資料夾（下次開啟會自動記住）。
2. 拖入 ZIP、RAR、7Z，或直接拖入整個資料夾；分割壓縮檔放在同一資料夾下即可。
3. 確認佇列下方的預計解壓路徑，想修改名稱或分類時雙擊該行即可編輯。
4. 確認無誤後點擊「開始解壓」。預設保留原壓縮檔，遇到同名資料夾會自動跳過。

例如同一款遊戲的正式版與體驗版會自動分開存放：

```text
你選的資料夾/
├─ Game/社團名稱/作品名稱/
└─ TrialGame/社團名稱/作品名稱/
```

如果只是想查一下作品名稱，在右上角輸入 `RJ01169914` 按 Enter 即可；輸入 `RJ01499436_trial` 還可以預覽遊戲體驗版的預計路徑。直接查詢與拖入檔案共用同一份本地快取。

支援辨識 RJ、VJ、BJ、RE 和舊台站 RT。舊 RT 編號只能手動整理；已下架或不再公開的作品也可能需要手動填寫。

<details>

<summary>常見問題</summary>

* **解壓完後，Nest 裡會顯示「已下載」嗎？**
  不會。Organizer 只還原資料夾結構，不會將下載紀錄寫入 Nest。
* **能自動分類到哪些資料夾？**
  已支援 [Nest 官方分類表](https://www.dlsite.com/home/api/native-app/nest/all/work/types) 中的 11 個大類（例如 `RJ01769801` 會歸類至 `Movie`，遊戲體驗版歸類至 `TrialGame`）。遇到未知分類或分類衝突時程式會留空，交由你手動核對。
  *(若舊快取中已存有類型代碼，升級後會自動補齊空白分類；若仍未顯示，點一次「重新查詢」即可，不需清空快取。)*
* **名稱裡有問號怎麼辦？**
  直接解壓即可。建立資料夾時，半形問號會依 Nest 的規則自動替換成底線；快取中仍保留官網原名，實際目錄可在解壓前預覽。
* **會在背景常駐或上傳檔案嗎？**
  不會。關閉視窗即結束程式，不監聽資料夾。查詢作品資訊時會使用系統 Proxy，僅透過作品編號存取公開作品頁面（命中快取時不連線），不需登入帳號，也不會上傳你的壓縮檔。
* **首卷是 EXE 怎麼辦？**
  把 `作品編號.part1.exe` 與後面的 `.part2.rar` 等分割檔放在一起即可。程式會直接交給 7-Zip 讀取，不會執行 EXE，但仍建議只處理可信來源的檔案。

</details>

更多細節（缺卷處理、限流機制、快取位置、回收來源檔案等）請參閱 [使用說明](使用说明.zh-TW.md)。

## 自行編譯

原始碼現使用 .NET 10。新版支援範圍請參考 [Microsoft 的 Windows 相容性表](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions)；上方連結指向已發行的正式版本。

準備好 Windows x64、PowerShell 7 與 .NET 10 SDK，在儲存庫根目錄執行：

```powershell
pwsh -File ./build.ps1
```

建置產物會輸出至 `artifacts/publish/DLsiteOrganizer.exe`。首次建置會從 [7-Zip 官方儲存庫](https://github.com/ip7z/7zip/releases/tag/26.06) 下載指定版本並驗證 SHA-256，僅解包所需元件，不會安裝軟體。

如需執行測試，請另行安裝 Python 3，依需求執行以下任一指令：

```powershell
pwsh -File ./build.ps1 -Test  # 核心測試
pwsh -File ./build.ps1 -UI    # 核心測試 + 桌面介面測試（需互動式桌面環境）
```

測試腳本會從 libarchive 取得固定版本的 RAR 樣本並驗證雜湊值，全程使用暫存資料夾與模擬資料，不會更動你的本地檔案。GitHub Actions 的 [Windows 建置](https://github.com/Shigz007/DLsiteOrganizer/actions/workflows/windows.yml) 會自動執行核心測試，並在 Artifacts 中提供建置產物。

## 專案目錄

應用程式原始碼在 [src](../src)，測試在 [tests](../tests)，文件和截圖在 [docs](.)。
