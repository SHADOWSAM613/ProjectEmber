# ZH1 中文排版及诊断增量包

源工程为中文 M5B-ZH-20261218-175551-512。四个脚本更新遗物手动断行、提示文字亮度与底色、首领面板顶部占用、普通怪名牌避让及自动诊断。沿用字库和战斗规则。旧版文档仅供参考。

Windows 和 NoShots 分别是开截图与关截图的两个进程。两者运行同一 EXE 和三枚固定种子，之后均有审图流程。NoShots/Flow.csv 中截图事件仅为对应流程标记。两组都有 CSV 取证开销。两次的战斗结果、实际帧率与输入时序可能不同，不保证逐帧一致。

Phases.csv 在自动验证期间预分配记录区，退出前写盘。每行按当前帧号记录 Update 至 LateUpdate、LateUpdate 至 WaitForEndOfFrame、帧末至下一次 Update 的 Stopwatch 墙钟毫秒。阶段缺失为 -1。GC 列为两次 Update 之间 CollectionCount 增量，超出当前 GC 支持代数的列复用最高代，不求和。unityMs 取当前 Unity 帧时，阶段记录覆盖至下一帧，应结合相邻行核查。没有 GPU 专属计时。验证进程不会调整战斗时间、禁用 GC 或删除慢帧。
