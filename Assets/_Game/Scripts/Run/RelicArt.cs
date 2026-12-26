using UnityEngine;
namespace Ember
{
    // Original marks on a 32-unit grid. Each path is a list of line endpoints.
    public static class RelicArt
    {
        static readonly int[][][] marks={
            new[]{new[]{8,21,21,4,28,3,27,10,11,24},new[]{5,17,15,27},new[]{10,22,4,28},new[]{3,26,6,29},new[]{14,18,23,9}},
            new[]{new[]{4,15,14,7,24,6,19,11,27,10,17,20,8,22},new[]{5,27,18,14},new[]{5,20,9,16},new[]{13,26,20,24}},
            new[]{new[]{16,4,27,8,26,18,22,24,16,29,10,24,6,18,5,8,16,4},new[]{16,13,12,11,10,14,16,21,22,14,20,11,16,13}},
            new[]{new[]{4,11,18,11,21,8,19,5,15,5,13,7},new[]{7,16,25,16,28,13,26,10},new[]{4,21,19,21,22,24,20,27,16,27,14,25}},
            new[]{new[]{7,6,25,6,23,15,16,20,9,15,7,6},new[]{16,20,16,26},new[]{10,27,22,27},new[]{16,9,14,13,16,15,18,13,16,9},new[]{7,9,3,9,5,14,9,15},new[]{25,9,29,9,27,14,23,15}},
            new[]{new[]{4,6,28,6},new[]{10,6,7,22,14,28,22,22,20,6},new[]{16,6,16,19},new[]{5,24,26,24}},
            new[]{new[]{6,4,21,4,27,10,27,28,6,28,6,4},new[]{21,4,21,10,27,10},new[]{10,19,16,13,22,19,16,25,10,19}},
            new[]{new[]{5,4,15,18,23,26,28,24,27,19,21,18,16,20,5,4},new[]{27,4,17,18,9,26,4,24,5,19,11,18,16,20,27,4}},
            new[]{new[]{14,5,28,17,23,23,9,11,14,5},new[]{15,16,5,26,8,29,18,19},new[]{6,8,10,3},new[]{24,26,29,21}},
            new[]{new[]{8,7,16,4,24,7,24,11,18,16,24,22,24,26,16,29,8,26,8,22,14,16,8,11,8,7},new[]{12,10,20,10},new[]{13,23,16,21,19,23}},
            new[]{new[]{16,4,25,11,28,23,17,29,6,23,9,11,16,4},new[]{10,16,14,18},new[]{22,16,18,18},new[]{4,12,7,7},new[]{3,21,4,17}},
            new[]{new[]{4,7,14,14,16,24,18,14,28,7,23,23,16,29,9,23,4,7},new[]{16,4,13,8,16,12,19,8,16,4}}
        };
        static readonly int[] palette={0xffc26d,0xffdf8d,0x80e4cb,0x72e7da,0xff9280,0x81f2d4,0xffdda1,0xe5acff,0xffb079,0x91baff,0xc5a6ff,0xff818d};
        public static Color Tint(Relic key){
            int v=palette[(int)key];return new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
        }
        public static Texture2D Make(Relic key){
            const int n=128;
            var pixels=new Color32[n*n];
            foreach(var path in marks[(int)key]){
                for(int i=2;i<path.Length;i+=2){
                    int ax=4*path[i-2],ay=4*path[i-1],bx=4*path[i],by=4*path[i+1];
                    int dx=bx-ax,dy=by-ay;
                    for(int y=Mathf.Min(ay,by)-6;y<=Mathf.Max(ay,by)+6;y++)
                    for(int x=Mathf.Min(ax,bx)-6;x<=Mathf.Max(ax,bx)+6;x++){
                        float u=Mathf.Clamp01(((x-ax)*dx+(y-ay)*dy)/(float)(dx*dx+dy*dy));
                        float rx=x-ax-u*dx,ry=y-ay-u*dy;
                        byte a=(byte)(255*Mathf.Clamp01(4.6f-Mathf.Sqrt(rx*rx+ry*ry)));
                        int j=(n-1-y)*n+x;
                        if(a>pixels[j].a)pixels[j]=new Color32(255,255,255,a);
                    }
                }
            }
            var icon=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Seal_"+key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            icon.SetPixels32(pixels);icon.Apply(true,false);return icon;
        }
        // Isolated calculations prevent a preview consuming a dodge charge or a lightning count.
        static int Damage(RunBuild source,Relic pick,bool after,bool heavy){
            var sim=new RunBuild();
            foreach(var k in source.Owned)if(k!=pick)sim.Take(k);
            if(after)sim.Take(pick);
            if(pick==Relic.Shade)sim.ArmDodge();
            return sim.Swing(heavy?60:20,heavy,out _);
        }
        public static string Preview(Relic k,RunBuild b,int max){
            switch(k){
                case Relic.Blade:return $"轻击一段  {Damage(b,k,false,false)} → {Damage(b,k,true,false)}";
                case Relic.Crush:return $"重击  {Damage(b,k,false,true)} → {Damage(b,k,true,true)}";
                case Relic.Shade:return $"翻滚后重击  {Damage(b,k,false,true)} → {Damage(b,k,true,true)}";
                case Relic.Heart:return $"生命上限  {max} → {max+25}";
                case Relic.Haste:return "轻击速度  +15%";
                case Relic.Wind:return "自由移动  6 → 6.72 米/秒";
                case Relic.Leech:return "击败 1 人  →  生命 +3";
                case Relic.Bolt:return "守卫与首领 40 · 无钉从自身起";
                case Relic.Burn:return "定点 1.65 米 · 敌人可躲开";
                case Relic.Blast:return "追人或合击 · 双刀共 49";
                case Relic.Echo:return "重击冷却  6 → 4.8 秒";
                default:return $"生命低于 {max*4/10}  →  轻击速度 +30%";
            }
        }
    }
}
