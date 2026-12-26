# Project Ember｜M2 核心战斗与打击手感实施任务书 v0.1
下达给 DeepSeek Harness。M1 评审为 PASS WITH ISSUES。立即执行，预计 2～4 个开发日。自行处理实现细节、修复并回归，完成后停在 M2。

## 0　先补 M1 证据，保护现有工程
沿用 E:\ProjectEmber、E:\Unity\6000.0.30f1\Editor\Unity.exe、URP 17.0.1、Input System 1.8.1、Test Framework 1.4.2。保留现有 Scripts 平铺路径、Roll 动作名、程序集、包锁和 GUID。先记录工作树并保存可恢复快照，不清除已有改动。每次运行独建 E:\EmberEvidence\M2-日期时间\，各次结果分目录，禁混写旧 CSV。证据工具使用参数或本次请求文件确定路径，旧采集器默认不触发。

- R1：A03 玩家原点，先朝 -X，再把 (7.5,0,4.5) 投影到屏幕，地面方向穿过 (5,3) 柱。应转向 normalize(5,0,3)，误差 ≤2°，不能沿用旧朝向。补测用同一屏幕点分别启用/禁用柱碰撞后朝向相同，恢复现场。若该点出界则沿同射线选柱后可见点。另测脚底和越界保持。记录初值、期望、实测。
- R2：在同一 Editor 进程自动进入 Play → 退出到 Edit → 再进入 Play。用 Editor 状态回调和 SessionState 记录两轮，不能用重载场景代替。两轮都走正常 Update/LateUpdate 和 Input Actions，W 约 0.4 s，位移误差 ≤0.06 m，Space 单按起滚一次。至少一轮图形运行 60 s、≥10 次翻滚，记录实际 FPS、异常及全部警告，附首中尾帧。采集脚本不得替换正常控制路径。
- R3：保留 A04 斜行起点 (0,0,-8)，柱位不变。归档最终两份 XML、Setup 日志、A01～A09 单轮 CSV、四张 PNG 和演示轨迹。旧数据无法分离则重跑。检验 XML 非空且无失败、无跳过。R1/R2 失败先修控制或测试再接战斗，补证随 M2 一起回报。

## 1　目标及边界
打开 CombatLab 即可移动瞄准、左键逐击三连、右键范围重击、翻滚取消后摇、击打多木桩、验证免伤与死亡。完成可读的出剑、命中和收招。保留 CombatTest 作为纯移动回归场景。禁止敌人 AI、刷怪、房间流程、遗物、完整 HUD、音频系统、第三方包、正式角色动画、掉落和打包。无需外部资产。

## 2　文件与接线
以下相对 Assets/_Game，花括号每项独立文件。运行时命名空间 Ember，沿用现有程序集，补齐测试引用，禁止运行时引用 UnityEditor。新增 .meta 一并保留。

| 文件 | 实施内容 |
|---|---|
| Input/GameInput.inputactions、Scripts/PlayerController.cs | 增加 Gameplay/LightAttack 和 HeavyAttack，Button，分别绑定鼠标左右键，按下沿一次。保留旧 Tick、AutoTick、Roll 和禁用清理 |
| Scripts/Combat/{DamageInfo,IDamageable,Health,AttackData,MeleeHitDetector}.cs | 伤害契约、生命、配置、判定 |
| Scripts/Combat/{PlayerCombat,SwordView,HitFeedback,HitStop}.cs | 战斗状态、程序挥剑、反馈和局部顿帧 |
| Scripts/Training/{TrainingDummy,CombatLab}.cs | 木桩反馈、实验场重置与调试 |
| Data/Attacks/{Light1,Light2,Light3,Heavy}.asset | 四份 AttackData，只读配置 |
| Prefabs/{CombatPlayer,TrainingDummy}.prefab | 前者为 Player 的 Variant，保留基础引用。后者含两个子碰撞体，共用根 Health |
| Materials/{Sword,Target,Arc}.mat、Scenes/CombatLab.unity | 银白剑、赭色靶、半透明橙色攻击表现，URP 兼容 |
| Editor/M2Setup.cs | Ember.Editor.M2Setup.Build()，幂等生成、接线、保存、校验，第二次不能重复对象、丢 GUID 或覆盖手调参数 |
| Tests/EditMode/CombatRulesTests.cs、Tests/PlayMode/CombatLabTests.cs | 数值、时钟、真实场景及输入回归，另补 R1/R2 所需工具 |
| 工程根 Docs/M2-Report.md | 结果、复现命令、已知问题及证据索引 |

