# 《灰烬行者》M1 工程基础与角色控制实施任务书
Project Ember · v0.1 · 下达给 DeepSeek Harness · 立即执行，仅限 M1

## 1　交付目标
在 E:\ProjectEmber 打开 CombatTest，按 Play 即可用键鼠移动、瞄准和翻滚，镜头稳定跟随，墙和障碍能阻挡玩家。工程关闭重开后仍能复现。交付工程、自动化测试、运行证据和结论。细节自行处理，失败先定位、修复并回归，无需用户操作。

禁止扩展到攻击、伤害或生命系统、敌人、房间流程、遗物、正式 UI、动画树、音效、联网、存档、打包。无敌仅提供只读时间标志，实际免伤留到 M2。不引入 Cinemachine、DOTS、第三方控制器或付费资源。允许仅测试使用的输入注入、轨迹采样和截图工具。

## 2　工程建立与依赖
1. Windows PowerShell 中定位 Hub 安装的 6000.0.30f1/Editor/Unity.exe，核对版本和许可证。目标不存在时可用下列命令建空工程，或用 Hub 的 Universal 3D 模板。空工程须完成下述 URP 设置。已有同版本 Ember 工程则先保留已有改动，增量执行。非空陌生目录、版本不符或编辑器占用时不要覆盖、升级或删锁。可在同盘新建独立的 ProjectEmber-M1-日期 目录并报告实际路径。不要修改其他项目。
2. 用该版本 Package Manager 解析 com.unity.render-pipelines.universal（17.0 系列）、com.unity.inputsystem（兼容正式版）、com.unity.test-framework（兼容正式版）。模板已有兼容版沿用。保存 Packages/manifest.json、packages-lock.json、ProjectSettings 和全部资产 .meta，回报精确版本。安装与脚本导入分开执行，等待解析及重编译结束。无法联网先检查本机缓存和模板，禁止切换旧输入方案蒙混通过。
3. Player Settings 设 Active Input Handling 为 Input System Package (New)，按需重启。Input System 事件处理选择 Dynamic Update。Linear 色彩空间，Windows x86_64，1 单位等于 1 m，Time Scale 1。Graphics 默认管线和所有启用的 Quality 档使用同一 URP Asset，绑定 Universal Renderer，开启主光阴影。模板已有等价资产可复用并记录路径。运行时断言当前管线为 UniversalRenderPipelineAsset。
4. 执行顺序为建工程 → 解析包、重启 → 写入文件并编译 → 生成及保存资产 → 关闭重开验证 → 两组测试 → 图形模式取证。每步等待进程退出，日志分开，失败时保留原始记录。下面是命令骨架，替换实际 Unity 路径。仅新建时执行 createProject，两段命令之间完成上述配置。

~~~powershell
$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.30f1\Editor\Unity.exe'
$P = 'E:\ProjectEmber'
$Out = 'E:\EmberEvidence\M1-' + (Get-Date -Format yyyyMMdd-HHmmss)
New-Item -ItemType Directory -Force -Path $Out | Out-Null
function Invoke-EmberEditor([string[]]$Arguments) {
    & $Unity @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Unity returned $LASTEXITCODE" }
}
# 仅新建空工程时执行
if (-not (Test-Path $P)) {
    Invoke-EmberEditor @('-batchmode','-quit','-createProject',$P,'-logFile',"$Out\Create.log")
}
~~~

~~~powershell
$Base = @('-batchmode','-projectPath',$P)
foreach ($Pass in 1,2) {
    Invoke-EmberEditor ($Base + @('-quit','-executeMethod','Ember.Editor.M1Setup.Build','-logFile',"$Out\Setup-$Pass.log"))
}
foreach ($Mode in @('EditMode','PlayMode')) {
    Invoke-EmberEditor ($Base + @('-runTests','-testPlatform',$Mode,'-testResults',"$Out\$Mode.xml",'-logFile',"$Out\$Mode.log"))
    if (-not (Test-Path "$Out\$Mode.xml")) { throw "Missing $Mode results" }
}
~~~

测试命令不加 -quit，检查 XML 实际执行数、失败、跳过和用例名。图形取证不加 -nographics，若 batchmode 无法获取有效画面，改用有图形设备的 Editor Play Mode 取证。不要用场景编辑视图替代运行画面。

