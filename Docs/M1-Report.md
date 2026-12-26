# Project Ember · M1 工程基础与角色控制实施回报

- 回报日期：2026-12-18
- 状态：**M1 实现与本地验证已完成，等待总策划评审，未启动 M2**
- 证据目录：`E:/EmberEvidence/M1-20261218/`（下列相对路径均以此为根）

## 1. 环境与改动

| 项目 | 值 |
|---|---|
| 项目路径 | `E:/ProjectEmber` |
| 编辑器 | Unity 6000.0.30f1（Unity 6 LTS），`E:/Unity/6000.0.30f1/Editor/Unity.exe` |
| 渲染管线 | URP 17.0.1（`UniversalRenderPipelineAsset` 生效） |
| 输入 | Input System 1.8.1，`activeInputHandler=1`（Input System Package），Update Mode = Process Events In Dynamic Update |
| 其它包 | Test Framework 1.4.2、uGUI 2.0.0（均来自官方模板，无第三方依赖） |
| 新增内置模块 | `com.unity.modules.screencapture` 1.0.0、`com.unity.modules.imageconversion` 1.0.0（仅用于 Game View 截图证据） |
| 系统 | Microsoft Windows 11 家庭版 中文版 |
| 显卡 | NVIDIA GeForce RTX 5060 Laptop GPU（驱动 32.0.15.9613）；另有 AMD Radeon 610M |
| 桌面分辨率 | 2560×1600；Game View 截图实测 1707×875（≥1280×720） |
| 运行方式 | 测试/Setup 用 batchmode；截图与 FPS 限帧补测用 Editor GUI Play Mode（`evidence_run.log`） |

### 变更清单（均在 `E:/ProjectEmber` 内）

- `Assets/_Game/Scripts/PlayerController.cs`、`PlayerMotor.cs`、`PlayerDodge.cs`、`CameraFollow.cs`：M1 角色控制实现。
- `Assets/_Game/Scripts/Evidence/M1EvidenceHarness.cs`：Editor-only 证据采集（`#if UNITY_EDITOR`，仅在 `E:/EmberEvidence/M1-20261218/logs/evidence.request` 存在且 `evidence.done` 不存在时启动）。
- `Assets/_Game/Editor/M1Setup.cs`：`Ember.Editor.M1Setup.Build`，幂等生成/校验材质、Prefab、场景与设置（`Assets/_Game/Settings/EmberURPAsset.asset`、`EmberRenderer.asset`、`VolumeProfile.asset`）。
- `Assets/_Game/Editor/M1EvidenceLauncher.cs`：`Ember.EditorTools.M1EvidenceLauncher.RunVisualEvidence`，打开 CombatTest 场景、最大化 Game View、进入 Play Mode 采集证据。
- `Assets/_Game/Input/GameInput.inputactions`：Gameplay 映射（WASD 2DVector、鼠标位置、Space Roll）。
- `Assets/_Game/Tests/EditMode/MovementRulesTests.cs`（11 例）、`Assets/_Game/Tests/PlayMode/CombatTestTests.cs`（9 例）。
- 生成资产：`Assets/_Game/Materials/{Player,Floor,Wall,Pillar}.mat`、`Assets/_Game/Prefabs/Player.prefab`、`Assets/_Game/Scenes/CombatTest.unity`；模板自带样例场景 `SampleScene.unity` 与 Readme 已删除。
- `Packages/manifest.json`：新增 `com.unity.modules.imageconversion`、`com.unity.modules.screencapture`。
- ProjectSettings 关键改动：QualitySettings 移动端档默认渲染管线指向 `EmberURPAsset`、默认分辨率 1280×720、`productName=Project Ember`、`companyName=Ember Team`（模板自带 URP 设置沿用）。
- `browser-bridge` 等外部工具不属于工程交付物。

### 复现命令

```bash
# Setup（可重复执行，第二次日志 setup2.log）
"E:/Unity/6000.0.30f1/Editor/Unity.exe" -batchmode -nographics -projectPath "E:/ProjectEmber" \
  -executeMethod Ember.Editor.M1Setup.Build \
  -logFile "E:/EmberEvidence/M1-20261218/logs/setup2.log" -quit

# EditMode（11 例）
"E:/Unity/6000.0.30f1/Editor/Unity.exe" -batchmode -nographics -projectPath "E:/ProjectEmber" \
  -runTests -testPlatform EditMode -testResults "E:/EmberEvidence/M1-20261218/logs/editmode_final.xml" \
  -logFile "E:/EmberEvidence/M1-20261218/logs/editmode_final.log"

# PlayMode（9 例，含 60 s 连续运行）
"E:/Unity/6000.0.30f1/Editor/Unity.exe" -batchmode -nographics -projectPath "E:/ProjectEmber" \
  -runTests -testPlatform PlayMode -testResults "E:/EmberEvidence/M1-20261218/logs/playmode.xml" \
  -logFile "E:/EmberEvidence/M1-20261218/logs/playmode3.log"

# GUI Play Mode 画面与 FPS 限帧证据（非 batchmode；约 25 s 后自动退出）
"E:/Unity/6000.0.30f1/Editor/Unity.exe" -projectPath "E:/ProjectEmber" \
  -executeMethod Ember.EditorTools.M1EvidenceLauncher.RunVisualEvidence \
  -logFile "E:/EmberEvidence/M1-20261218/logs/evidence_run.log"
```