复制 CombatTest 的环境、相机和光照到独立场景，替换唯一玩家并重绑相机。保留 CombatTest 在构建列表，追加 CombatLab，打开后者保存。检查旧 M1Setup 不会在重新执行时吞掉新动作、场景或引用。CombatPlayer 在原点朝 +Z，Visual 下挂 SwordPivot/Sword 和无碰撞拖尾，禁用视觉网格 Collider。玩家 Health=100，绑定原 PlayerDodge。PlayerController 可选绑定 PlayerCombat，缺省时保持 M1 控制。攻击数组按表顺序绑定，Detector 指向根及目标层，SwordView 绑定同一配置、剑和弧面，场景只设一个 HitStop。

木桩 200 HP，脚底为根，半径约 0.3 m、高 1.8 m，两个 Trigger 分别覆盖躯干和头，均在专用 TrainingTarget 层，查询显式包含 Trigger。使用空闲层，不覆盖现有层。靶 A (0,0,1.6)、B (1,0,1.5)、C (0,0,-2.8)、D (0,0,4)。初始朝前时轻击命中 A/B，重击命中 A/B/C。靶根固定，受击仅视觉后移，便于重复测量。场景角落小型调试叠字显示 HP、攻击段、阶段、重击剩余、最近伤害和靶 HP。仅实验场启用 H 对玩家请求 10 伤害，R 重置玩家、相机、木桩、状态、计时、缓存、反馈及输入，禁止重复订阅。死亡后仍可 R。

## 3　正式数值
时间单位为游戏秒，角度为完整水平夹角，距离从玩家脚底到靶根水平中心。总时长含三个阶段，不含顿帧。

| 动作 | 伤害 | 前摇 | 有效 | 后摇 | 总长 | 半径 m | 夹角 | 可翻滚起点 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Light1 | 20 | .10 | .10 | .18 | .38 | 2.2 | 110° | .20 |
| Light2 | 25 | .12 | .10 | .20 | .42 | 2.4 | 130° | .22 |
| Light3 | 40 | .18 | .14 | .28 | .60 | 2.8 | 160° | .32 |
| Heavy | 60 | .30 | .15 | .30 | .75 | 3.5 | 360° | .45 |

重击起手开始冷却 6.00 s，取消后摇不退款。轻击前摇及有效期移动速度 2.4 m/s，重击对应阶段站定，所有后摇 3.6 m/s，空闲 6 m/s。无自动突进。翻滚沿用 4 m、0.25 s、无敌 [0,.18)、冷却 .80 s。