## 3　最小文件清单
以下路径相对 Assets/_Game/。花括号内每项均为独立文件。命名空间 Ember，编辑器代码 Ember.Editor。附加必要文件说明用途。

| 路径 | 要求 |
|---|---|
| Scenes/CombatTest.unity | 唯一启动场景，加入启用的场景列表首位 |
| Prefabs/Player.prefab | 保存组件及子物体引用，场景内为连接实例 |
| Input/GameInput.inputactions | 不依赖自动生成包装类 |
| Materials/{Floor,Wall,Body,Facing}.mat | URP/Lit，共享材质 |
| Settings/{EmberURP,EmberRenderer}.asset | 或模板中等价资产 |
| Scripts/Ember.Runtime.asmdef | 引用 Unity.InputSystem，使用 URP 类型时添加对应运行时程序集 |
| Scripts/Player/{PlayerController,PlayerMotor,PlayerDodge}.cs | 输入编排、移动碰撞、翻滚状态 |
| Scripts/Camera/CameraFollow.cs | 镜头 |
| Editor/{Ember.Editor.asmdef,M1Setup.cs} | 仅 Editor，引用 Runtime、Input System 及用到的 URP 程序集 |
| Tests/EditMode/{Ember.EditMode.asmdef,MovementRulesTests.cs} | Test Assembly，限 Editor |
| Tests/PlayMode/{Ember.PlayMode.asmdef,CombatTestTests.cs} | PlayMode Test Assembly，加载实际场景 |
| 工程根目录 Docs/M1-Report.md | 回报及复现步骤，原始证据置于 $Out |

测试程序集引用 Runtime、测试框架及实际调用的包。使用 InputTestFixture 时配置对应测试程序集及包测试依赖，避免把 NUnit 或 UnityEditor 引入运行时。

## 4　场景、Prefab 和 Inspector
世界 +Y 向上，+Z 为屏幕上方，+X 为右。以下尺寸为世界米，根物体无旋转、缩放 1，另有说明除外。

| 对象 | 配置 |
|---|---|
| Arena/Floor | Cube，中心 (0,-0.25,0)，尺寸 (30,0.5,30)，顶面 y=0，BoxCollider |
| Arena/North、South | 中心 (0,1,±15.25)，尺寸 (31,2,0.5) |
| Arena/East、West | 中心 (±15.25,1,0)，尺寸 (0.5,2,30) |
| Arena/Pillars | 两个 2×2×2 方柱，中心 (5,1,3)、(-5,1,-3) |
| Player | 初始 (0,0,0)，脚底为原点，面向 +Z，挂三个玩家脚本及 CharacterController |
| Player/Visual | 胶囊高 1.8、半径 0.35，中心 y=0.9。前方加橙色箭头或短条，局部 +Z 端伸至 0.85 m，俯视可读。删除视觉网格自带碰撞体 |
| Main Camera | 唯一 MainCamera 和 AudioListener，正交 Size 8，旋转 (55,0,0)，Near 0.1，Far 80，挂 CameraFollow，target 拖入场景 Player，禁止作为玩家子物体 |
| Directional Light | 旋转 (50,-30,0)，白色强度 1.2，软阴影。地面冷灰、墙柱深灰、角色浅色，场外背景深蓝灰 |

墙柱均为非 Trigger BoxCollider，环境静态，玩家与环境层碰撞启用。不挂 Rigidbody。CharacterController 配置 height 1.8、radius 0.35、center (0,0.9,0)、skinWidth 0.04、stepOffset 0.2、slopeLimit 45、minMoveDistance 0。地面可加无碰撞网格线辅助观察。Inspector 参数用序列化字段，校验正值及无敌时长 ≤ 翻滚时长 ≤ 冷却。Prefab 内互引，不保存场景相机引用，场景控制器通过 MainCamera 获取并缓存。

## 5　脚本契约与逐帧逻辑
### 5.1 PlayerController
Inspector 绑定 GameInput、motor、dodge、visual。Gameplay 映射含 Move（Value/Vector2，WASD 2D Vector，数字归一化）、Point（Pass Through/Vector2，<Mouse>/position）、Dodge（Button，<Keyboard>/space，按下沿）。OnEnable 启用，OnDisable 禁用并清理暂存输入，重复启停不能重复订阅。缺必要引用时明确报错并禁用组件。

