# 灰烬行者 Project Ember

中文动作肉鸽游戏 Demo（Unity 6 / URP，俯视 2D 纸偶 + 程序化 Ink 渲染）。

- 引擎：Unity 6000.0.30f1（Windows），URP 17.0.1，Input System 1.8.1，Test Framework 1.4.2
- 当前基线：M34A（M33A + M34A 角色比例与动态双布尾围巾补丁）
- 本地工程路径：`E:\ProjectEmber-M34A-20261220-231644-356`
- 玩法：向右推进 6 个房间，三槽武器库（6 种武器）、宝箱换装、遗物、首领「戏王」；中文界面。
- 操作：WASD 移动、鼠标瞄准、左键轻击、右键重击、空格翻滚、1/2/3 武器、E 互动、Esc 暂停、R 重开。

## 目录

- `Assets/`：脚本、资源、场景、测试（`_Game/Tests/EditMode`、`_Game/Tests/PlayMode`）
- `Packages/`、`ProjectSettings/`：Unity 工程配置
- `Docs/`：设计文档、各里程碑任务书与报告（M1–M34）
- 生成目录（未提交）：`Library/`、`Builds/`、`Logs/`、`Temp/`、`UserSettings/`

## 在 Unity 中打开

用 Unity 6000.0.30f1 打开本目录，等待导入后打开场景 `Assets/_Game/Scenes/CombatTest.unity`（或按 Docs/README 中的场景/启动方式）。

## 批处理验证（本机路径为示例）

```powershell
$u = 'E:\Unity\6000.0.30f1\Editor\Unity.exe'
& $u -batchmode -nographics -projectPath $PWD -runTests -testPlatform EditMode -testResults editmode.xml -logFile logs\editmode.log
& $u -batchmode -nographics -projectPath $PWD -runTests -testPlatform PlayMode -testResults playmode.xml -logFile logs\playmode.log
```

构建与实机取证脚本、补丁包由项目负责人在 `E:\EmberPatch-M34B`（GPT 交付包）中提供。
