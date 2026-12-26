using UnityEngine;
namespace Ember
{
    // One visual set, six floor plates. No edits to navigation or collision.
    public sealed class CourtView:MonoBehaviour
    {
        static readonly string[] titles={"灰烬前厅","疾风厅","钢铁厅","残影厅","纸偶厅","熔炉"};
        static readonly int[] swatches={0xe2b579,0x69dfcd,0xb3d6ff,0xc4a4ff,0xffac7d,0xff8538};
        public static string Title(int stage)=>titles[stage-1];
        public static Color Accent(int stage){
            int v=swatches[stage-1];return new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
        }
        public static int Count(RoomDefinition room){
            int n=0;foreach(var w in room.waves)n+=w.slots.Length;return n;
        }
        public static string Preview(RoomDefinition room,int stage){
            var counts=new int[4];
            foreach(var wave in room.waves)foreach(var s in wave.slots)counts[(int)s.kind]++;
            string line=$"下一房间   ·   {Title(stage)}     /     {room.waves.Length} 波";
            for(int i=0;i<4;i++)if(counts[i]>0)line+="     "+ZhUI.Name((Species)i)+" × "+counts[i];
            return line;
        }
        readonly Texture2D[] plates=new Texture2D[6];
        Material floor,rune;
        MeshRenderer surface;
        RunDirector run;
        public int Stage {get;private set;}
        public int Mask {get;private set;}
        public int Entries {get;private set;}
        public bool Bound=>Stage>=1 && Stage<=6 && surface && surface.enabled &&
            surface.sharedMaterial==floor && floor.GetTexture("_BaseMap")==plates[Stage-1] &&
            floor.GetTextureScale("_BaseMap")==Vector2.one;
        public string Plate=>Bound?plates[Stage-1].name:"unbound";
        public void Bind(RunDirector owner,MeshRenderer ground,Material slab,Material trim){
            run=owner;surface=ground;floor=slab;rune=trim;
            for(int i=0;i<6;i++){
                var t=Resources.Load<Texture2D>("Court/Court"+(i+1));
                if(!t||t.width!=2048||t.height!=2048)throw new System.InvalidOperationException("Court texture "+(i+1));
                plates[i]=t;
            }
            surface.sharedMaterial=floor;
            floor.SetTextureScale("_BaseMap",Vector2.one);
            floor.SetTextureOffset("_BaseMap",Vector2.zero);
            run.Audit+=Changed;
            Paint(1);
        }
        void Changed(string row){
            if(!row.Contains(",enter,"))return;
            Paint(run.Stage);Mask|=1<<(Stage-1);Entries++;
        }
        void Paint(int stage){
            Stage=stage;
            floor.SetTexture("_BaseMap",plates[stage-1]);
            rune.SetColor("_BaseColor",Accent(stage));
        }
        void OnDestroy(){if(run)run.Audit-=Changed;}
    }

    public sealed class HitTotals
    {
        public int Frame {get;private set;}=-1;
        public int Burn {get;private set;}
        public int Storm {get;private set;}
        public int Blast {get;private set;}
        public int Hits {get;private set;}
        public void Reset(){Frame=-1;Burn=Storm=Blast=Hits=0;}
        public void Add(int frame,string kind,int applied){
            if(frame!=Frame){Reset();Frame=frame;}
            if(kind=="Burn")Burn+=applied;
            else if(kind=="Storm")Storm+=applied;
            else if(kind=="Blast")Blast+=applied;
            else return;
            Hits++;
        }
        public string Label(){
            var s="";
            if(Burn>0)s="Burn "+Burn;
            if(Storm>0)s+=(s==""?"":"   ·   ")+"Storm "+Storm;
            if(Blast>0)s+=(s==""?"":"   ·   ")+"Blast "+Blast;
            return s;
        }
    }
}
