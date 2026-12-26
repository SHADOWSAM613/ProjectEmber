using UnityEngine;
using UnityEngine.InputSystem;
namespace Ember
{
    [DefaultExecutionOrder(-300)]
    public sealed class DemoShell:MonoBehaviour
    {
        public RunDirector run;
        public bool Title {get;private set;}=true;
        public int Sounds {get;private set;}
        RunPanel panel;
        public ImpactRig Rig {get;private set;}
        bool muted;
        bool auditSession=false;
        void OnApplicationFocus(bool focused){
            EmberLayout.Suspend(run,focused,Title,auditSession);
        }
        public int SelectedRoute {get;private set;}
        GUIStyle label;
        static readonly Color Gold=new Color(1,.66f,.27f);
        void Awake(){
            ZhUI.Warm();
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
            run.clock.manual=true;panel=GetComponent<RunPanel>();panel.enabled=false;
            Rig=gameObject.AddComponent<ImpactRig>();
            run.room.gameObject.AddComponent<ForgeView>().Bind(run.room);
            gameObject.AddComponent<OperaStage>().Bind(run);
            gameObject.AddComponent<StageCues>().Bind(run);
            Rig.Bind(run);panel.impact=Rig;
            Rig.Played+=Count;
            run.Audit+=OnEvent;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-emberAudit")>=0 &&
                !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("EMBER_AUDIT_DIR")))
            {
                auditSession=true;
                gameObject.AddComponent<Evidence.WindowsAudit>();
            }
#endif
        }
        void Count(){Sounds++;}
        void OnEvent(string row){
            if(row.Contains(",won,"))Rig.Cue("won");
            else if(row.Contains(",lost,"))Rig.Cue("lost");
            else if(row.Contains(",pick-"))Rig.Cue("choice");
            else if(row.Contains(",enter,")&&!Title)Rig.Cue("open");
        }
        void Update(){
            var k=Keyboard.current;if(k==null)return;
            if(k.mKey.wasPressedThisFrame){muted=!muted;Rig.SetMute(muted);if(!muted)Rig.Cue("choice");}
            if(Title){
                if(k.escapeKey.wasPressedThisFrame){Application.Quit();return;}
                if(k.f2Key.wasPressedThisFrame)run.Challenge=!run.Challenge;
                if(k.digit1Key.wasPressedThisFrame)SelectedRoute=0;
                else if(k.digit2Key.wasPressedThisFrame)SelectedRoute=1;
                else if(k.digit3Key.wasPressedThisFrame)SelectedRoute=2;
                else if(k.digit4Key.wasPressedThisFrame)SelectedRoute=3;
                if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){
                    if(SelectedRoute!=0)run.NewRun(TrialRoutes.Seed(SelectedRoute));
                    Title=false;panel.enabled=true;run.clock.manual=false;Rig.Cue("open");
                }
            }else if(run.Mode!=RunMode.Battle && k.qKey.wasPressedThisFrame)Application.Quit();
        }
        void RectFill(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        void Line(float y,int size,string text,Color c){
            label.fontSize=size;label.normal.textColor=c;
            ZhUI.Draw(new Rect(0,y,1280,size+20),text,label);
        }
        void Wings(){
            if(Event.current.type!=EventType.Repaint)return;
            var matrix=GUI.matrix;
            var brass=new Color(.91f,.62f,.29f,.82f);
            for(int side=0;side<2;side++){
                float anchor=side==0?96:1184;
                for(int j=0;j<9;j++){
                    float h=720-j*51;
                    float x=side==0?18*j:1262-18*j;
                    RectFill(new Rect(x,0,18,h),j%2==0?new Color(.24f,.067f,.109f):new Color(.31f,.084f,.118f));
                    RectFill(new Rect(x,h-4,18,3),brass);
                }
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(anchor,0,0),Quaternion.Euler(0,0,(side==0?1:-1)*1.8f*Mathf.Sin(Time.unscaledTime*1.2f)),Vector3.one);
                RectFill(new Rect(-1,0,2,167),brass);
                for(int j=-5;j<=5;j++){
                    float wide=37-j*j*.78f;
                    RectFill(new Rect(-wide,204+j*8,wide*2,8.1f),new Color(.88f,.20f+.015f*(5-Mathf.Abs(j)),.083f));
                    if(j%2==0)RectFill(new Rect(-wide,204+j*8,wide*2,1),brass);
                }
                RectFill(new Rect(-20,159,40,6),brass);RectFill(new Rect(-20,252,40,6),brass);
                RectFill(new Rect(-3,258,6,41),brass);
                for(int j=-2;j<=2;j++)RectFill(new Rect(4*j-1,296,2,26-Mathf.Abs(j)*3),brass);
                for(int j=-10;j<=10;j++){
                    float half=16-Mathf.Abs(j)*1.45f;
                    RectFill(new Rect(-half,207+j*2,2*half,2.1f),brass);
                }
                GUI.matrix=matrix;
            }
        }
        void OnGUI(){
            if(!Title && run.Mode==RunMode.Battle)return;
            if(label==null)label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};
            var old=GUI.matrix;var tint=GUI.color;
            float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*k)/2,(Screen.height-720*k)/2,0),Quaternion.identity,Vector3.one*k);
            if(Title){
                RectFill(new Rect(-4000,-4000,8000,8000),new Color(.035f,.047f,.083f,.95f));
                for(int i=0;i<78;i++){
                    float u=Mathf.Repeat(i*.618f+Time.unscaledTime*(.022f+.004f*(i%8)),1);
                    float x=i*377%1280+15*Mathf.Sin(6*u+i);
                    RectFill(new Rect(x,720*(1-u),2,2+i%5),new Color(1,.46f,.13f,.66f*(1-u)));
                }
                Wings();
                Line(61,28,"灰 烬 行 者   ·   影 戏 试 炼",Gold);
                Line(116,82,"PROJECT   EMBER",Color.white);
                RectFill(new Rect(538,238,204,2),Gold);
                Line(259,18,"按 1 / 2 / 3 / 4 选戏路   ·   箭头依次指前两房推荐遗物",Color.white);
                for(int slot=0;slot<4;slot++){
                    bool selected=SelectedRoute==slot;
                    float left=200+slot*222;
                    RectFill(new Rect(left,316,214,68),selected?new Color(.21f,.17f,.13f):new Color(.09f,.12f,.16f));
                    RectFill(new Rect(left,316,214,3),selected?Gold:new Color(.26f,.33f,.42f));
                    label.fontSize=21;label.normal.textColor=selected?Gold:Color.white;
                    ZhUI.Draw(new Rect(left,322,214,57),$"{slot+1}   {TrialRoutes.Name(slot)}",label);
                }
                Line(401,21,TrialRoutes.Hint(SelectedRoute),new Color(.62f,.93f,1f));
                Line(464,26,"按回车键开始试炼"+(SelectedRoute==0?"":"   #"+TrialRoutes.Seed(SelectedRoute)),Gold);
                Line(510,17,"F2   挑战："+(run.Challenge?"开   ·   敌人伤害 +25%   ·   侍徒左右进攻":"关   ·   按 F2 提高敌人伤害"),run.Challenge?Gold:Color.white);
                Line(555,18,"W A S D  移动       鼠标瞄准       左键轻击       右键重击       空格翻滚",Color.white);
                Line(628,16,"剑击命中攒票   ·   战斗按 F 全押下一刀   ·   每票 +8 伤害、+0.5 米，挥空也扣票",Gold);
                Line(596,18,"1 / 2 / 3  选择遗物       E  进入下一房间       Esc  暂停       R  结算后重开",Color.white);
            }
            Line(663,16,"M  音效："+(muted?"关":"开")+(Title?"       Esc  退出游戏":"       Q  退出游戏"),Gold);
            GUI.matrix=old;GUI.color=tint;
        }
        void OnDestroy(){
            if(run)run.Audit-=OnEvent;
            if(Rig)Rig.Played-=Count;
        }
    }
}