## 4　接口与逻辑
1. DamageInfo 为只读值，含 source、swingId、attackId、amount、point、direction。IDamageable 暴露 bool IsAlive、bool TryApplyDamage(in DamageInfo hit)。Health 提供 Current、Max、IsAlive、Damaged、Died、ResetToFull()。无敌、已死、非正伤害返回 false，无事件。有效伤害扣至最低 0，先发实际扣血事件再发一次死亡。死亡停止控制、清攻击、隐藏剑和靶判定，保留重置入口。玩家无敌只读既有 PlayerDodge，不另计时。
2. AttackData : ScriptableObject 存表中原始参数、攻击 ID 和方向，派生总长与取消点，校验正数及角度。运行时状态严禁写回资产。PlayerCombat 提供 Phase、AttackId、Elapsed、SwingId、HeavyRemaining、ResetState()、TryBeginAttack(...)、Advance(float dt)。允许等效命名并回报映射。唯一驱动为 PlayerController，禁止两个 Update 重复推进。保留旧 Tick 签名，新增包含左右键按下沿的输入结构及重载，测试与实机共享逻辑。
3. 空闲同时按键时按可执行的翻滚、重击、轻击顺序只取一项。翻滚中攻击丢弃。每段起手用当前鼠标有效方向锁定视觉和命中方向，下一段可重新瞄准。记录最新有效瞄准但不得在段内转剑追踪。后摇接受翻滚，成功时清连击和缓存，立即用原翻滚规则移动；前摇和有效期翻滚输入丢弃。失败的翻滚不取消攻击。攻击中右键丢弃。
4. 第一、二段结束前最后 .15 s 接受一次左键缓存，提前输入丢弃，多按不叠加。段结束有缓存立即进下一段；否则恢复空闲，结束后 [0,.25) s 内再按接下一段，恰好 .25 s 重回第一段。第三段不缓存，结束重置。重击、成功翻滚、禁用、死亡或 R 清连击。长按左右键均不连发。禁用再启用不得留下攻击、顿帧或输入，不能借此刷新重击冷却。
5. 以相位边界分段消费 dt，区间左闭右开，跨完整有效窗也必须判定，余时传给下一阶段。先处理当前时刻输入，再推进对应移动和攻击，进入有效窗立即采样，窗内每步检测。翻滚起手同刻先更新无敌再处理 H。移动、翻滚、攻击和冷却共用一个游戏时钟，各段只推进一次。禁止动画事件作为唯一命中依据。
6. MeleeHitDetector.BeginSwing(id)、Sample(origin,forward,data)、EndSwing()。按层广查候选，范围留足高度余量，以根节点做水平距离及点积精判，边界包含，360° 跳过角度，同位置算命中。胸高连线遇墙柱则阻挡，排除自己、地板、Trigger 与视觉网格。按根 Health 实例跨帧去重，每挥每目标最多请求一次，下一挥清空。避免固定缓冲区满时静默漏靶。多靶全部结算后才启动一次顿帧。
7. SwordView 按同一相位驱动，前摇举剑，有效期从扇形一侧扫至另一侧，第二击反向，第三击加宽，重击显示全圆冲击环。有效期显示与判定一致的完整扇区或圆，剑尖为动作表现。拖尾寿命 .08 s。HitFeedback 仅成功扣血时触发，MaterialPropertyBlock 闪白 .08 s，视觉沿受击方向退 .12 m 并于 .16 s 内归位，避免材质实例增长。死亡保留可辨识倒下反馈。
8. HitStop.Request(seconds) 轻一/轻二 .035、轻三 .055、重击 .070。每挥首次成功命中一次，多靶不累加，挥空不触发。用局部冻结计时，按未缩放 dt 消耗冻结预算，恢复后消费余时，不改全局 timeScale。冻结战斗、位移、翻滚、冷却和挥剑，继续接收符合窗口的输入边沿一次，镜头与调试重置正常。测试可关闭顿帧测纯数值，另测开启后的实际表现。

## 5　验收矩阵
除注明外用独立复位场景，计时逻辑误差 ≤0.0001 s，画面采样容差一渲染帧。记录每个断言，禁止只测模拟副本。

