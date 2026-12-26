# Project Ember | M2 核心战斗与打击手感 实施回报

日期：2026-12-18（北京时间）
依据：`Docs/ProjectEmber-M2-v0.1.md`、`Docs/ProjectEmber-Baseline-v0.1.md`
结论：**B01–B10、R1–R3 全部通过；等待总策划评审，未启动 M3。**
证据包：`E:/EmberEvidence/M2-20261218-122000/`（6.1 MB，可移动/打包，全部为 2026-12-18 最终构建产物）

## 1. 环境与运行 ID

- Windows 11 家庭版 64 位；Unity **6000.0.30f1**（Windows x64），URP **17.0.1**，Input System **1.8.1**，Test Framework **1.4.2**，uGUI 2.0.0，C# 标准库；无 Cinemachine/DOTS/第三方控制器/付费资源。
- 显卡：AMD Radeon 610M + NVIDIA GeForce RTX 5060 Laptop GPU（驱动 32.0.15.9613）；桌面 2560×1600。
- GUI 证据（Editor Play Mode，Game View **1707×875**，`isBatchMode=False`，`ProcessEventsInDynamicUpdate`）：
  - R2 Session 1：`enteredPlayMode` 12:22:39.785 → `exitedPlayMode` 12:23:43.900
  - R2 Session 2：12:23:47.696 → 12:24:50.130
  - R2 Session 3：12:24:53.920 → 12:26:59.346；`evidence.done` 已写；退出码 0
  - 运行 ID 见 `logs/R2_Reentry.csv`（session/playCount/时刻）
- 批处理验证（最终源码，均在 GUI 证据之后、同一工作树重跑以保持一致）：
  - `logs/setup1.log`、`logs/setup2.log`：两次 `M2Setup.Build` 成功，退出码 0
  - `EditMode.xml`（test-run id=2，04:29:12Z）：**11/11 Passed**
  - `PlayMode.xml`（test-run id=2，04:29:28Z–04:30:51Z）：**18/18 Passed**（含 M1 A01–A09 回归、R1、B02–B08）
- 最终包内 GUI 证据（12:22–12:27）与 setup/测试重跑（12:28–12:30）之间**未改动任何源码或场景**，仅因 M2 证据脚本的截图时序修复而重跑测试/Setup 以保证包内材料出自同一最终构建。

## 2. 变更清单（相对 M1）

新增（`Assets/_Game/Scripts/`）：
- `Combat/AttackData.cs`（攻击配置 ScriptableObject，含配置校验）、`Combat/DamageInfo.cs`、`Combat/IDamageable.cs`、`Combat/Health.cs`、`Combat/HitStop.cs`、`Combat/HitFeedback.cs`、`Combat/MeleeHitDetector.cs`、`Combat/PlayerCombat.cs`、`Combat/SwordView.cs`、`Combat/TrainingDummy.cs`、`Combat/CombatLab.cs`
- `Player/PlayerController.cs`（重写：帧驱动 `Tick(PlayerInputFrame, unscaledDt)` 的战斗分段消费、顿帧时钟、输入缓存/取消/冷却、`ResetForLab`）、`Player/PlayerDodge.cs`（补 `ResetState`）
- `Evidence/M2EvidenceHarness.cs`、`Editor/M2EvidenceLauncher.cs`（仅 `#if UNITY_EDITOR` 证据工具，不进包）
- `Editor/M2Setup.cs`：幂等创建/校验 CombatLab 场景与资产（材质、Prefab、四招 AttackData、训练靶 4 个、URP 资产引用、层级与组件引用校验）
- `Assets/_Game/Settings/Attacks/Light1.asset`、`Light2.asset`、`Light3.asset`、`Heavy.asset`；`Assets/_Game/Prefabs/TrainingDummy.prefab`；`Assets/_Game/Scenes/CombatLab.unity`
- `Tests/PlayMode/CombatLabTests.cs`（B02–B08、R1，共 9 个测试；B01 由 Setup/场景与既有 A01 覆盖）
- `Packages/manifest.json` 增加内置模块 `com.unity.modules.imageconversion@1.0.0`、`com.unity.modules.screencapture@1.0.0`（只为证据截图，无第三方依赖）

