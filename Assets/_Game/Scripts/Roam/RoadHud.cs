using UnityEngine;
namespace Ember.Roam {
 public sealed partial class NightRoad {
  static readonly string[] Names={"穿影刀","疾风双刃","铁锋","断岳锤","牵魂镰","千机弩"};
  static readonly string[] Units={"刀客","弓手","冲锋卫","重甲卫","印客","影徒","三箭客","戏王"};
  static readonly Color Milk=new Color(1,.94f,.81f),Teal=new Color(.35f,1,.88f),Amber=new Color(1,.69f,.3f),Dark=new Color(.025f,.03f,.08f,.89f),Rose=new Color(1,.35f,.28f);
  GUIStyle label;
  float scale;
  int overflow;
  void Box(float x,float y,float w,float h,Color col){
   GUI.color=col;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
  }
  void Text(float x,float y,float w,string s,Color c,int size=16,bool center=false){
   label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;label.normal.textColor=c;
   label.fontSize=size;
   var content=new GUIContent(s);
   while(label.fontSize>11&&label.CalcSize(content).x>w)label.fontSize--;
   if(label.CalcSize(content).x>w)overflow++;
   GUI.Label(new Rect(x,y,w,size+10),content,label);
  }
  void Cut31(float x,float y,float w,float h,float angle,Color col){
   var old=GUI.matrix;
   GUIUtility.RotateAroundPivot(angle,new Vector2(x,y));
   Box(x,y,w,h,col);GUI.matrix=old;
  }
  static readonly Color lacquer=new Color(.89f,.075f,.12f),paper=new Color(1,.925f,.78f);
  void Front31(){
   Box(-4000,-4000,10000,10000,Color.black);
   GUI.color=Color.white;
   GUI.DrawTexture(new Rect(0,0,1280,720),opera,ScaleMode.ScaleAndCrop);
   Cut31(45,69,304,29,-3,lacquer);
   Text(62,61,280,"PROJECT   EMBER      /      34A",Color.white,17);
   Text(51,103,514,"灰烬行者",Color.black,86);
   Text(45,96,516,"灰烬行者",paper,86);
   Text(55,211,480,"百 兵 谱    /    六 武 三 槽",Teal,23);
   Cut31(45,305,418,64,-2,lacquer);
   Cut31(33,311,9,60,-2,paper);
   Text(65,311,384,"回车     开始",Color.white,32);
   Cut31(52,384,360,45,-2,paper);
   Text(69,384,327,"Shift + 回车     试炼",Color.black,23);
   Text(58,456,465,"起点右侧按 G 开兵匣    →    击败戏王",Milk,18);
   Text(58,497,460,"鼠标滚动   三武     Shift + 滚动   留影",Teal,17);
   Text(58,534,460,"试炼    重甲卫出手时攻身后   ·   影徒可攻翻滚位",Milk,15);
   Text(58,624,464,"M  音效 "+(mute?"关":"开")+"        Q  退出",paper,16);
  }
  void Chart(){
   Cut31(987,20,275,195,-1,paper);Box(992,16,272,192,Dark);
   const float mx=1037,my=122,u=2.3f;
   for(int i=0;i<a.places.Count;i++){
    V q=a.places[i];float w=a.sizes[i*2],h=a.sizes[i*2+1];
    Box(mx+(q.x-w)*u,my-(q.z+h)*u,w*2*u,h*2*u,Mathf.Abs(q.z)>20?new Color(.6f,.32f,.48f):new Color(.28f,.35f,.47f));
   }
   for(int i=0;i<2;i++)if(a.cache[i]==0)Box(mx+31*u-4,my-(i==0?14:-14)*u-4,8,8,Amber);
   for(int n=0;n<a.boxes.Length;n++)if((a.opened&(1<<n))==0)Box(mx+a.boxes[n].x*u-3,my-a.boxes[n].z*u-3,6,6,Milk);
   Box(mx+74*u-4,my-4,8,8,a.bossDead?Teal:Rose);
   if(!a.hasSeal)Box(mx+23*u-5,my-a.sign*a.bridge*u-5,10,10,Rose);
   Box(mx+a.pos.x*u-4,my-a.pos.z*u-4,8,8,Teal);
   Text(998,17,260,a.hasSeal?"回身印已得   →   戏王":"双卫 · "+(a.sign>0?"上":"下")+"路    →    戏王",Milk,14,true);
  }
  readonly Labels32 labels=new Labels32();
  static float Height32(int k)=>k==7?3.12f:k==3?2.12f:k==5?1.43f:1.61f;
  void OnGUI(){
   if(Event.current.type!=EventType.Repaint||a==null)return;
   if(label==null)label=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(),wordWrap=false,richText=false};
   var old=GUI.matrix;scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
   float ox=(Screen.width/scale-1280)*.5f,oy=(Screen.height/scale-720)*.5f;
   GUI.matrix=Matrix4x4.TRS(new Vector3(ox*scale,oy*scale,0),Quaternion.identity,Vector3.one*scale);
   if(a.flash>0)Box(-ox,-oy,1280+ox*2,720+oy*2,new Color(.35f,.95f,1,a.flash*1.2f));
   if(title){Front31();GUI.matrix=old;return;}
   if(pause||a.won||a.lost){
    Box(-ox,-oy,1280+ox*2,720+oy*2,new Color(.02f,.03f,.08f,.69f));
    Cut31(244,110,780,525,-1,lacquer);Box(262,103,756,515,Dark);Cut31(262,103,756,7,-1,paper);
    Text(280,141,720,"PROJECT  EMBER     /     34A",Amber,17,true);
    Text(280,186,720,title?"灰烬行者   ·   旧武留影":pause?"已暂停":a.won?"戏王已倒下   ·   通关":"试炼失败",Milk,37,true);
    {
     Text(280,290,720,"武阶 "+a.Level+"     击败 "+a.kills+"     伤害 "+a.damage+"     受伤 "+a.received+"     用时 "+(int)a.time+" 秒",Teal,19,true);
     Text(280,380,720,pause?"Esc 继续战斗":"穿影斩命中 "+a.executed+"     留影 "+a.echoes,Milk,22,true);
     Text(280,424,720,"旧武留影   "+a.used+" 回      伤害 "+a.relayDamage+"      回血 "+a.relayHeal,Teal,16,true);
     Text(280,470,720,"R 新局      T 重试同一路",Amber,18,true);
    }
    Text(280,561,720,"M 音效 "+(mute?"关":"开")+"       Q 退出",Milk,14,true);
   }else{
    labels.Begin();
    if(a.weapon==5||a.charge>0)labels.Reserve(12,288,278,42);
    labels.Reserve(0,0,304,180);
    if(a.hasSeal||a.awakened||a.pos.z*a.sign>10&&a.pos.x<34)labels.Reserve(10,180,285,40);
    if(a.OnStage||a.tickets>0)labels.Reserve(10,220,285,68);
    labels.Reserve(980,0,300,216);
    if(!a.bossDead&&(a.king.p-a.pos).Len<11)labels.Reserve(400,0,480,74);
    if(notice>0||a.Nearby>=0)labels.Reserve(415,600,450,48);
    float unit=Screen.height/(2*eye.orthographicSize*scale);
    var heroPoint=eye.WorldToScreenPoint(Ink.At(a.pos));
    labels.Reserve(heroPoint.x/scale-ox-32,(Screen.height-heroPoint.y)/scale-oy-unit*2.35f,64,unit*2.4f);
    foreach(var f in a.mobs){
     if(f.hp<=0||f.guard!=0&&!a.awakened||(f.p-a.pos).Len>18)continue;
     var q=eye.WorldToScreenPoint(Ink.At(f.p));
     float x=q.x/scale-ox,y=(Screen.height-q.y)/scale-oy,h=unit*Height32(f.type);
     labels.Reserve(x-23,y-h,46,h);
    }
    for(int pass=0;pass<2;pass++)foreach(var f in a.mobs){
     if(f.hp<=0||f.guard!=0&&!a.awakened||(f.p-a.pos).Len>18||f.type==7)continue;
     bool named=f.wind>0||f.guard>0;
     if(named!=(pass==0))continue;
     var q=eye.WorldToScreenPoint(Ink.At(f.p));
     float x=q.x/scale-ox,y=(Screen.height-q.y)/scale-oy;
     if(y<0||y>710||x<15||x>1265)continue;
     float w=named?100:60,h=named?28:7;
     if(!labels.Put(x,y-unit*Height32(f.type)-6,w,h,out float l,out float b)){if(named)skipName++;else skipBar++;continue;}
     Box(l,b,w,h,Dark);
     if(named){
      string tag=a.Armored(f)?"重甲 · 攻身后":a.hunt&&f.type==5&&f.guard==0?"影徒 · 移位":(f.guard>0?"双卫 · ":"")+Units[f.type];
      Text(l,b,w,tag,a.Armored(f)?Teal:Amber,12,true);
     }
     Box(l+2,b+h-5,(w-4)*f.hp/f.max,3,Rose);
    }
    foreach(var f in a.fx)if(f.kind==4){
     var q=eye.WorldToScreenPoint(Ink.At(f.p));
     float x=q.x/scale-ox,y=(Screen.height-q.y)/scale-oy-unit*(1.86f+(.38f-f.life)*1.45f);
     int pt=f.amount>=85?22:16;
     if(!labels.Put(x,y,54,pt+12,out float l,out float b)){skipDamage++;continue;}
     Text(l+1,b+2,54,f.amount.ToString(),Color.black,pt,true);
     Text(l,b,54,f.amount.ToString(),f.amount>=85?Amber:Milk,pt,true);
    }
    if(auto){hudTicks++;hudShown+=labels.placed;hudHidden+=labels.skipped;}
    Cut31(11,20,288,165,-2,lacquer);Box(16,16,273,159,Dark);Cut31(20,19,263,34,-1,lacquer);
    Text(31,24,241,"生命  "+a.hp+" / "+a.max+"      武阶 "+a.Level+"   "+(a.rank<4?a.xp+"/"+a.xpNeed[a.rank]:"最高"),Milk,17);
    Box(31,58,239,6,new Color(.25f,.22f,.25f));Box(31,58,239f*a.hp/a.max,6,Amber);
    Text(31,72,246,Names[a.weapon]+"    重击 "+(a.cool<=0?"就绪":a.cool.ToString("0.0")+" 秒"),Teal,17);
    Text(31,105,246,"戏票 "+a.tickets+"/3    已押 "+a.held+"    攻击 "+a.Power+"%",Milk,15);
    Text(31,135,246,(a.Has(1)?"留影纸   ":"")+(a.Has(2)?"汲血杯":"")+"    击败 "+a.kills,Amber,14);
    Chart();
    if(!a.bossDead&&(a.king.p-a.pos).Len<11){
     Box(408,16,464,53,Dark);
     Text(416,20,448,"戏王   ·   "+(a.king.hp<320?"2 阶":"1 阶")+"      "+a.king.hp+" / "+a.king.max,Milk,17,true);
     Box(424,55,432,6,new Color(.26f,.16f,.2f));
     Box(424,55,432f*a.king.hp/a.king.max,6,Rose);
    }
    if(a.hasSeal||a.awakened||a.pos.z*a.sign>10&&a.pos.x<34){
     Box(16,181,273,36,Dark);
     string hint=a.awakened?"双卫   "+a.down+"/2   击败两人得回身印":(a.sign>0?"上":"下")+"路再进   ·   双卫";
     if(a.hasSeal)hint=a.returnCd>0?"回身印   "+a.returnCd.ToString("0.0")+" 秒":a.CanRecall?"E  回身斩    "+a.markLeft.ToString("0.0")+" 秒":a.markLeft>0?"回身印   近印再按 E":"翻滚后按 E 回身斩";
     Text(31,185,245,hint,a.CanRecall?Teal:Amber,15);
    }
    if(a.OnStage){
     Box(16,222,273,61,Dark);
     Text(30,225,245,Names[a.oldWeapon]+"  ·  "+a.relayLife.ToString("0.0")+" 秒",Amber,15);
     Text(30,249,245,a.oldWeapon==0?"轻击   旧位穿身斩":a.oldWeapon==1?"轻击   旧位回斩":a.oldWeapon==3?"轻击   旧位震退":a.oldWeapon==4?"轻击   旧位牵引":a.oldWeapon==5?"轻击   旧位三箭":"轻击   旧位同路穿敌",Teal,14);
    }else if(a.tickets>0){
     Box(16,222,273,34,Dark);Text(30,225,245,"Shift + 滚动   一票留旧武",Milk,14);
    }
    if(a.weapon==5||a.charge>0){
     Box(16,290,273,35,Dark);
     Text(29,293,249,a.weapon==5?"弩箭 "+a.ammo+"/5    "+(a.ammo==0?"翻滚装填":a.bolts==3?"下发穿透":"蓄势 "+a.bolts+"/3"):"蓄力 "+(int)(100*a.charge/.65f)+"%",Amber,16);
    }
    if(a.Nearby>=0){Box(420,606,440,38,Dark);Text(423,610,434,"G  打开兵匣    ·    可保留武阶与遗物",Amber,17,true);}
    else if(notice>0){Box(420,606,440,38,Dark);Text(423,610,434,message,Amber,17,true);}
    for(int j=0;j<3;j++){
     float x=27+j*151,y=j==a.Slot?651:660;
     Cut31(x,y,144,46,-2,j==a.Slot?lacquer:Dark);
     Text(x+7,y+5,130,(input.equip==j+1?"→ ":"")+(j+1)+"  "+Names[a.AtSlot(j)],j==a.Slot?Color.white:paper,17,true);
    }
    Cut31(491,663,761,39,-.4f,Dark);
    Text(496,665,750,"鼠标滚动 三武    Shift + 滚动 留影    左键连击    右键重击    空格翻滚    F 押票    Esc 暂停",Milk,15,true);
   }
   if(box33>=0)Panel33();
   GUI.matrix=old;
  }
 }
}