- Update 采样一次，Space 用 WasPressedThisFrame。公开 Tick(Vector2 move, Vector2 pointerPixels, bool dodgePressed, float dt) 供测试复用，正常游戏用 Time.deltaTime。测试接管时停用自动 Tick，禁止双步进。只读 Facing、IsInvulnerable。失焦时清空输入，不缓存翻滚。
- 提供 TryGetAim(Ray ray, Vector3 origin, out Vector3 direction)。用 Camera.ScreenPointToRay 与经过脚底的水平数学平面相交，忽略墙体。水平差小于 0.1 m、无正向交点或鼠标越界则保持最近有效朝向，初始 +Z。普通移动时每帧立即朝向鼠标，仅转 Visual 的 Y 轴。禁止用移动方向覆盖鼠标瞄准。
- 顺序为采样 → 非翻滚时更新瞄准 → 尝试起滚 → 按状态分段计算位移 → 移动并推进时钟 → LateUpdate 跟随。翻滚期间视觉和位移方向锁定，退出后首个普通控制步恢复瞄准。不缓存冷却中按键。

### 5.2 PlayerMotor
Inspector 绑定 CharacterController，speed=6，groundStick=2 m/s。公开静态 PlanarInput(Vector2 input) 返回 (x,0,y)，长度限制为 1。公开 MoveStep(Vector3 horizontalDelta, float seconds) 返回 CollisionFlags。普通位移为 PlanarInput × speed × seconds。每段给 CharacterController.Move 一次世界位移，叠加向下 2 × seconds 贴地量。本期仅平地。不得直接改根节点位置移动、叠加物理速度或绕开墙。位移被挡时丢弃受阻分量，不补偿距离。测试重置位置前禁用控制器，重启后同步物理。

### 5.3 PlayerDodge
distance=4 m，duration=0.25 s，invulnerableDuration=0.18 s，cooldown=0.80 s。公开 bool TryStart(Vector3 move, Vector3 facing)、void Advance(float seconds)，只读 IsDodging、IsInvulnerable、Direction、RemainingDuration、CooldownRemaining、Speed。初始就绪，禁用重置。用累计游戏时间或等效计时，测试可传入 dt，边界容差不超过 0.00001 s。

- 非翻滚且冷却归零才接受按下沿。有效移动输入优先，否则使用当前朝向，取水平单位向量并锁定。按住不连滚。速度 16 m/s。碰墙仍消耗正常时间。
- 起手 t=0，翻滚区间 [0,0.25)，无敌 [0,0.18)，t≥0.80 可再次起滚。冷却覆盖翻滚。只读标志依据当前时间求值。
- 每帧翻滚段取 min(dt, RemainingDuration)，执行 Direction × 16 × 段时长，再 Advance。余时走普通移动并推进冷却，不能多算或少算一帧。普通帧也推进时钟。dt≤0 不推进。测试在起手后立即读取 t=0 状态。

### 5.4 CameraFollow
Inspector 绑定 target，distance=18，smoothTime=0.10 s，固定旋转。公开 SnapToTarget()、Step(float dt)。初始化及重置时立即对齐并清空阻尼速度。理想位置 target.position − camera.forward × 18。LateUpdate 用 Vector3.SmoothDamp 和显式 dt 平滑位置，旋转恒定，不跟随玩家转向。禁止震动、缩放或动态转镜。测试手动 Step 时停用自动跟随。

### 5.5 M1Setup 与测试脚本
M1Setup.Build() 为 public static void，支持菜单与 -executeMethod。生成或复用指定资产、设置引用、保存 Prefab 和场景、配置启动场景、保存资产并校验。输入文件可预写后导入。仅处理本任务拥有的对象，重复执行两次不得新增重复实例、材质或丢失 GUID。校验失败抛出明确异常。MovementRulesTests 测纯计算与时钟，CombatTestTests 测场景接线、真实输入路径、碰撞与镜头。每例独立复位，清理测试设备并恢复全局设置。

## 6　验收矩阵
下列编号逐项回报。所有误差均指绝对误差。合成按键应经过实际 Input Actions，数值测试可直接驱动 Tick。至少一次用自动 Update、LateUpdate 在真实 Play Mode 跑通。