## 2. 原始结果

- Setup：`logs/setup.log`（第一次）、`logs/setup2.log`（第二次），两次 `[M1Setup] BUILD PASS`，退出码 0，无编译错误。
- EditMode：`logs/editmode_final.xml`、`logs/editmode_final.log`，`testcasecount=11 passed=11 failed=0 skipped=0`（11 例）。
- PlayMode：`logs/playmode.xml`、`logs/playmode3.log`，`testcasecount=9 passed=9 failed=0 skipped=0`（9 例）。
- 60 s 运行日志：`A09_RunLog.txt`、`logs/playmode3.log`。
- 画面采集日志：`logs/evidence_run.log`（含 manifest 模块导入后的正常编译与 Play Mode 退出记录；日志前段两条 `ScreenCapture` CS0103 为首次启动、补模块前的旧编译错误，已在后续运行解决）。
- 警告：最终 setup/editmode/playmode/evidence 日志中 `warning CS` 为 0；NUnit 无失败、无跳过、无异常测试。
- 建项/导入日志：`Import.log`。

## 3. 数据

- `Movement.csv`（列：case, driver, dt, fps, startX, startZ, endX, endZ, durationS, distanceM, expectedM, errorM, directionErrorDeg）
- `Aim.csv`：A03 各目标朝向、误差（度）。
- `Dodge.csv`：翻滚时钟边界（t=0/0.179/0.180/0.249/0.250/0.799/0.800）、长按 Space 2 s、A05 翻滚结果。
- `Camera.csv`（5609 行）：A08 采样，含相机位置、理想位置、距离误差、视口坐标、旋转误差与帧间位移。
- `A07_Contacts.csv`：四墙、墙角、柱子的碰撞最终坐标。
- `FpsLimits.csv`：关闭垂直同步后 30/60/120 目标限帧实测；备注还原 `vSyncCount=0`、`targetFrameRate=-1`。
- `DemoTrajectory.csv`（901 帧模拟时间 15 s，时间戳+位置+朝向+翻滚/无敌/冷却标志）与 `screens/demo_001..030.png`（每 0.5 s 一帧，15 s 连续演示）。

### FPS 限帧补测（GUI Play Mode，`FpsLimits.csv`）

| 目标 FPS | 实测 FPS | 按住时间 (s) | 位移 (m) |
|---|---|---|---|
| 30 | 29.99536 | 2.032864 | 12.19718 |
| 60 | 59.99500 | 2.000540 | 12.00324 |
| 120 | 119.9937 | 2.008023 | 12.04813 |

三档均达标，实测数据非理论目标值。

## 4. 画面

均为 Game View 原始 PNG（1707×875），输入与时间点见 `screens/screens_notes.txt`：

| 文件 | 内容 |
|---|---|
| `screens/01_spawn.png` | 出生全景：位置 (0,0,0)，朝向 +Z，无输入，t=0 |
| `screens/02_move_aim_opposite.png` | 按住 A 0.60 s（移动 -X）同时鼠标指右（+X），朝向误差 <0.01° |
| `screens/03_dodge_mid.png` | W+Space 起滚后 7 固定帧（0.117 s），IsDodging=true、IsInvulnerable=true |
| `screens/04_pillar_blocked.png` | 从 (5,0,0) 朝 +Z 推柱 1.00 s，最终 z=1.61（阈值 ≤1.71） |
| `screens/demo_001..030.png` | 15 s 连续演示帧，对应 `DemoTrajectory.csv` |

说明：截图由 Editor-only harness 在真实 GUI Play Mode 下用 `ScreenCapture.CaptureScreenshot` 取得；脚本化演示用 `PlayerController.AutoTick=false` 逐帧驱动，以保证截图时点与数值确定。真实 `Update/LateUpdate` + 实际 Input Actions 路径由 PlayMode 测试 A01–A09 覆盖。

## 5. 逐项验收表

