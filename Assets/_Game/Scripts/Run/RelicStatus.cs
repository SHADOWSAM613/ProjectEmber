namespace Ember
{
    public static class RelicStatus
    {
        public static int Bolt(RunBuild build)=>build.Has(Relic.Bolt)?build.LightProgress:-1;
        public static int Shade(RunBuild build)=>!build.Has(Relic.Shade)?-1:build.ShadePrimed?1:0;
        public static int Fury(RunBuild build,int hp,int max)=>
            !build.Has(Relic.Fury)?-1:hp>0 && build.Rate(hp,max)>build.Rate(max,max)?1:0;
        public static string Label(Relic key,int state){
            if(state<0)return "";
            switch(key){
                case Relic.Bolt:return state==2?"轻击→提线":state==1?"提线 1 / 3":"提线 0 / 3";
                case Relic.Shade:return state==1?"替身 +50%":"替身 · 待机";
                case Relic.Fury:return state==1?"背水 +30%":"背水 · 待机";
                default:return "";
            }
        }
    }
}
