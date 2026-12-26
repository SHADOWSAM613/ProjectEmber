using UnityEngine;
namespace Ember
{
    public static class ZhUI
    {
        static Font face;
        public static int Overflow {get;private set;}
        public static string Status {get;private set;}
        public static void Warm(){
            if(face)return;
            var chars=Resources.Load<TextAsset>("EmberZhChars").text.Trim();
            face=Resources.Load<Font>("EmberZh");
            if(!face)throw new System.InvalidOperationException("EmberZh.ttf missing");
            foreach(char ch in chars)if(!face.HasCharacter(ch))
                throw new System.InvalidOperationException("Missing glyph U+"+((int)ch).ToString("X4"));
            Status="ZH_OK font="+face.name+" glyphs="+chars.Length;
            Debug.Log(Status);
        }
        public static void Draw(Rect rect,string value,GUIStyle style){
            Warm();
            style.font=face;
            style.richText=false;
            int size=style.fontSize;
            style.wordWrap=rect.height>=90;
            style.clipping=TextClipping.Clip;
            var content=new GUIContent(value);
            while(style.CalcHeight(content,rect.width)>rect.height+.1f ||
                  (!style.wordWrap && style.CalcSize(content).x>rect.width+.1f)){
                if(style.fontSize<=12){
                    if(++Overflow==1)Debug.LogError("ZH_OVERFLOW "+value);
                    break;
                }
                style.fontSize--;
            }
            GUI.Label(rect,content,style);
            style.fontSize=size;
        }
        public static string Move(MoveType m){
            switch(m){
                case MoveType.Charge:return "冲锋";
                case MoveType.Slash:return "横扫";
                case MoveType.Shot:return "射击";
                case MoveType.Slam:return "震地";
                case MoveType.Eruption:return "地火";
                default:return "攻击";
            }
        }
        public static string Attack(string id){
            switch(id){
                case "None":return "待机";
                case "Light1":return "轻击一段";
                case "Light2":return "轻击二段";
                case "Light3":return "轻击三段";
                case "Heavy":return "重击";
                case "DebugH":return "测试伤害";
                default:return "受击";
            }
        }
        public static string Phase(CombatPhase p){
            switch(p){
                case CombatPhase.Windup:return "起手";
                case CombatPhase.Active:return "攻击中";
                case CombatPhase.Recovery:return "收招";
                default:return "就绪";
            }
        }
        public static string Effect(string pulse)=>pulse.Replace("Burn","留影").Replace("Storm","提线").Replace("Blast","双生");
        public static string Name(Species s){
            switch(s){
                case Species.Acolyte:return "灰烬侍徒";
                case Species.Archer:return "弓手";
                case Species.Guardian:return "重甲守卫";
                case Species.Regent:return "灰烬摄政王";
                default:return "敌人";
            }
        }
        static GUIStyle tag;
        static readonly Rect[] placed=new Rect[16];
        public static void Enemies(RoomController room,float w,float h){
            var cam=Camera.main;if(!cam)return;
            if(tag==null)tag=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=14,padding=new RectOffset()};
            tag.normal.textColor=Color.white;
            int count=0;
            Rect pin25=default;
            bool live25=room.Run!=null && room.Run.Build!=null;
            bool pulse25=live25 && Time.unscaledTime<room.Run.PulseUntil && !string.IsNullOrEmpty(room.Run.Pulse);
            if(live25 && room.Run.Stagecraft.Life>0){
                var owned25=room.Run.Build.Owned;
                float width25=Mathf.Min(150,(w-365)/Mathf.Max(1,owned25.Count));
                for(int k25=0;k25<owned25.Count;k25++)
                    if(owned25[k25]==Relic.Bolt)pin25=EmberLayout.Pin(38+k25*width25,h-51);
            }
            var tint=GUI.color;
            foreach(var enemy in room.Enemies){
                if(!enemy||!enemy.life.IsAlive||count>=placed.Length)continue;
                var p=cam.WorldToViewportPoint(enemy.Position+Vector3.up*enemy.body.height);
                if(p.z<=0||p.x<0||p.x>1||p.y<0||p.y>1)continue;
                var r=new Rect(Mathf.Clamp(p.x*w-55,8,w-118),(1-p.y)*h-38,110,26);
                if(pin25.width>0&&r.Overlaps(pin25))r.y=pin25.yMin-r.height-3;
                if(pulse25&&r.Overlaps(EmberLayout.Pulse(w/2,h,false)))r.y=111;
                bool blocked=false;
                for(int i=0;i<count;i++)if(r.Overlaps(placed[i])){blocked=true;break;}
                bool side=r.x<310 || r.xMax>w-320;
                bool center=r.x<w/2+66 && r.xMax>w/2-66;
                if((r.x<310 && r.y<220)||blocked||r.y<(side||center?111:6)||r.yMax>h-60)continue;
                placed[count++]=r;
                GUI.color=new Color(.04f,.05f,.09f,.82f);GUI.DrawTexture(r,Texture2D.whiteTexture);
                GUI.color=new Color(1,.42f,.18f);GUI.DrawTexture(new Rect(r.x,r.yMax-3,r.width*enemy.life.Current/enemy.life.Max,3),Texture2D.whiteTexture);
                GUI.color=Color.white;
                Draw(new Rect(r.x,r.y,r.width,22),Name(enemy.data.kind)+"  "+enemy.life.Current,tag);
            }
            GUI.color=tint;
        }
    }
}