| ID | 预期 | 实测 | 证据文件及测试名 | PASS / FAIL / NOT RUN |
|---|---|---|---|---|
| A01 | 两次 Build 后加载场景进入 Play：版本正确、URP 生效、Player/Camera/AudioListener 各一、引用完整、无粉材质/Missing Script/编译错误/异常 | 两次 Build 均 BUILD PASS；PlayMode 中 `UniversalRenderPipelineAsset` 生效、拓扑 1 Player + 1 Main Camera + 1 AudioListener、无 Missing Script；截图为正常 URP 蓝灰着色，无粉色；日志 0 编译错误 | `logs/setup.log`、`logs/setup2.log`、`logs/playmode.xml` → `A01_SceneLoads_WithExpectedTopology_AndUrp`、`screens/01_spawn.png`、`logs/evidence_run.log` | PASS |
| A02 | 输入系统八方向各 0.5 s，路程 6×时间 ±0.06 m，松开漂移 ≤0.01 m，反向键相消 | 八方向误差 ≤0.000003 m；W+S 与 A+D 位移均为 0；松开后漂移 0 | `Movement.csv` → `A02_*`、`logs/playmode.xml` → `A02_RealInput_EightDirections_MatchSixMetersPerSecond` | PASS |
| A03 | 鼠标四方位、柱后、左走右瞄、指向脚底；有效朝向误差 ≤2°，脚底/越界保持上次朝向 | 全部朝向误差 0°；柱后、脚底、越界均保持上次朝向（`A03_foot`、`A03_out_of_bounds` 朝向 (1,0)） | `Aim.csv`、`logs/playmode.xml` → `A03_Aim_FollowsMouse_IgnoresPillar_KeepsFacingAtFoot_AndOutOfBounds` | PASS |
| A04 | 固定步长 1/30、1/60、1/120：直行/斜行 1 s = 6±0.03 m；静止翻滚 1 s = 4±0.03 m；脚底高度 ≤0.06 m | 直行三档均 6.000000 m（误差 0）；斜行三档均 6.000001 m（误差 0）；静止翻滚三档为 4.000000 / 4.000000 / 3.999999 m（误差 ≤0.000001 m）；脚底高度 y=0.04 ≤0.06 | `Movement.csv` → `A04_*`、`logs/playmode.xml` → `A04_FixedStep_Tick_StraightDiagonalDodge_MatchContract` | PASS（见偏离说明 D1） |
| A05 | 朝右 W+Space 起滚后松 W、鼠标反向：向 +Z 4 m；静止向右翻滚：向 +X 4 m；单步 0.30 s 按 W：4.30 m；锁向正确、恢复可转向 | case1 终点 (0,4.000000)；case2 终点 (4.000000,0.000004)；case3 终点 (0,4.300000)；翻滚恢复后瞄准左侧朝向 (-1,0.000001)，误差 0° | `Movement.csv` → `A05_*`、`Dodge.csv`、`Aim.csv` → `A05_after_dodge_aim_left`、`logs/playmode.xml` → `A05_DirectionLock_StaticDodge_AndSingleLargeStep` | PASS |
| A06 | 无敌 0.180 关闭、翻滚 0.250 关闭、0.799 拒绝、0.800 接受；长按 2 s 只触发一次、不排队 | `Dodge.csv` A06 行：0.180 IsInvulnerable=false（0.179=true）；0.250 IsDodging=false（0.249=true）；0.799 accepted=false；0.800 accepted=true；长按 2 s dodgeStarts=1 且 2 s 处 IsDodging=false/IsInvulnerable=false | `Dodge.csv` → `A06_clock`、`A06_hold_space_2s`、`logs/playmode.xml` → `A06_Invulnerability_DodgeCooldown_Boundaries_And_NoQueuedRetrigger` | PASS |
| A07 | 四墙 1 m 翻滚后推墙 2 s、斜推墙角；根节点 |x|,|z| ≤14.71 m；撞柱 z ≤1.71 m；无穿越/飞起/弹射，可反向离开 | 北/南/东/西墙最终 14.610001 / -14.610001；东北角 14.621716；柱 (5,1.61)；无穿越弹射（测试通过） | `A07_Contacts.csv`、`logs/playmode.xml` → `A07_WallsAndPillars_BlockPlayer_WithoutTunnelingOrLaunching` | PASS |
| A08 | 相机收敛：旋转误差 ≤0.1°，停稳距理想位置 ≤0.02 m，最后 0.2 s 漂移 ≤0.005 m，玩家在画面内、无明显抖动 | 末行 distToIdeal=0.000056 m；rotErrorDeg=0；末 0.2 s 相机位置漂移 0；视口 X∈[0.5,0.5737]、Y∈[0.4697,0.5008]（玩家在画面内）；最大帧间位移 0.012917 m | `Camera.csv` → `A08`、`logs/playmode.xml` → `A08_CameraFollow_Converges_Smoothly_AndKeepsPlayerOnScreen` | PASS |
| A09 | 实际 Play Mode 连续 60 s、≥10 次翻滚；停用再启用控制脚本、重新进入 Play 输入仍生效；无异常/新增警告；给实际帧率与画面 | 60.000671 s / 285377 帧 / 4756.23 fps（batchmode 640×480 无上限，见偏离 D2）；dodgeStarts=30；maxAbsX=14.499262、maxAbsZ=14.501361；errors=0；停用期间移动 0，启用后 W 0.4 s 位移 2.400286 m、单次 Space 起滚 1 次；重载后 2.401451 m、起滚 1 次 | `A09_RunLog.txt`、`logs/playmode3.log`、`logs/playmode.xml` → `A09_RealPlayModeSixtySeconds_DisableEnable_Reload_InputStillWorks`、画面 `screens/*.png` | PASS |

