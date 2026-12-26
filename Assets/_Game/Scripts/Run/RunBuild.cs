using System;
using System.Collections.Generic;
using UnityEngine;
namespace Ember
{
    // One copy of each relic per run. No writes to shared definition assets.
    public sealed class RunBuild
    {
        readonly List<Relic> owned=new List<Relic>();
        public IReadOnlyList<Relic> Owned=>owned;
        public bool Has(Relic r)=>owned.Contains(r);
        public bool Eligible(Relic r)=>!Has(r)&&(r!=Relic.Blast||Has(Relic.Burn));
        public bool Take(Relic r)
        {
            if(!Eligible(r))return false;
            owned.Add(r);return true;
        }
        public Relic[] Roll(System.Random rng)
        {
            var pool=new List<Relic>();
            foreach(Relic key in Enum.GetValues(typeof(Relic)))if(Eligible(key))pool.Add(key);
            if(pool.Count<3)throw new InvalidOperationException("Insufficient distinct offers");
            for(int i=0;i<3;i++){
                int j=rng.Next(i,pool.Count);Relic a=pool[i];pool[i]=pool[j];pool[j]=a;
            }
            return pool.GetRange(0,3).ToArray();
        }
        public float HeavySeconds=>Has(Relic.Echo)?4.8f:6f;
        public float MoveFactor=>Has(Relic.Wind)?1.12f:1f;
        public float Rate(int hp,int max)=>1+(Has(Relic.Haste)?.15f:0)+(Has(Relic.Fury)&&hp*5<max*2?.30f:0);
        bool primed;
        int swings;
        public int LightProgress=>swings%3;
        public bool ShadePrimed=>primed;
        public event Action Rolled;
        public void ArmDodge(){primed=Has(Relic.Shade);Rolled?.Invoke();}
        public void EnterRoom(){primed=false;swings=0;}
        public int Swing(int raw,bool heavy,out bool lightning)
        {
            lightning=!heavy && ++swings%3==0 && Has(Relic.Bolt);
            float mult=(Has(Relic.Blade)?1.2f:1f)*(heavy&&Has(Relic.Crush)?1.4f:1f)*(primed?1.5f:1f);
            primed=false;return Mathf.FloorToInt(raw*mult+.5f);
        }
    }
}
