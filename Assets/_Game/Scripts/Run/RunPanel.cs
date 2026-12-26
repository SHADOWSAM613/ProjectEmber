using UnityEngine;
namespace Ember
{
    public sealed class RunPanel:MonoBehaviour
    {
        public RunDirector run;
        internal ImpactRig impact;
        internal int reviewPage=-1;
        RelicDisplay display;
        readonly string[] notes=new string[12];
        int noteRoom=-1,noteHp;
        string Note(Relic key){
            if(noteRoom!=run.room.RunId||noteHp!=run.room.HP.Max){
                System.Array.Clear(notes,0,notes.Length);noteRoom=run.room.RunId;noteHp=run.room.HP.Max;
            }
            return notes[(int)key]??(notes[(int)key]=RelicArt.Preview(key,run.Build,noteHp));
        }
        public int StatusFrame {get;private set;}=-1;
        public int BoltShown {get;private set;}=-1;
        public int ShadeShown {get;private set;}=-1;
        public int FuryShown {get;private set;}=-1;
        public int SealFrames25,Combined25,Faults25,PinFrames25,ResultFrames25;
        public float LastShare25;
        public int ResultAttempt25 {get;private set;}
        void Row(float x,float y,float width,bool battle=false){
            int count=run.Build.Owned.Count;
            float cell=Mathf.Min(150,width/Mathf.Max(1,count));
            for(int j=0;j<count;j++){
                var k=run.Build.Owned[j];float left=x+cell*j;
                display.Icon(k,new Rect(left,y,27,27),false);
                int state=-1;
                if(battle){
                    if(k==Relic.Bolt){
                        state=BoltShown=RelicStatus.Bolt(run.Build);
                        float life25=run.Stagecraft.Life;
                        if(life25>0){
                            var tile=EmberLayout.Pin(left,y);
                            Band(tile,Dark(.92f));
                            int tenths=Mathf.CeilToInt(life25*10);
                            Text(new Rect(left,tile.y,125,26),$"留钉  {tenths/10}.{tenths%10} 秒",center,state==2?Gold:Ice);
                            Band(new Rect(left+5,tile.y+27,115*Mathf.Clamp01(life25/4),3),state==2?Gold:Ice);
                            if(Event.current.type==EventType.Repaint)PinFrames25++;
                        }
                    }
                    if(k==Relic.Shade)state=ShadeShown=RelicStatus.Shade(run.Build);
                    if(k==Relic.Fury)state=FuryShown=RelicStatus.Fury(run.Build,run.room.HP.Current,run.room.HP.Max);
                }
                bool lit=state==(k==Relic.Bolt?2:1);
                string text=state<0?run.library[(int)k].title:RelicStatus.Label(k,state);
                var ink=lit?Ice:Pale;
                Text(new Rect(left+34,y+1,cell-37,28),text,normal,ink);
                if(state>=0){
                    int parts=k==Relic.Bolt?3:1;
                    float step=(cell-40)/parts;
                    for(int part=0;part<parts;part++)
                        Band(new Rect(left+34+part*step,y+25,step-3,3),lit||part<state?Ice:new Color(.32f,.36f,.41f));
                }
            }
        }
        GUIStyle normal,bold,title,center;
        static readonly Color Gold=new Color(1,.73f,.34f),Pale=new Color(.93f,.93f,.91f),Muted=new Color(.82f,.87f,.92f);
        static Color Dark(float a)=>new Color(.045f,.058f,.085f,a);
        static void Band(Rect rect,Color tint){GUI.color=tint;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;}
        static GUIStyle Style(int size,bool strong=false,bool middle=false)=>new GUIStyle(GUI.skin.label){
            fontSize=size,fontStyle=strong?FontStyle.Bold:FontStyle.Normal,wordWrap=true,
            alignment=middle?TextAnchor.MiddleCenter:TextAnchor.UpperLeft
        };
        static void Text(Rect r,string s,GUIStyle style,Color color){
            style.normal.textColor=color;ZhUI.Draw(r,s,style);
        }
        int previewStage;
        string preview;
        void Progress(float x,float y,int count,bool door){
            float left=x-count*72;
            for(int i=1;i<=count;i++){
                float at=left+(i-1)*144;
                bool here=i==run.Stage, next=door&&i==run.Stage+1;
                Color c=CourtView.Accent(i);
                Band(new Rect(at,y,136,50),here||next?new Color(.16f,.185f,.23f):new Color(.07f,.08f,.105f));
                Band(new Rect(at,y,136,3),i<=run.Stage||next?c:new Color(.26f,.275f,.3f));
                var label=(next?"→ ":here?"· ":"")+CourtView.Title(i);
                Text(new Rect(at,y+7,136,39),label,center,here||next?c:Muted);
            }
        }
        static readonly Color Ice=new Color(.39f,.94f,.95f);
        void RollHUD(PlayerDodge dodge,BattleRecord record){
            Color ink=dodge.IsInvulnerable?Ice:dodge.CanStart?Pale:Muted;
            Text(new Rect(39,97,166,28),BattleRecord.Status(dodge),normal,ink);
            if(Time.unscaledTime<record.FlashUntil)
                Text(new Rect(205,96,86,28),record.Blocked?"已闪过":"受击",center,
                    record.Blocked?Ice:new Color(1,.53f,.4f));
            Band(new Rect(40,132,248,4),new Color(.18f,.21f,.26f));
            float fill=dodge.CanStart?1:Mathf.Clamp01(1-dodge.CooldownRemaining/Mathf.Max(.001f,dodge.Cooldown));
            if(fill>0)Band(new Rect(40,132,248*fill,4),dodge.CanStart?Ice:Muted);
        }
        void Summary(float x,float y){
            var b=run.Record;
            float total=b.Light+b.Heavy+b.Effects;
            float ratio=EmberLayout.Share(b.Effects,total);
            if(Event.current.type==EventType.Repaint){
                LastShare25=ratio;
                if(run.Mode==RunMode.Won||run.Mode==RunMode.Lost){ResultAttempt25=run.Attempt;ResultFrames25++;}
            }
            Band(new Rect(x-465,y+190,930,83),Dark(.94f));
            Band(new Rect(x-453,y+194,906,4),new Color(.21f,.24f,.31f));
            if(total>0){
                float lightWidth=906*EmberLayout.Share(b.Light,total);
                float fxWidth=906*ratio;
                Band(new Rect(x-453,y+194,lightWidth,4),Pale);
                Band(new Rect(x-453+lightWidth,y+194,Mathf.Max(0,906-lightWidth-fxWidth),4),Gold);
                Band(new Rect(x+453-fxWidth,y+194,fxWidth,4),Ice);
            }
            string source=b.Hits==0?"":(run.Mode==RunMode.Lost?"      最后一击":"      最后受击")+" · "+b.Source;
            Text(new Rect(x-455,y+198,910,33),$"伤害    轻击 {b.Light}     /     重击 {b.Heavy}     /     遗物 {b.Effects}   ({ratio*100:F1}%)",center,Pale);
            Text(new Rect(x-455,y+231,910,33),$"闪过 {b.Avoided} 次      受击 {b.Hits} 次      受击伤害 {b.Taken}"+source,center,Ice);
        }
        readonly string[] detailLines=new string[12];
        RelicReport detailOwner;
        int detailCount=-1,detailLife=-1,detailDamage=-1,detailHealing=-1;
        void Inspect(float x,float y){
            int n=run.Build.Owned.Count;
            var report=run.Benefits;
            if(detailOwner!=report || n!=detailCount || run.room.HP.Current!=detailLife ||
                report.Total!=detailDamage || report.Healing!=detailHealing){
                detailOwner=report;detailCount=n;detailLife=run.room.HP.Current;
                detailDamage=report.Total;detailHealing=report.Healing;
                foreach(var key in run.Build.Owned)detailLines[(int)key]=report.Detail(key,run);
            }
            Text(new Rect(x-460,y-300,920,58),$"已获遗物  ·  {n} 件",title,Pale);
            for(int i=0;i<n;i++){
                var id=run.Build.Owned[i];
                var item=run.library[(int)id];
                var ink=RelicArt.Tint(id);
                float top=y-225+(5-n)*45+i*90;
                Band(new Rect(x-445,top,890,82),new Color(.09f,.12f,.17f,.98f));
                Band(new Rect(x-445,top,4,82),ink);
                display.Icon(id,new Rect(x-418,top+15,52,52),false);
                Text(new Rect(x-339,top+11,190,30),$"第 {i+1} 房",normal,Muted);
                Text(new Rect(x-339,top+39,190,34),item.title,bold,ink);
                Text(new Rect(x-160,top+6,584,34),item.description.Replace("\n",""),center,Pale);
                Text(new Rect(x-160,top+41,584,32),detailLines[(int)id],center,ink);
            }
            Text(new Rect(x-445,y+238,890,44),"Tab  /  Esc    继续",center,Gold);
        }
        void OnGUI()
        {
            if(!run||run.Build==null)return;
            if(!display)display=GetComponent<RelicDisplay>();
            if(normal==null){normal=Style(18);bold=Style(21,true);title=Style(37,true,true);center=Style(18,false,true);}
            var old=GUI.matrix;var tint=GUI.color;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale,x=w/2,y=h/2;
            var r=run.room;
            if(Event.current.type==EventType.Repaint){
                StatusFrame=Time.frameCount;
                BoltShown=ShadeShown=FuryShown=-1;
            }
            if(run.Mode==RunMode.Battle && reviewPage<0){
                Band(new Rect(22,20,285,128),Dark(.91f));
                Text(new Rect(39,27,250,32),$"生命   {r.HP.Current} / {r.HP.Max}",bold,Pale);
                Band(new Rect(40,58,248,5),new Color(.24f,.22f,.23f));
                Band(new Rect(40,58,248f*r.HP.Current/r.HP.Max,5),Gold);
                float cd=r.player.Combat.HeavyRemaining;
                string readiness=cd>0?$"重击冷却 {cd:F1} 秒":"重击就绪";
                if(r.player.Combat.IsAttacking)readiness+="   "+ZhUI.Attack(r.player.Combat.AttackId);
                Text(new Rect(39,69,252,30),readiness,normal,Gold);
                RollHUD(r.player.Dodge,run.Record);
                var act=run.Stagecraft;
                Band(new Rect(22,151,285,65),Dark(.9f));
                string cue=act.Pledged>0?"已押 "+act.Pledged+" 票 · 下一刀":act.Tickets==0?"剑击命中攒票":"F  全押下一刀";
                Text(new Rect(38,154,257,29),$"戏票  {act.Tickets}/3    {cue}",normal,act.Pledged>0?Gold:Ice);
                int chips=act.Pledged>0?act.Pledged:act.Tickets;
                string rule=chips==0?"每票 +8 伤害  /  +0.5 米":$"+{chips*8} 伤害   +{chips*.5f:0.0} 米   挥空也扣";
                Text(new Rect(38,181,257,29),rule,normal,Pale);
                Band(new Rect(w-316,20,294,85),Dark(.91f));
                Text(new Rect(w-300,25,275,30),run.InFinal?"终战 · 熔炉":$"房间 {run.Stage} / 5   ·   {CourtView.Title(run.Stage)}",bold,Pale);
                for(int i=1;i<=run.stages.Length;i++){
                    float wide=262f/run.stages.Length;
                    Band(new Rect(w-300+(i-1)*wide,57,wide-5,4),i<=run.Stage?CourtView.Accent(i):new Color(.24f,.25f,.3f));
                }
                Text(new Rect(w-300,66,275,32),$"波次   {r.WaveIndex}/{r.definition.waves.Length}      剩余敌人   {r.AliveCount}",normal,Muted);
                if(!run.InFinal)ZhUI.Enemies(r,w,h);
                bool seal25=false;
                var sealBox=EmberLayout.Seal(x);
                if(run.InFinal && r.Enemies.Count>0){
                    var boss=r.Enemies[0];
                    if(boss && boss.life.IsAlive){
                        Band(new Rect(x-212,3,424,44),Dark(.94f));
                        string phase=boss.Enraged?"二阶段":"一阶段";
                        string action=boss.State==BrainState.Windup?ZhUI.Move(boss.Skill.type):"";
                        Text(new Rect(x-208,4,416,31),$"灰烬摄政王   ·   {phase}    {boss.life.Current}/{boss.life.Max}    {action}",center,Pale);
                        Band(new Rect(x-198,36,396,7),new Color(.25f,.18f,.18f));
                        Band(new Rect(x-198,36,396f*boss.life.Current/boss.life.Max,7),boss.Enraged?new Color(1,.25f,.1f):Gold);
                        if(boss.SealBeat>0 && boss.State==BrainState.Windup){
                            bool first=boss.SealBeat==1;
                            seal25=true;
                            if(Event.current.type==EventType.Repaint)SealFrames25++;
                            Band(sealBox,Dark(.94f));
                            Text(new Rect(x-141,49,282,27),first?"一印  ·  移动躲开":"二印  ·  躲开旧位",center,first?Gold:Pale);
                            Band(new Rect(x-140,77,137,3),first?Gold:Muted);
                            Band(new Rect(x+3,77,137,3),first?Muted:Gold);
                        }
                    }
                }
                Band(new Rect(22,h-55,w-44,36),Dark(.85f));
                
                float seconds=run.Seconds;
                Text(new Rect(w-307,h-51,135,30),$"用时 {(int)seconds/60:00}:{(int)seconds%60:00}",normal,Muted);
                if(run.Build.Owned.Count>0)Row(38,h-51,w-365,true);
                else Text(new Rect(38,h-51,w-365,32),"WASD  移动       左键轻击       右键重击       空格翻滚",normal,Pale);
                Text(new Rect(w-154,h-51,130,30),"Esc  暂停",normal,Muted);
                if(Time.unscaledTime<run.PulseUntil&&!string.IsNullOrEmpty(run.Pulse)){
                    var area25=EmberLayout.Pulse(x,h,run.InFinal);
                    if(run.InFinal){
                        Band(new Rect(x-166,area25.y+3,332,32),Dark(.88f));
                        if(Event.current.type==EventType.Repaint){
                            if(seal25)Combined25++;
                            if(EmberLayout.Conflict(area25,sealBox,h))Faults25++;
                        }
                    }
                    Text(area25,ZhUI.Effect(run.Pulse),center,Gold);
                }
            }else{
                // A lethal heavy may clear the room on the same simulation slice.
                // Ease only the backdrop, without delaying loot, controls or run state.
                float alpha=.88f;
                if(impact && (run.Mode==RunMode.Pick||run.Mode==RunMode.Won))
                    alpha=Mathf.SmoothStep(.23f,.88f,Mathf.Clamp01(impact.Age/.21f));
                Band(new Rect(0,0,w,h),Dark(alpha));
                if(run.Inspecting){
                    Inspect(x,y);
                    GUI.matrix=old;GUI.color=tint;
                    return;
                }
                if(run.CanInspect && reviewPage<0)
                    Text(new Rect(0,y-302,w,36),"Tab   已获遗物",center,Ice);
                Text(new Rect(0,y-251,w,40),$"灰烬行者     /     {(run.InFinal?"终战 · 熔炉":"第 "+run.Stage+" 房")}     /     已击败 {run.Kills} 名敌人",center,Gold);
                if(run.Mode==RunMode.Pick || reviewPage>=0){
                    Text(new Rect(0,y-215,w,58),"选择一件遗物",title,Pale);
                    for(int i=0;i<3;i++){
                        var d=run.library[reviewPage>=0?reviewPage*3+i:(int)run.Offers[i]];
                        float left=x-474+i*322;
                        Rect card=new Rect(left,y-135,304,288);
                        bool hover=card.Contains(Event.current.mousePosition);
                        Band(card,hover?new Color(.21f,.22f,.25f):new Color(.105f,.135f,.18f));
                        Color ink=RelicArt.Tint(d.id);
                        float top=card.y;
                        Band(new Rect(left,top,304,hover?5:3),ink);
                        Band(new Rect(left+20,top+23,66,66),new Color(ink.r,ink.g,ink.b,.11f));
                        display.Icon(d.id,new Rect(left+26,top+29,54,54),true);
                        Text(new Rect(left+101,top+23,172,25),$"0{i+1}",normal,ink);
                        Text(new Rect(left+100,top+51,190,36),d.title,bold,Pale);
                        Band(new Rect(left+20,top+106,264,1),new Color(.42f,.46f,.54f,.6f));
                        Text(new Rect(left+20,top+122,264,96),d.description,normal,Muted);
                        Band(new Rect(left+12,top+231,280,44),new Color(.03f,.04f,.07f,.67f));
                        Text(new Rect(left+20,top+241,266,29),Note(d.id),normal,ink);
                        if(reviewPage<0 && GUI.Button(card,GUIContent.none,GUIStyle.none)){run.Choose(i);break;}
                    }
                    Text(new Rect(0,y+163,w,40),"按 1 / 2 / 3 或点击卡片选择遗物",center,Muted);
                    if(reviewPage<0&&run.Mode==RunMode.Pick){
                        var button=new Rect(x-194,y+211,388,46);
                        bool ready=run.CanRefresh;
                        bool hot=ready&&button.Contains(Event.current.mousePosition);
                        Band(button,hot?new Color(.16f,.28f,.31f):Dark(.95f));
                        Band(new Rect(button.x,button.y,button.width,2),ready?Ice:Muted);
                        Text(button,ready?"F   刷新三件遗物   ·   每局 1 次":"遗物刷新   ·   已用",center,ready?Ice:Muted);
                        if(ready&&GUI.Button(button,GUIContent.none,GUIStyle.none))run.RefreshOffers();
                    }
                }else{
                    Progress(x,y-160,run.stages.Length,run.Mode==RunMode.Door);
                    if(run.Mode==RunMode.Door && run.Stage<run.stages.Length){
                        if(previewStage!=run.Stage){
                            previewStage=run.Stage;
                            preview=CourtView.Preview(run.stages[run.Stage],run.Stage+1);
                        }
                        Band(new Rect(x-465,y+200,930,52),Dark(.94f));
                        Text(new Rect(x-457,y+205,914,42),preview,center,CourtView.Accent(run.Stage+1));
                    }
                    string a,b;
                    switch(run.Mode){
                        case RunMode.Door:a="获得遗物 · "+run.library[(int)run.Build.Owned[run.Stage-1]].title;
                            b=run.Stage<5?"按 E 进入下一房间":run.stages.Length==6?"按 E 挑战灰烬摄政王（入场时最多恢复 40 点生命）":"按 E 完成五房试炼";break;
                        case RunMode.Paused:a="已暂停";b="Esc  继续游戏          R  重新开始";break;
                        case RunMode.Won:a=run.InFinal?"试炼胜利 · 摄政王已倒下":"五房试炼完成";b=$"R   新开一局        T   重试  #{run.Seed}";break;
                        default:a="试炼失败";b=$"R   新开一局        T   重试  #{run.Seed}";break;
                    }
                    int count=run.Build.Owned.Count;
                    if(count>0)Row(x-count*75,y+144,count*150);
                    Text(new Rect(0,y-82,w,60),a,title,Pale);
                    Text(new Rect(0,y-2,w,36),$"遗物 {run.Build.Owned.Count} 件      /      用时 {run.Seconds:F1} 秒      /      剩余生命 {r.HP.Current}",center,Muted);
                    Text(new Rect(0,y+62,w,45),b,center,Gold);
                    if(run.Mode!=RunMode.Door)Summary(x,y);
                }
            }
            GUI.matrix=old;GUI.color=tint;
        }
    }
}