修改：
- `Assets/_Game/Input/GameInput.inputactions`：增加 `Gameplay/LightAttack`（左键）、`Gameplay/HeavyAttack`（右键）两个 Button 动作
- 训练靶与图层沿用 M1 的 `Dummy` 层、`Dummy_*` 标签；玩家保持 `Player` 层、`CharacterController` 半径 0.38、高度 1.8、站立中心 y=0.95，无 Rigidbody
- 数值（`M2Setup` 配置）：Light1 20/0.08/0.10/0.20s 半径2.2 110° 顿帧0.035s；Light2 25/0.12/0.10/0.20s 半径2.4 130° 顿帧0.035s；Light3 40/0.18/0.14/0.28s 半径2.8 160° 顿帧0.055s；Heavy 60/0.30/0.15/0.35s 半径3.5 360° 顿帧0.070s；顿帧仅冻结战斗、闪白0.08s、击退0.25m/0.16s 回位；训练靶 HP 200；重击冷却 0.6s；缓存 0.15s；轻击可取消点=收招起点；重击取消点 0.45s；攻击移动速度 轻击 2.4m/s、重击 0、收招 3.6m/s、常态 6m/s

## 3. 规范偏差 / 实现决定

1. **A04 平移起点**：沿用已获认可的 M1 调整，从 `(0,0,-8)` 沿斜线测试（原点直线路径会撞 Pillar_A）；位移误差 0。
2. **B09 关键帧的驱动方式**：`M2EvidenceHarness` 在 CombatLab 中用 `AutoTick=false` + `PlayerController.Tick` 手动推进到每招有效窗中点后截图（否则编辑器帧率下无法保证截到 0.04–0.05s 的有效窗）；B09 的叠加扇区几何（半径/角度/方向）从 `SwordView` 的弧面 Mesh 顶点实测。真实输入路径由 PlayMode 测试 B02–B08（InputSystem 虚拟设备 + 真实 Update/LateUpdate）与 R2 三轮真实 Play Mode 会话覆盖。
3. **R2 输入**：三轮会话用 InputSystem 虚拟 Keyboard/Mouse 设备（每帧 `QueueStateEvent`）驱动真实输入动作与玩家 `Update`，非物理键鼠；W/Space/左键/右键/R 的按下-释放调度在 `logs/Evidence_Notes_Session*.txt`/`R2_Session*.csv` 中可核查。
4. **性能采样口径**：B10 的实测 FPS 来自 GUI Editor Play Mode 的 Game View 实时帧（`R2_Session3.csv`：sampleFrames=94678，avg=769.74，min=79.34，maxFrame=0.0126s）；不是 batchmode 无显卡的值。缓存与对象计数在每轮首/尾采样；`objectCountStart/End=44`、`rendererCount 17→17`、`materialCount 150→150`。
5. **HitStop 数值**：`M2Setup` 中 Heavy=0.070s；旋转到首帧命中时已消耗约 0.001s，故 `b09_heavy_active_hitstop.png` 中 remaining=0.069s（帧粒度容差内）。
6. **M2Setup 幂等**：可重复运行，不清除已有工程改动、不覆盖已改 GUID；`setup1.log`/`setup2.log` 均成功。

## 4. 复现命令（PowerShell，工作目录任意）

```powershell
$u='E:\Unity\6000.0.30f1\Editor\Unity.exe'
$p='E:\ProjectEmber'
$o='E:\EmberEvidence\M2-20261218-122000'
# 证据包要求：先确保 $o\logs\evidence.request 存在（内容任意，如 run=1），并清空旧 evidence.done
foreach ($i in 1,2) {
  & $u -batchmode -nographics -projectPath $p -executeMethod Ember.Editor.M2Setup.Build -logFile "$o\logs\setup$i.log" -quit | Out-Host
}
& $u -batchmode -nographics -projectPath $p -runTests -testPlatform EditMode -testResults "$o\EditMode.xml" -logFile "$o\logs\EditMode.log" | Out-Host
& $u -batchmode -nographics -projectPath $p -runTests -testPlatform PlayMode -testResults "$o\PlayMode.xml" -logFile "$o\logs\PlayMode.log" | Out-Host
# GUI 三轮证据（会自己进/退 Play Mode 三次并退出 Editor）
& $u -projectPath $p -executeMethod Ember.EditorTools.M2EvidenceLauncher.Run -logFile "$o\logs\evidence_run.log"
```

## 5. 验收实测表

