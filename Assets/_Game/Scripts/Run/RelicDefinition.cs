using UnityEngine;
namespace Ember
{
    public enum Relic { Blade, Haste, Heart, Wind, Leech, Bolt, Burn, Blast, Crush, Echo, Shade, Fury }
    public sealed class RelicDefinition:ScriptableObject
    {
        public Relic id;
        public string title,description;
        public void Configure(Relic key)
        {
            id=key;
            string[] titles={"磨砺之刃","迅捷之锋","钢铁之心","疾风","汲血杯","提线轴","留影纸","双生剪","重压","回响","替身面","背水一战"};
            string[] texts={"所有剑击伤害提高 20%。","轻击速度提高 15%。","生命上限和当前生命\n各增加 25 点。","自由移动时，移速提高 12%。","每击败一名敌人，\n恢复 3 点生命。","每三刀轻击，第三刀命中拉线。\n翻滚留钉 4 秒，限 10 米。\n穿过至多 3 人，伤害 15 / 40。","轻击在首个目标脚下留影。\n半秒后斩印内最近一人 24 点。\n旧印未斩时不再留影。","半秒后脚下 2.4 米斩 25 点。\n拉开至 8 米内，连线也斩。\n同一人受一次双生斩。","重击伤害提高 40%。","重击冷却时间\n从 6 秒缩短至 4.8 秒。","翻滚后首刀伤害 +50%。\n挥空消耗，闪过攻击时\n每次翻滚多得 1 票。","生命低于 40% 时，\n轻击速度提高 30%。"};
            title=titles[(int)id];description=texts[(int)id];
        }
    }
}
