using System;
using System.Collections.Generic;

namespace Ember
{
    public static class RelicRefresh
    {
        // A separate stream preserves the original draws on all untouched routes.
        public static Relic[] Draw(RunBuild build,Relic[] current,int seed,int room)
        {
            if(build==null||current==null||current.Length!=3)return Array.Empty<Relic>();
            var pool=new List<Relic>();
            foreach(Relic id in Enum.GetValues(typeof(Relic)))
                if(build.Eligible(id)&&Array.IndexOf(current,id)<0)pool.Add(id);
            if(pool.Count<3)return Array.Empty<Relic>();
            var rng=new Random(unchecked(seed^(room*73856093)^0x524F4C4C));
            for(int i=0;i<3;i++){
                int j=rng.Next(i,pool.Count);
                var tmp=pool[i];pool[i]=pool[j];pool[j]=tmp;
            }
            return pool.GetRange(0,3).ToArray();
        }
    }
}