## 6. 偏离任务书的决定

- **D1（A04 斜行起点）**：斜行从 (0,0,-8) 起步而非原点。原因：场景中 `Pillar_A` 位于 x∈[4,6]、z∈[2,4]，从原点向 +X/+Z 斜行 1 s 的路径为 y=x 直线，终点 (4.2426, 4.2426) 会撞到柱体 (4,4) 角附近，被碰撞提前截断，无法满足任务书“各自从原点固定步长直行/斜行 1 s 位移 6 m”的验收数值。直行仍从原点；斜行只平移起点，终点 (4.2426, -3.7574)，位移与误差按起点到终点计算。此冲突建议总策划确认：可改斜行测试起点、或微调柱位。
- **D2（A09 帧率口径）**：60 s 连续运行在 `-batchmode -nographics`（640×480）下执行，得到 4756 fps，属于无垂直同步/无渲染上限的测试环境读数，不代表正常显示帧率；真实画面帧率见 GUI Play Mode 的 `FpsLimits.csv`（30/60/120 三档实测 29.995/59.995/119.994 fps）。A09 的 60 s 运行不提供画面捕捉，画面证据来自独立 GUI 采集（`screens/`）。
- **D3（截图驱动）**：GUI 证据 harness 用 `AutoTick=false` + 每帧显式 `Tick(Time.deltaTime)` 驱动脚本化演示以确保截图时点确定；真实输入与自动 `Update/LateUpdate` 路径由 PlayMode 测试验证，两者互补。
- **D4（模块）**：为 `ScreenCapture` 证据采集在 `Packages/manifest.json` 补加 Unity 内置模块 `screencapture` 与 `imageconversion`，非第三方依赖。

## 7. 已修复问题

1. 首次 GUI 证据运行报 `error CS0103: The name 'ScreenCapture' does not exist`：manifest 缺 `com.unity.modules.screencapture`；已加模块并成功重跑（`evidence_run.log` 中旧错误之后的编译、采集均成功）。
2. 首次 PlayMode 运行 9 例仅 3 例通过（6 例失败），根因涉及 Input System 测试设备/输入时序（设备添加时机、活动 InputActionMap 启用时机）、A04 斜行起点与柱体冲突、A06 断言顺序；修正后 7 例通过。
3. 第二次运行仍挂 2 例：A03 脚底目标测试因相机跟随造成屏幕固定点漂移（朝向误差 180°）、A09 因角色循环后顶墙导致启用后 W 无位移（0.1135 m）；已在测试中分别加 `follow.SnapToTarget()` 与 `Teleport(Vector3.zero)/ResetDodge()` 复位，最终 9/9 通过。
4. A06 时钟边界在除测试断言顺序外，最终按任务书要求验证：0.179 无敌、0.180 无敌关闭、0.249 翻滚中、0.250 翻滚结束、0.799 拒绝、0.800 接受、长按 2 s 仅触发一次。

## 8. 剩余风险

- 未执行独立 Player 构建；M1 只要求 Editor 内 Play Mode 验证。
- 画面证据为 1707×875（约 1.95:1，非 16:9），满足 ≥1280×720，但 UI 排版未在 16:9 下单独覆盖（M1 无 UI）。
- GUI 脚本化演示非录像，无法直接证明实时输入延迟与无敌/冷却的视觉反馈；这两项由 `Dodge.csv` 时钟采样与 PlayMode 测试证明。
- A04 斜行起点偏离（D1）需总策划确认是否接受该场景冲突处理。
- `Camera.csv` 等 CSV 文件在多次 PlayMode 运行中追加写入，个别旧行可能不是最终一轮的数据；报告引用的数字均取自最后一轮时间戳连续区段。
- 未涉及战斗、动画、音频、UI、存档、关卡流程（按任务书不属于 M1）。

## 9. 停止条件确认

A01–A09 已全部通过且证据齐全；实现停在 M1，未启动 M2，等待总策划评审与 M2 任务书。
