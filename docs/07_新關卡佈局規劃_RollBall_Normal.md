# 關卡佈局規劃：Roll Ball Normal（普通難度）

> 適用版本：Unity 6000.3.17f1 · URP  
> 腳本路徑：`Assets/_Project/Scripts/`  
> 生成方式：選單 `Tools / _Project / Build Normal Level (Roll Ball)`

---

## 1. 關卡概述

| 項目 | 規格 |
|------|------|
| 難度 | Normal（普通）|
| 場景風格 | 簡約幾何科技風（深色地板 + 高彩障礙物）|
| 場地尺寸 | 20 × 20 units（x/z ∈ [−10, 10]）|
| 玩家球直徑 | 1 unit（scale 1×1×1）|
| PickUp 總數 | 4 顆（targetScore = 4）|
| 勝利條件 | 收集全部 4 顆，WinText 顯示「You Win!」並停球 |
| 最小通道寬 | ≥ 3.5 units（球直徑的 3.5 倍） |

---

## 2. 座標系與配置示意

```
z +10 ┌─────────────────────────────────┐
      │  Wall_North                     │
      │                                 │
      │  P4●   P1●   P3●               │
  z=6 │  (-6)  (0)   (7)               │
      │                                 │
      │   [Mover1 ←→]                  │
  z=4.5                                │
      │                     ■ Pillar_B  │
      │   ■■■[Center Wall]■■■         │
  z=0 │   (-4 ~ +4)                    │
      │  ■ Pillar_A                    │
  z=-3.5                               │
      │   [Mover2 ←→]                  │
  z=-4.5                               │
      │  P2●               ■Wall_Right  │
  z=-6│  (-7)              (7.5, -2)   │
      │                                 │
  z=-8│       ☉ 玩家起點 (0,0,-8)      │
      │                                 │
z -10 └─────────────────────────────────┘
     x=-10                           x=+10
```

> ☉ 玩家起點　● PickUp　■ 固定障礙　[←→] 移動障礙

---

## 3. 物件座標規劃表

### 3-1 場地基礎

| 名稱 | 位置 (x, y, z) | 大小 (x, y, z) | 備註 |
|------|---------------|----------------|------|
| Floor | (0, −0.25, 0) | (20, 0.5, 20) | 地板，BoxCollider |
| Wall_North | (0, 1, 10) | (20, 2, 1) | 北邊界牆 |
| Wall_South | (0, 1, −10) | (20, 2, 1) | 南邊界牆 |
| Wall_East | (10, 1, 0) | (1, 2, 20) | 東邊界牆 |
| Wall_West | (−10, 1, 0) | (1, 2, 20) | 西邊界牆 |

> 邊界牆均為純阻擋，球碰到只會彈開，不觸發任何懲罰。

---

### 3-2 玩家

| 名稱 | 起始位置 | 大小 | 標籤 | 組件 |
|------|---------|------|------|------|
| Player | (0, 0.5, −8) | scale (1,1,1) | Player | Rigidbody · BallController · AudioSource |

> Rigidbody 設定：mass=1，linearDamping=0.5，angularDamping=0.05，  
> Interpolation=Interpolate，CollisionDetection=ContinuousDynamic。

---

### 3-3 PickUp 道具（4 顆，targetScore = 4）

| 名稱 | 位置 (x, y, z) | 顏色 | 類型 | 標籤 |
|------|---------------|------|------|------|
| PickUp_01_Center | (0, 0.75, 6) | 青色 | 一般道具 | PickUp |
| PickUp_02_Yellow_BackLeft | (−7, 0.75, −6) | **黃色** | 黃色道具（IsYellow=true）| PickUp |
| PickUp_03_Right | (7, 0.75, 7) | 青色 | 一般道具 | PickUp |
| PickUp_04_Yellow_FrontLeft | (−6, 0.75, 6.5) | **黃色** | 黃色道具（IsYellow=true）| PickUp |

> 全部為 isTrigger Sphere（scale 0.6），掛載 `Pickup.cs`，碰到後 `SetActive(false)`。  
> 黃色 Material 的 `_BaseColor` = (0.98, 0.86, 0.06, 1)，符合 `IsYellowObject` 判斷門限。

---

### 3-4 固定障礙物（4 個）

| 名稱 | 位置 (x, y, z) | 大小 (x, y, z) | 行為說明 |
|------|---------------|----------------|---------|
| Obstacle_Wall_Center | (0, 1, 0) | (8, 2, 1) | 場地中央橫向牆，強迫玩家繞行左右兩端。東/西通道各寬 **5.5 units**（≥ 3.5×直徑） |
| Obstacle_Pillar_A | (−5, 1, −3.5) | (2, 2, 2) | 西南角柱，配合中央牆形成 Z 字型路線 |
| Obstacle_Pillar_B | (5, 1, 3.5) | (2, 2, 2) | 東北角柱，收集 PickUp_03 前的繞行點 |
| Obstacle_Wall_Right | (7.5, 1, −2) | (1, 2, 6) | 東側縱向牆，收窄東半場通道，北端開口寬 **6 units**，南端開口寬 **5 units** |