| ID | 操作 | 通过条件 |
|---|---|---|
| A01 | 连续执行两次 Build 后关闭重开，加载场景进入 Play | 版本正确，URP 生效，玩家、相机、监听器各一，引用完整，无粉色材质、Missing Script、编译错误或运行异常 |
| A02 | 经输入系统依次按八方向各 0.5 s，测量实际游戏时间，松开再观察 0.5 s | 各方向正确，路程与 6×实际按住秒数偏差 ≤0.06 m，松开漂移 ≤0.01 m，反向键相消 |
| A03 | 鼠标指向四个方位及柱后地面，向左走同时向右瞄准，再指向脚底 | 有效朝向误差 ≤2°，柱不干扰，脚底保持上次朝向，无非法数值 |
| A04 | 原点固定步长分别 1/30、1/60、1/120 s，直行和斜行各 1 s，再独立测试静止翻滚 1 s | 每组水平位移分别为 6±0.03、6±0.03、4±0.03 m，脚底高度绝对值 ≤0.06 m。记录为模拟步长 |
| A05 | 朝右按 W+Space，起滚后松 W 并反向移动鼠标。另测静止向右翻滚 | 第一例向 +Z，第二例向 +X，终点误差 ≤0.03 m。锁向正确，恢复后能转向。另测单步 0.30 s 持续按 W 得 4.30±0.03 m |
| A06 | 独立起滚记录 t=0、0.179、0.180、0.249、0.250、0.799、0.800 s；按住 Space 2 s | 无敌于 0.180 关闭，翻滚于 0.250 关闭，0.799 拒绝，0.800 新按接受。长按只触发一次，提前按下无排队 |
| A07 | 从离四墙各 1 m 处正向翻滚再持续推墙 2 s，斜推墙角；从 (5,0,0) 朝 +Z 翻滚撞柱 | 根节点水平坐标绝对值均 ≤14.71 m，撞柱 z≤1.71 m。无穿越、飞起、延迟弹射，可反向离开 |
| A08 | 连续移动、翻滚、转向再静止 1 s，采样相机位置和旋转 | 玩家在画面内，旋转误差 ≤0.1°，停稳后距理想位置 ≤0.02 m，最后 0.2 s 漂移 ≤0.005 m，运行画面无明显抖动 |
| A09 | 实际 Play Mode 连续运行 60 s，至少 10 次翻滚，停用再启用控制脚本，重新进入 Play | 输入仍生效，无重复触发、异常或新增项目警告，提供实际运行帧率与画面 |

额外在设备允许时关闭垂直同步，分别尝试 30、60、120 FPS 限帧，报告实测帧率、按住时间和位移。未达到的档标为未实测，不能把目标帧率或固定 dt 写成实测。恢复原设置。此补测不替代 A04。

## 7　回报包与停止条件
向总策划回传 Docs/M1-Report.md 及下列可访问文件。若传输受限，先贴报告全文、结果摘要和关键截图，保留原件。

- 环境与改动：实际路径、编辑器和包版本、显卡、分辨率、运行方式、变更清单、复现命令、偏离任务书的决定。
- 原始结果：建项或导入日志、两次 Setup 日志（分开命名）、EditMode.xml、PlayMode.xml、对应日志、60 s 运行日志。列出通过/失败/跳过数量及所有警告归因。空测试集不算通过。
- 数据：Movement.csv 至少含 case、驱动方式、dt、实测 FPS 或 NA、起终点、耗时、距离、误差；Dodge.csv 含时间、方向、位置、翻滚和无敌标志、剩余冷却、是否接受输入。附镜头收敛数据。
- 画面：至少 1280×720 的 Game View PNG，包含出生全景、移动与瞄准相反、翻滚中、贴墙或撞柱四张，注明输入和时间点。另附 10～20 s 连续演示，无法录像可交有时间戳的连续帧及对应轨迹。截图不能单独证明无敌和冷却。
- 逐项表头为 ID｜预期｜实测｜证据文件及测试名｜PASS / FAIL / NOT RUN。列出已修复问题和剩余风险。阻断时附首条相关错误、堆栈、复现步骤、尝试及结果。

A01～A09 全通过且证据齐全才可建议 PASS。未测项明确保留，环境无法运行时报告 BLOCKED。实现完成后停在 M1，等待总策划评审，不自行启动 M2。