| 编号 | 要求 | 结果 | 证据与实测值 |
|---|---|---|---|
| B01 | 场景/预制体/四招资产/输入动作/引用齐全，装配幂等，旧 A01–A09 回归通过 | PASS | `setup1.log`、`setup2.log` 退出码0；`EditMode.xml` 11/11；`PlayMode.xml` 18/18（含 A01–A09） |
| B02 | 真实 InputActions 三连（点击/地面指向/连续输入） | PASS | `PlayMode.xml::B02_RealInputActions_ThreeHitChain`；R2 三轮 27/27/63 次三连调度无卡死 |
| B03 | 缓存窗 0.15s、连段窗 0.25s、不接受/越界/过期边界 | PASS | `PlayMode.xml::B03_BufferAndComboWindows` |
| B04 | 扇区几何、朝向锁定、遮挡 LOS、靶心（双靶）、重击全向命中 | PASS | `PlayMode.xml::B04_DetectorGeometry_LOS_Lock`；三个扇区半径/角度误差均 0（`B09_Overlay.csv`） |
| B05 | 重击 0.6s 冷却、不可缓存、不可轻击取消、可翻滚取消点 | PASS | `PlayMode.xml::B05_Heavy_Cooldown_And_Cancel` |
| B06 | 取消点、移动速度（轻击2.4/重击0/收招3.6/常态6）、输入优先级 | PASS | `PlayMode.xml::B06_CancelPoints_Speed_Priority` |
| B07 | 翻滚无敌帧、无敌内命中、扣血/闪白/击退、死亡/禁用/启用/重载后恢复、同帧 Space+H | PASS | `PlayMode.xml::B07_Invulnerability_Death_Reset`、`B07_SameFrameSpaceAndH_RealUpdate` |
| B08 | 1/30、1/60、1/120、大步长、顿帧（不吞冷却/无敌/缓存、无漂移） | PASS | `PlayMode.xml::B08_FixedSteps_And_HitStop`；B09 重击顿帧视觉帧 remaining=0.069s |
| B09 | 四招有效窗叠加图、闪白/后移/归位、拖尾、顿帧、挥空无反馈 | PASS | `B09_Overlay.csv`：Light1 2.2/110°、Light2 2.4/130°、Light3 2.8/160°、Heavy 3.5/360°，radiusError/angleError/directionError 全 0，arcVisible 全 True；7 张截图 `screens/b09_*.png`；`B09_Notes.txt` 逐图说明；挥空：hitstop active=False、四靶 HP=200/200/200/200；翻滚取消：0.21s 取消，invulnerable=True、沿 +Z 位移 |
| B10 | 连续≥120s、≥50 次出招、≥10 次翻滚、≥5 次 R、禁用启用、入 Play 重新进入、无异常/警告增长、对象首尾一致 | PASS | `R2_Session3.csv`：125.0001s、sampleFrames 94678、fpsAvg 769.74、fpsMin 79.34、maxFrame 0.0126s、scheduledAttacks 63、Rolls 37、Resets 6、walkDistance 2.398m、对象 44→44、Renderer 17→17、Material 150→150、logErrors/Exceptions/Warnings 全 0；`R2_Reentry.csv` 三条进入/退出；`screens/r2_session3_end.png` |
| R1 | A03 柱后瞄准目标回归 + 四向/向上/向下翻滚 + 翻滚中无敌；60s 旧验证重跑 | PASS | `PlayMode.xml::R1_PillarAimRegression`、`A09_RealPlayModeSixtySeconds_DisableEnable_Reload_InputStillWorks`；A09 旧证据（M1 包）保留，未覆盖 |
| R2 | 同一 Editor 连续 Play→退出→再进 Play 三次、Editor 回调+SessionState 记录；每轮走0.4s、翻滚、≥1轮≥60s、不重载场景 | PASS | `logs/R2_Reentry.csv` 3 次 entered/exited + allSessionsComplete；Session1/2/3：walls 62.0003/62.0005/125.0001s，walk 2.4059/2.4005/2.3981m（0.4s 每次），翻滚 15/15/37，Setup 在 Play 前完成、无场景重载；FPS 749.46/760.77/769.74，min 77.8–90.3，异常 0 |
| R3 | 最终两份 XML、Setup 日志、A01–A09 CSV、4 张图、演示轨迹齐全；演示含挥空、双靶三连、重击、翻滚取消、免伤 | PASS | `EditMode.xml`、`PlayMode.xml`、`logs/setup1.log`、`logs/setup2.log`；M1 最终 A01–A09 CSV/4 图保留在 `E:/EmberEvidence/M1-20261218/`（未覆盖）；新演示 `screens/demo_01..08.png`、`CombatFrames.csv`（660 帧，60Hz，11s，列：frame,gameTime,input,attackId,swingId,phase,target,hpBefore,hpAfter,playerHp,invulnerable,heavyRemaining,hitStopRemaining,posX,posZ），覆盖双靶三连（A/B）、重击、翻滚取消、无敌内/无敌后命中探针、+X 挥空、重击取消/被拒、R 重置 |

