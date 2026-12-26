using UnityEngine;

namespace Ember
{
    // One instance per attempt. Only accepted hits enter the totals.
    public sealed class BattleRecord
    {
        public int Light, Heavy, Effects, Taken, Avoided, Hits;
        public string Last = "";
        public float FlashUntil = -1f;
        public bool Blocked;
        public bool Empty => Light==0 && Heavy==0 && Effects==0 && Taken==0 &&
            Avoided==0 && Hits==0 && Last=="" && FlashUntil<0;

        // RoomController emits invariant, unquoted fields with fixed enum identifiers.
        public void Observe(string line)
        {
            if (line.IndexOf(",hit,",System.StringComparison.Ordinal)<0) return;
            var f=line.Split(',');
            if(f.Length!=12 || f[7]!="hit" || !int.TryParse(f[9],out int amount) || amount<0) return;
            if(f[4]=="player"){
                switch(f[6]){
                    case "Light1":case "Light2":case "Light3": Light+=amount;break;
                    case "Heavy": Heavy+=amount;break;
                    case "Burn":case "Storm":case "Blast": Effects+=amount;break;
                }
                return;
            }
            if(f[8]!="player") return;
            if(amount>0){
                Taken+=amount;Hits++;Last=f[6];Blocked=false;
            }else if(f[11]=="immune"){
                Avoided++;
                if(!Blocked && Time.unscaledTime<FlashUntil) return;
                Blocked=true;
            }else return;
            FlashUntil=Time.unscaledTime+.42f;
        }

        public string Source => System.Enum.TryParse<MoveType>(Last,out var m)?ZhUI.Move(m):"攻击";
        public static string Status(PlayerDodge d){
            if(d.IsInvulnerable)return "翻滚中 · 无敌";
            if(d.CanStart)return "翻滚就绪";
            int tenths=Mathf.Max(1,Mathf.CeilToInt(d.CooldownRemaining*10f-.0001f));
            return $"翻滚冷却 {tenths/10}.{tenths%10} 秒";
        }
    }
}
