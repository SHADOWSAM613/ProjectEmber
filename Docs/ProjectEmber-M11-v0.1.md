# M11 · 翻滚时机与战斗复盘

目标是让玩家看出无敌何时结束、哪些攻击被闪过、每局伤害来自哪里。

- 左上角新增翻滚状态与冷却条。沿用 PlayerDodge 的 CanStart、IsInvulnerable 和 CooldownRemaining。就绪只代表翻滚冷却已结束，仍受攻击取消点限制。倒计时向上取整到 0.1 秒。无敌结束后的滚动尾段显示冷却。实际挡下攻击或受伤时显示 0.42 秒文字，受击优先。
- 暂停、胜利和失败页列出三类实际伤害、闪过次数、受击次数、累计损血、最后受击招式。轻击含三段，重击单列，遗物只计灼烧、闪电、爆燃的独立伤害。直接增伤归原招式。一次翻滚躲开两个判定算两次。治疗不冲抵累计损血。过门保留统计并清除瞬时提示，重开新建记录。无存档、无新按键。
- BattleRecord 订阅现有 RoomController 的固定 12 列战斗事件。只解析 hit 行，依赖已有事件字段顺序。RunDirector 管理订阅和重开，RunPanel 负责显示。保持音效、数值、伤害判定、镜头与房间内容。M10Setup 固定到已修正摘要，M11Setup 调用原装配链并检查六张地面为 Texture2D。

## 验收

两次 Setup、EditMode 至少 42、PlayMode 至少 53。M1101 至 M1104 检查三类伤害、翻滚边界、真实免伤及受伤、跨房与重开。保留 M10 回归、三胜及第四局失败。WindowsAudit 记录 Ledger.csv 的四组开局与结算。Verify-M11 以 Route.csv 映射每房，逐笔重算 Combat.csv，核对计数、末次招式与清零。复审 M11Roll、M11Recharge、M11Avoid、Paused、End1 至 End3 和 ReviewLost，关注顶部状态、首领读招、底部复盘与退出提示互不遮挡。保留 1080p 战斗均值至少 60 FPS、超过 100 ms 或失焦复审。另报战斗中至少 50 ms 的帧数和相邻慢帧对，有慢帧时导出 SlowFrames.csv。
