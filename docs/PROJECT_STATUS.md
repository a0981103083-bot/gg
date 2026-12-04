# 專案現況

- 階段：滾球收集玩法已具備（BallController / Pickup / ObstacleMover），Normal 關卡生成工具與勝利音效已實作（待 Editor 驗證）。
- 教學方向：3D 滾球收集遊戲（多關卡流程）。
- Editor：Unity 6000.3.17f1（依 AGENTS.md 固定，不得升級）。
- Input System 版本：com.unity.inputsystem 1.19.0（見 Packages/manifest.json）。
- 編譯 / Play Mode / Build：未驗證（無法操作 Editor），見下方清單。

## 2026-12-04 任務三：勝利音效

- 任務：玩家收滿 4 顆 PickUp 通關時播放勝利音效。
- 已完成：
  - `Assets/_Project/Audio/WinJingle.wav`（新增）：程式生成的 WAV（stereo 44.1kHz 16-bit，約 1.26 秒），C5→E5→G5→C6 上升琶音 + 長音結尾，含 attack/decay 包絡。已驗證 RIFF 標頭格式正確（RIFF/WAVE、2 聲道、44100 Hz、16 bit、222308 bytes）。
  - `Assets/_Project/Scripts/Runtime/Gameplay/BallController.cs`（修改）：
    - 新增 `SerializeField winClip`（AudioClip），`HandleWin()` 顯示 "You Win!" 後以 `PlayBallSound(winClip)` 播放（內建 null 檢查，未指派不會報錯）。
    - Inspector 指派方式：選 Player → Audio (Ball) 區塊 → Win Clip 欄位拖入 WinJingle.wav；或用 LevelSetupTool 生成關卡時自動指派。
  - `Assets/_Project/Scripts/Editor/LevelSetupTool.cs`（修改）：生成關卡時以 `AssetDatabase.LoadAssetAtPath` 載入 WinJingle.wav 並自動指派到 BallController 的 winClip；找不到時輸出警告，不影響生成。
- 驗證證據：WAV 標頭已用 PowerShell 驗證；Unity 匯入與播放屬待 Editor 驗證。
- 待 Editor 驗證：
  - [ ] Unity 匯入 WinJingle.wav 無錯誤（.meta 自動生成）。
  - [ ] 編譯無錯誤（BallController、LevelSetupTool 修改）。
  - [ ] RollABall 手動指派：Player → Audio (Ball) → Win Clip 拖入 WinJingle.wav。
  - [ ] Play：收滿 4 顆後同時出現 "You Win!" 與勝利音效。
  - [ ] LevelSetupTool 生成新關卡時 winClip 自動指派（檢查 Player Inspector）。
- 已知問題 / 待辦：
  - collectClip / yellowCubeClip 仍無音效資產（選填，不影響計分與勝利）。
  - BallController 仍以 Keyboard.current 直接輪詢，與 AGENTS.md Input Actions 規範有落差，建議下個任務處理。

## 2026-12-04 任務二：勝利後跨關卡選單（已還原）

- 任務：RollABall 通關後可選擇前往 RollBall2、上一關 off2 或重玩本關。
- 狀態：使用者要求改回原樣，已將 `BallController.cs` 還原為原始版本（勝利僅顯示 "You Win!"，不跳關），並移除 `LevelSetupTool.cs` 的 `Add Level Scenes To Build Settings` 選單。
- 目前 `BallController.cs` 內容 = 原始版本；`LevelSetupTool.cs` 僅保留 Build Normal Level 選單。
- 若未來要重做：需要場景加入 Build Settings、勝利選單 UI 與場景載入，可參考 git 歷史。

## 2026-12-04 任務一：Normal 難度新關卡（前次紀錄）

- `ObstacleMover.cs`：Kinematic Rigidbody + MovePosition 餘弦往返（0→distance→0），端點停頓 0.4s，含 ResetToStart()。
- `LevelSetupTool.cs`：選單 Tools/_Project/Build Normal Level (Roll Ball) 一鍵生成 20×20 關卡（4 PickUp、4 固定 + 2 移動障礙、UI、攝影機、燈光）；自動建 Player/PickUp 標籤與 Materials。
- `docs/07_新關卡佈局規劃_RollBall_Normal.md`：座標規劃表與通道分析。
- 待 Editor 驗證：生成流程、Play Mode 收集與勝利、障礙往返、推開不即死。

每次交接更新：任務、分支、commit、已完成、驗證證據、問題、下一步。不要在公開文件記錄秘密或個資。
