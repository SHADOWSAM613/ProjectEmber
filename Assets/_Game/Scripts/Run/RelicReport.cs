using UnityEngine;
namespace Ember
{
    // One run only. No sampling in Update and no mutation of live attack state.
    public sealed class RelicReport
    {
        public int Burn,Storm,Blast,BurnHits,StormHits,BlastHits,Healing;
        public int Total=>Burn+Storm+Blast;
        public bool Empty=>Total==0 && Healing==0 && BurnHits+StormHits+BlastHits==0;
        public void Add(string kind,int applied){
            if(applied<=0)return;
            switch(kind){
                case "Burn":Burn+=applied;BurnHits++;break;
                case "Storm":Storm+=applied;StormHits++;break;
                case "Blast":Blast+=applied;BlastHits++;break;
            }
        }
        public void Leech(int before,int after){if(after>before)Healing+=after-before;}

        // A live Swing would advance lightning and consume Shade. Model a fresh hit on a copy.
        public static int Preview(RunBuild build,int raw,bool heavy,bool dodge){
            var copy=new RunBuild();
            foreach(var key in build.Owned)copy.Take(key);
            if(dodge)copy.ArmDodge();
            return copy.Swing(raw,heavy,out _);
        }
        static string Sum(int amount,int hits)=>$"已造成 {amount} 点伤害   ·   命中 {hits} 次";
        public string Detail(Relic id,RunDirector run){
            var b=run.Build;
            var p=run.room.player;
            var hp=run.room.HP;
            switch(id){
                case Relic.Burn:return Sum(Burn,BurnHits);
                case Relic.Bolt:return Sum(Storm,StormHits);
                case Relic.Blast:return Sum(Blast,BlastHits);
                case Relic.Leech:return $"已恢复 {Healing} 点生命";
                case Relic.Heart:return $"当前生命 {hp.Current} / {hp.Max}";
                case Relic.Echo:return $"重击冷却 {b.HeavySeconds:0.##} 秒";
                case Relic.Wind:return $"自由移动 {p.Motor.Speed*b.MoveFactor:0.##} 米/秒";
                case Relic.Haste:case Relic.Fury:
                    return $"当前轻击速度 +{Mathf.RoundToInt((b.Rate(hp.Current,hp.Max)-1)*100)}%";
                case Relic.Blade:
                    return $"轻击一段 {Preview(b,p.Combat.Attacks[0].Damage,false,false)}   ·   重击 {Preview(b,p.Combat.Attacks[3].Damage,true,false)}";
                case Relic.Crush:return $"重击 {Preview(b,p.Combat.Attacks[3].Damage,true,false)} 点伤害";
                case Relic.Shade:return $"翻滚后首击用重击 {Preview(b,p.Combat.Attacks[3].Damage,true,true)} 点伤害";
                default:return "";
            }
        }
    }
}