未测 / NOT RUN：Windows 独立包 Build 与打包运行（M2 未要求，M2Setup 仅装配编辑器场景）；手柄/键鼠外设；实际显示器的 16:9 窗口；M3 内容（敌人 AI、房间、掉落等，均未开始）。

## 6. 实机（Editor Play Mode）手感观察

- **输入延迟**：左键/右键在同一帧被 InputSystem 处理并进入 `Tick`（B02、B07 同帧测试）；三连中前摇 80–180ms、重击 300ms，点击到首伤害约 0.08–0.30s，属动作游戏可接受范围；缓存 150ms 使稍早的点击在进入缓存窗后生效，但缓存窗开启前（即距当前段结束 >0.15s）的点击会被丢弃，快速连点时需接近收招阶段再按；B03 已锁边界。
- **命中反馈与遮挡**：闪白（0.08s）+ 击退回位（0.16s）+ 顿帧（0.035–0.070s）在 1707×875 下清晰可见；360° 的重击扇形半径 3.5m，青色半透明覆盖会大面积盖住玩家周边与靶子，但靶体仍透过遮罩可见；轻击 110–160° 扇形也覆盖前半场。视觉上扇形/拖尾比闪白更抢眼，靶子白闪在扇形内略被冲淡。建议 M3 前可考虑把扇形不透明度略降或只描边（属观感建议，未改规格）。
- **收招与下一操作**：轻击在收招起点即可翻滚取消（0.20/0.22/0.32s），取消后立刻接翻滚，手感顺；重击不可被轻击取消且不能缓存，但 0.45s 后可由翻滚取消，重击后摇 0.35s 不走轻击缓存，期间再次按左键会被忽略，需等重击结束；顿帧期间缓存窗、冷却、无敌计时都不走（B08 已证不吞时间），不会因顿帧丢输入。轻击全程移速降到 2.4m/s（常态 6），收招恢复到 3.6m/s，连续三连后追位会有明显拖慢感（规格如此）。
- **稳定性**：三轮实时会话含 t=30–32s 禁用/启用玩家与 6 次 R 重置，未出现控制器锁死、卡在攻击/翻滚、HP 或对象数漂移；`PlayerCombat` 在禁用/重载后均回到 Idle。

## 7. 失败与修复记录（首错保留）

- 首次 PlayMode 运行（`E:/EmberEvidence/M2-tests/playmode1.xml`、`playmode2.xml`）：B04 segment2 丢锁、B06 轻击移动零速度，根因是 `PlayerController.Tick` 在攻击边界处把剩余步长按旧段状态处理以及输入解析在缓存窗开启前被拒；修复后 `playmode3.xml` 起全绿（18/18）。修复前后 XML 留在 `E:/EmberEvidence/M2-tests/`。
- GUI 证据首轮（已作废，同名文件被最终轮覆盖）：B09 Light2/Light3 截图跑到 Idle（`AdvanceToElapsed` 用全局累计时间而 `PlayerCombat.Elapsed` 每段重置），R2 `walkDistance=0`（W 按住窗是 [4.0,4.4) 而测量取了 [1.0,1.4)）；修复后 B09_Overlay 四招齐全、R2 walk 约 2.4m，最终数字见上表。
- 证据首轮误删 `logs/evidence.request` 导致空跑一次；已重建请求文件并重跑。

## 8. 证据包文件清单（`E:/EmberEvidence/M2-20261218-122000/`）

`EditMode.xml`、`PlayMode.xml`；`logs/setup1.log`、`logs/setup2.log`、`logs/EditMode.log`、`logs/PlayMode.log`、`logs/evidence_run.log`、`logs/evidence.request`、`logs/evidence.done`、`logs/R2_Reentry.csv`、`logs/Evidence_Notes_Session1..3.txt`、`logs/session.txt`；`R2_Session1..3.csv`；`B09_Overlay.csv`、`B09_Notes.txt`；`CombatFrames.csv`；`screens/b09_*.png`（7 张，含 `b09_whiff_no_feedback.png`）、`screens/demo_01..08.png`、`screens/r2_session1..3_end.png`。