| ID | 操作与合格值 |
|---|---|
| B01 | 两次 M2Setup 后重开，两场景均可进 Play，无丢引用、重复对象、粉材质、编译或运行错误。R1/R2/R3 及 M1 全套回归通过 |
| B02 | 真实 Input Actions、AutoTick=true，静止朝 +Z，关闭顿帧，在 0/.30/.70 s 按左键。1.40 s 三段结束，A/B 各 200→180→155→115，C/D 不变。每靶三次伤害，三枚不同 swingId |
| B03 | 首段 .229 s 再按丢弃，.230 s 接受，多按仅续一段；无缓存结束后 .249 s 接第二段，.250 s 回第一段。左右键分别长按 7 s 只起手一次 |
| B04 | 同靶双 Collider、多帧停留只扣一次。轻一半径 2.20/2.21 m、夹角相对正向 55°/55.1° 分别命中/落空。柱后靶不受伤，挥空不顿帧。段中转鼠标锁向，续段能改朝向 |
| B05 | 单独重击使 A/B/C 各剩 140，D 200。5.999 s 拒绝，6.000 s 新按接受。后摇翻滚不能刷新冷却 |
| B06 | 四招分别在取消点前 .001 s 拒绝翻滚、恰到取消点允许，缓存清空，无残余判定。翻滚中左右键无效。正交验证各阶段移动倍率及同帧优先级 |
| B07 | 翻滚相对时间 0、.179 s 请求伤害不扣血、无事件，.180 s 扣 10。致死伤害后 HP=0、死亡仅一次，死后不能移动出招，R 完整恢复。另测木桩死亡、复位 |
| B08 | 30/60/120 模拟步长按相位插入输入，三连均 85。另从轻一开始单步 .35 s、重击单步 .60 s 仍各命中一次。开启顿帧测单靶及多靶冻结时长相同，冷却不偷跑 |
| B09 | GUI 实际运行，给出三段和重击的有效窗叠图，扇区半径偏差 ≤0.1 m、方向误差 ≤3°。闪白、后移、归位、拖尾、命中顿帧逐项可见，挥空无受击反馈 |
| B10 | 连续运行 ≥120 s，≥50 次出招、≥10 次翻滚、≥5 次 R，含禁用启用及重新进 Play。无卡死、重复输入、异常、新增项目警告或持续增长的材质实例。记录实测 FPS 和首尾对象数 |

## 6　执行与回报
沿用 M1 已验证命令，先编译。以下 PowerShell 在编辑器关闭后执行，GUI 取证另开图形会话。按实际程序集补充测试，禁止用筛选跳过旧用例。

~~~powershell
$u='E:\Unity\6000.0.30f1\Editor\Unity.exe'
$p='E:\ProjectEmber'
$o='E:\EmberEvidence\M2-'+(Get-Date -Format yyyyMMdd-HHmmss)
New-Item -ItemType Directory -Path $o | Out-Null
foreach ($i in 1,2) {
  & $u -batchmode -projectPath $p -executeMethod Ember.Editor.M2Setup.Build -logFile "$o\setup$i.log" -quit | Out-Host
  if ($LASTEXITCODE -ne 0) { throw "Setup $i failed" }
}
foreach ($mode in 'EditMode','PlayMode') {
  & $u -batchmode -projectPath $p -runTests -testPlatform $mode -testResults "$o\$mode.xml" -logFile "$o\$mode.log" | Out-Host
  if ($LASTEXITCODE -ne 0) { throw "$mode failed" }
  [xml]$doc=Get-Content -Raw "$o\$mode.xml"
  $cases=$doc.SelectNodes('//test-case')
  if (!$cases.Count -or @($cases | Where-Object { $_.result -ne 'Passed' }).Count) { throw "Check $mode XML" }
}
~~~

回传 Docs/M2-Report.md 和可读取的证据包，勿只给本机路径。包括变更与复现命令、R1～R3/B01～B10 实测表、全部日志和 XML、每次运行 ID、Combat.csv（帧号、游戏时间、输入、攻击 ID、挥击序号、阶段、目标、前后 HP、免伤、冷却、顿帧）、性能采样、四招关键帧、15～30 s 正常输入录像或带时间戳连续帧及轨迹。演示至少包含挥空、双靶三连、重击、翻滚取消和免伤。另给实现者手感观察，指出输入延迟、反馈遮挡和收招是否影响下一次操作。失败保留首错及修复前后结果。未测标 NOT RUN，等待总策划评审，禁止提前启动 M3。