> 均為 BoxCollider（非 Trigger），碰到球只產生物理推力，無額外傷害邏輯。

---

### 3-5 移動障礙物（2 個，慢速來回）

| 名稱 | 起始位置 (x, y, z) | 大小 (x, y, z) | 移動軸 | 行程距離 | 速度 | 端點停頓 |
|------|--------------------|----------------|--------|---------|------|---------|
| Obstacle_Mover_1 | (−3, 1, 4.5) | (2, 2, 2) | X 軸 (+) | 6 units（x ∈ −3 ~ +3）| 2 m/s | 0.4 s |
| Obstacle_Mover_2 | (−2.5, 1, −4.5) | (2, 2, 2) | X 軸 (+) | 5 units（x ∈ −2.5 ~ +2.5）| 1.5 m/s | 0.4 s |

**通道分析（球直徑 1 unit）：**

| 移動障礙 | 牆側剩餘通道（min）| 是否滿足 ≥ 3×直徑 |
|---------|-------------------|-------------------|
| Mover_1（z=4.5，x ∈ [−3, +3]）| 東通道：10−3−1 = **6 units** | ✅ |
| Mover_2（z=−4.5，x ∈ [−2.5, +2.5]）| 東通道：10−2.5−1 = **6.5 units** | ✅ |

> 兩顆移動障礙物均為 `isKinematic=true` 的 Rigidbody，使用 `MovePosition` 推動；  
> 碰到玩家球只造成物理衝撞（推開），不觸發 OnTriggerEnter，無即死邏輯。

---

### 3-6 鏡頭與燈光

| 名稱 | 位置 | 旋轉 | 備註 |
|------|------|------|------|
| Main Camera | (0, 17, −13) | Euler (52°, 0°, 0°) | FOV 55，俯角全覽場地 |
| Directional Light | — | Euler (50°, −30°, 0°) | intensity 1.1，Soft Shadow |

---

## 4. 建議玩家行進路線（Normal 難度）

```
起點 (0, z=-8)
  ↓ 向北推進
  ↓ 避開 Mover_2（z=-4.5）等待時機穿越
  ↓ 拾取 PickUp_02 (-7, z=-6)（黃色）
  ↓ 繞過 Pillar_A (-5, z=-3.5)
  ↓ 從中央牆西側通道（x < -4）繞行
  ↓ 避開 Mover_1（z=4.5）等待時機穿越
  ↓ 拾取 PickUp_04 (-6, z=6.5)（黃色）
  ↓ 拾取 PickUp_01 (0, z=6)
  ↓ 從 Pillar_B 東側穿過
  ↓ 拾取 PickUp_03 (7, z=7)
  ↓ 4/4 ✓ You Win!
```

---

## 5. 腳本 Inspector 指派清單

### BallController（掛載於 Player）

| 欄位 | 值 | 說明 |
|------|----|------|
| moveForce | 25 | 預設值 |
| turnAssist | 1.5 | 預設值 |
| stopDamping | 2 | 預設值 |
| scoreText | UI/ScoreText | LevelSetupTool 自動指派 |
| winText | UI/WinText | LevelSetupTool 自動指派 |
| targetScore | **4** | LevelSetupTool 自動指派 |
| collectClip | （手動拖入 AudioClip）| 選填 |
| yellowCubeClip | （手動拖入 AudioClip）| 選填 |

### ObstacleMover（掛載於移動障礙物）

| 欄位 | Mover_1 | Mover_2 |
|------|---------|---------|
| moveAxis | (1, 0, 0) | (1, 0, 0) |
| distance | 6 | 5 |
| speed | 2 | 1.5 |
| pauseAtEnds | 0.4 | 0.4 |

> 以上值均由 `LevelSetupTool.cs` 透過 `SerializedObject` 自動寫入，不需手動調整。  
> 若需微調難度，可在 Inspector 修改 `speed`（提高→更難）或 `pauseAtEnds`（延長→更容易）。

---

## 6. 待 Editor 驗證項目

- [ ] 編譯無錯誤（Unity Console 無紅字）
- [ ] 執行 `Tools / _Project / Build Normal Level (Roll Ball)` 無 Exception
- [ ] Play Mode：WASD 滾球移動正常
- [ ] 拾取 4 顆 PickUp 後顯示 "You Win!" 且球停止
- [ ] 兩顆移動障礙物正常來回
- [ ] 碰撞固定/移動障礙物只被推開，不死亡
- [ ] Score UI 正確累加（0 → 1 → 2 → 3 → 4）
