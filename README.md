# M3U8 Converter

將本機或 HTTP(S) 的 HLS 隨選影片存成 MP4。繁體中文，支援 Windows 及 macOS。

## [下載最新版](https://github.com/Swordcane/M3U8-Converter/releases/latest)

請在 Assets 選擇壓縮包，完整解壓到可寫入的獨立資料夾。

| 系統 | 下載檔 | 開啟方式 |
| --- | --- | --- |
| Windows 10 / 11 x64，.NET Framework 4.8 | M3U8-Windows-x64.zip | 雙擊 M3U8.exe |
| macOS，Apple Silicon 或 Intel，實驗版 | M3U8-macOS.zip | 雙擊 M3U8.command，在終端機看進度，按 Control+C 取消 |

首次使用需連網從 GitHub 下載 [FFmpeg](ThirdParty/README.md)，核對 SHA-256 後保存在程式旁的 tools。之後可離線轉換完整的本機影片。程式未簽章或公證，系統可能阻擋執行。請勿停用系統防護。

1. 選擇本機 .m3u8 或貼上播放清單直連。保留分段及子清單的相對位置。
2. 預設直接封裝，保留畫質。播放器不支援時選相容模式，重新編碼成 H.264 / AAC。
3. 選擇新的 MP4 檔名。已有檔案不會被覆蓋。
4. Windows 可隨時按「開啟資料夾」查看目前儲存位置。Mac 在轉換完成時提供相同按鈕。

本機清單若因音訊時間戳倒退導致封裝失敗，兩版會自動嘗試修復音訊，保留原始影像。

僅限可信且有權保存的來源。本機清單可引用其他檔案或連線至網路。只取第一條影像和第一條音訊，無字幕，不處理 DRM、瀏覽器登入或直播錄製。回報問題請移除網址中的授權資訊。

## 從原始碼執行

Windows 在 PowerShell 執行 ./Windows/build.ps1，輸出在 out。macOS 執行 bash macOS/M3U8.command。

本工具採 [GPL-3.0-only](LICENSE) 授權。
