using System;
using System.Collections.Generic;
namespace Ember.Roam {
 public struct V {
  public float x,z;
  public V(float x,float z){this.x=x;this.z=z;}
  public float Len=> (float)Math.Sqrt(x*x+z*z);
  public V Unit=>Len<.0001f?new V():this*(1/Len);
  public V Side=>new V(-z,x);
  public static V operator +(V a,V b)=>new V(a.x+b.x,a.z+b.z);
  public static V operator -(V a,V b)=>new V(a.x-b.x,a.z-b.z);
  public static V operator *(V a,float b)=>new V(a.x*b,a.z*b);
  public float Dot(V b)=>x*b.x+z*b.z;
 }
 public struct Order {
  public V move,aim;
  public int equip;
  public bool hold33,light,heavy,roll,pledge,recall,place;
 }
 public class Foe {
  public int type,hp,max,id,turn;
  public V p,home,dir,mark;
  public float rest,wind,duration,flash;
  public bool active;public int guard;
 }
 public struct Pulse {
  public V p,d;
  public int kind,amount;
  public float life,total,length;
 }
 public partial class Road {
  public bool hunt;
  public int blocks,leaps;
  public bool Armored(Foe f)=>hunt&&f.type==3&&f.guard==0&&f.wind>0;
  V Target(Foe f){
   if(!hunt||f.type!=5||f.guard!=0||roll<=0)return pos;
   V p=pos;
   for(float t=roll;t>0;t-=Dt)p=Walk(p,dash*(Dt*16));
   if((p-f.p).Len>Range[5]||!Sight(f.p,p)||(p-pos).Len<.5f)return pos;
   leaps++;Event("readRoll");return p;
  }
  public const float Dt=1f/60;
  public readonly List<Foe> mobs=new List<Foe>();
  public readonly List<Pulse> fx=new List<Pulse>();
  public readonly List<V> places=new List<V>();
  public readonly List<float> sizes=new List<float>();
  public Foe king;
  public int seed,sign,hp=120,max=120,weapon,rank,xp,tickets,held,combo,style,age,kills,swaps,spent,echoes,damage,received,knocks,cutCount,executed,attackMask,threatMask,route,visits;
  public bool won,lost,bossDead,hit,charged;
  public float time,cool,rollCd,roll,immune,lockTime,wind,full,chain,stop,shake,flash,travel;
  public V pos,face=new V(1,0),dash,origin;
  public Action<string> log;
  public int[] cache=new int[2];
  public int[] xpNeed={3,5,7,9};
  public int Level=>1+rank;
  public int Power=>100+rank*20+(Has(1)?12:0);
  public bool Has(int k)=>cache[0]==k||cache[1]==k;
  public string Bank=>rank+"/"+xp+"/"+tickets+"/"+held+"/"+cache[0]+"/"+cache[1]+"/"+max+"/"+hp;
  public bool Busy=>lockTime>0||roll>0;
  public int pending=>cuts.Count;
  readonly List<Foe> cuts=new List<Foe>();
  float delay,delayedPower,echoTime;
  V echoAt,echoDir;
  int echoPower;
  public Road(int n){
   seed=n;sign=(n&1)==0?1:-1;
   Patch(0,0,4,4);Patch(7,0,6,2.6f);Patch(14,0,5,5);
   Patch(14,0,2.4f,14);Patch(31,0,2.6f,14);
   foreach(int s in new[]{1,-1}){
    Patch(14,14*s,5,5);Patch(22,14*s,9,2.5f);Patch(31,14*s,5,5);
   }
   Patch(31,0,5,5);Patch(39,0,7,2.7f);Patch(46,0,5,5);
   Patch(46,-7*sign,2,7);Patch(46,-14*sign,4,4);Patch(39,-14*sign,8,2);
   Patch(54,0,7,2.5f);Patch(64,0,9,8);Patch(74,0,4,2);
   Add(0,10,0);Add(1,15,2);Add(2,16,-2);
   Add(3,14,12);Add(1,17,15);Add(4,24,14);Add(6,30,12);Add(0,32,16);
   Add(2,13,-12);Add(5,16,-15);Add(0,22,-14);Add(3,29,-14);Add(5,32,-16);
   Add(4,31,2);Add(6,33,-2);Add(1,39,0);Add(5,45,1);Add(2,48,-2);
   Add(6,44,-14);Add(4,48,-13);Add(0,54,0);Add(7,66,0);king=mobs[mobs.Count-1];Annex();
  }
  void Patch(float x,float z,float w,float h){places.Add(new V(x,z));sizes.Add(w);sizes.Add(h);}
  void Add(int k,int x,int z){
   int h=new[]{46,48,62,94,50,58,78,640}[k];
   var p=new V(x,z*sign);mobs.Add(new Foe{type=k,p=p,home=p,id=mobs.Count,hp=h,max=h,rest=.23f+(mobs.Count%3)*.12f});
  }
  public bool Ground(V v,float margin=.32f){
   for(int i=0;i<places.Count;i++){
    V b=v-places[i];
    if(Math.Abs(b.x)<=sizes[2*i]-margin && Math.Abs(b.z)<=sizes[2*i+1]-margin)return true;
   }return false;
  }
  public V Walk(V p,V d,bool slide=true){
   int n=1+(int)(d.Len/.12f);d=d*(1f/n);
   for(int i=0;i<n;i++){
    if(Ground(p+d))p+=d;
    else if(!slide)break;
    else if(Ground(p+new V(d.x,0)))p.x+=d.x;
    else if(Ground(p+new V(0,d.z)))p.z+=d.z;
   }return p;
  }
  public bool Sight(V a,V b)=>(Walk(a,b-a,false)-b).Len<.035f;
  public void Event(string s){log?.Invoke(s);}
  void Fx(int kind,V p,V d,float t,float length,int amount=0){
   fx.Add(new Pulse{kind=kind,p=p,d=d,total=t,life=t,length=length,amount=amount});
  }
  void Gain(int v){
   xp+=v;while(rank<4&&xp>=xpNeed[rank]){xp-=xpNeed[rank++];Heal(15);Event("level");}
  }
  void Heal(int v){hp=Math.Min(max,hp+v);}
  void Hurt(Foe f,int n){
   if(f.hp<=0||f.guard!=0&&!awakened)return;
   n=Math.Min(n,f.hp);damage+=n;f.hp-=n;f.flash=.11f;
   Fx(4,f.p,f.dir,.38f,.4f,n);
   if(f.hp>0)return;
   kills++;if(f.type==7)bossDead=true;Gain(f.type==7?4:1);
   if(Has(2))Heal(4);
   Fx(5,f.p,face,.34f,1);Event("kill"+f.type);if(f.guard>0)GuardDown();
  }
  public bool Equip(int i){
   if(i<0||i>2||Slot==i||Busy||stop>0||won||lost)return false;
   string a=Bank;float c=cool,r=rollCd;
   weapon=AtSlot(i);charge=0;chain=0;combo=0;swaps++;
   if(Bank!=a||cool!=c||rollCd!=r)throw new Exception("growth reset");
   Event("swap"+i);return true;
  }
  static readonly float[] Lead={.1f,.12f,.18f,.32f,.07f,.09f,.13f,.19f,.13f,.16f,.22f,.35f,.19f,.22f,.27f,.38f,.1f,.14f,.21f,.24f,.08f,.09f,.11f,.22f};
  static readonly float[] Cycle={.4f,.42f,.6f,.65f,.25f,.27f,.39f,.56f,.43f,.49f,.61f,.74f,.48f,.51f,.66f,.83f,.34f,.39f,.5f,.64f,.26f,.28f,.32f,.58f};
  static readonly int[] Force={21,27,42,111,15,19,32,74,26,30,48,93,31,35,54,90,19,24,37,61,20,21,24,78};
  void Start(bool heavy){
   if(weapon==5&&ammo==0)return;
   charge=0;int s=heavy?3:(chain>0?combo:0);style=weapon*4+s;attackMask|=1<<style;
   combo=heavy?0:(s+1)%3;chain=heavy?0:Cycle[style]+.33f;
   lockTime=full=Cycle[style];wind=Lead[style];origin=pos;hit=false;
   if(heavy)cool=3.6f;
   charged=held>0;spent=held;held=0;Event("swing"+style);
  }
  public static bool Strip(V a,V d,float len,float width,V target){
   V u=target-a;return u.Dot(d)>=-.32f&&u.Dot(d)<=len+.36f&&Math.Abs(u.Dot(d.Side))<=width;
  }
  void Strike(){
   hit=true;int w=style/4,s=style%4;bool big=s==3;
   int force=Force[style]*Power/100+spent*14;
   float reach=w==0?2.75f:w==1?2.2f:4.55f;
   V start=pos;bool landed=false;
   if(w>=3)landed=Strike33(w,s,force,start);else{
   if(style==3){
    pos=Walk(start,face*7.6f,false);reach=(pos-start).Len;immune=.19f;
    delay=.155f;delayedPower=force;cutCount++;
   }else if(style==7){pos=Walk(start,face*1.15f,false);reach=3.45f;}
   else if(style==11)reach=7;
   Fx(style==3?1:w==2&&s!=2?2:0,start,face,big?.26f:.15f,reach,style);
   foreach(var f in mobs){
    if(f.hp<=0||f.guard!=0&&!awakened)continue;V v=f.p-start;
    bool line=style==3||(w==2&&s!=2);
    bool inside=line?Strip(start,face,reach,style==3?1.28f:big?1.48f:.86f,f.p):
     v.Len<=reach+.3f&&(style==7||v.Unit.Dot(face)>(s==2?-.36f:.24f));
    if(!inside||!Sight(start,f.p))continue;
    landed=true;
    if(style==3)cuts.Add(f);
    else if(!big&&Armored(f)&&(start-f.p).Unit.Dot(f.dir)>.5f){
     blocks++;Event("block");Hurt(f,Math.Max(1,force/3));
    }else Hurt(f,force);
   }
   }
   if(!big&&OnStage)Duet();
   if(landed){
    tickets=Math.Min(3,tickets+1);
    if(Has(1)&&!big&&echoTime<=0){echoTime=.48f;echoAt=start;echoDir=face;echoPower=force/2;Fx(6,start,face,.48f,2.7f);}
    if(style!=3){stop=big?.065f:.028f;shake=big?.12f:.04f;Event(big?"crush":"hit");}
    else Event("cross"+cuts.Count);
   }
  }
  void TickEffects(){
   for(int i=fx.Count-1;i>=0;i--){var a=fx[i];a.life-=Dt;if(a.life<=0)fx.RemoveAt(i);else fx[i]=a;}
   if(delay>0&&(delay-=Dt)<=0&&cuts.Count>0){
    foreach(var f in cuts)if(f.hp>0){Hurt(f,(int)delayedPower);executed++;Fx(3,f.p,face,.25f,2.7f);}
    cuts.Clear();stop=.083f;shake=.16f;flash=.09f;Event("sever");
   }
   if(echoTime>0&&(echoTime-=Dt)<=0){
    echoes++;Fx(0,echoAt,echoDir,.16f,2.7f,2);
    foreach(var f in mobs)if(f.hp>0&&(f.p-echoAt).Len<3&&Sight(echoAt,f.p))Hurt(f,echoPower);
   }
  }
  static readonly float[] Warn={.43f,.65f,.56f,.73f,.8f,.45f,.52f,.64f};
  static readonly float[] Range={2.15f,8,6,3.1f,8,5,5.8f,8};
  public static int Pattern(Foe f)=>f.type==7?newBoss(f):f.type;
  static int newBoss(Foe f)=>f.turn%3==0?2:f.turn%3==1?4:3;
  public static float Width(int k)=>k==1?.51f:k==2?.98f:k==6?.48f:k==5?1.32f:1.13f;
  public static float Reach(int k)=>Range[k];
  public static V Ray(V d,int i)=>(d+d.Side*(i*.45f)).Unit;
  public static bool Danger(Foe f,V p){
   int k=Pattern(f);
   if(k==4||k==5)return(p-f.mark).Len<=Width(k)+(k==4?.83f:0);
   if(k==3)return(p-f.p).Len<=3.1f;
   if(k==6){for(int i=-1;i<=1;i++)if(Strip(f.p,Ray(f.dir,i),Range[k],Width(k),p))return true;return false;}
   return Strip(f.p,f.dir,Range[k],Width(k),p);
  }
  void Think(Foe f){
   if(f.hp<=0)return;
   if(f.guard!=0&&!awakened)return;
   f.flash-=Dt;
   int k=Pattern(f);V d=pos-f.p;float dist=d.Len;
   if(f.wind>0){
    f.wind-=Dt;if(f.wind>0)return;
    bool hits=Danger(f,pos)&&Sight(f.p,pos);
    if(k==2)f.p=Walk(f.p,f.dir*5.7f,false);
    if(k==5)f.p=Walk(f.p,f.mark-f.p,false);
    Fx(7,k==4?f.mark:f.p,f.dir,.16f,k==3?3.1f:1);
    if(hits&&immune<=0){
     int n=Math.Min(hp,f.type==7?40:k==3?36:k==2?30:23);
     hp-=n;received+=n;immune=.53f;shake=.15f;knocks++;Event("hurt");
     if(hp==0){lost=true;Event("lost");}
    }
    f.rest=f.type==7?(f.hp<320?.36f:.68f):.82f+.13f*(f.id%4);f.turn++;return;
   }
   f.rest-=Dt;
   if(dist>(f.active?12:9)||!Sight(f.p,pos)){f.active=false;return;}
   f.active=true;if(dist>.01f)f.dir=d.Unit;
   if(f.rest<=0&&dist<=Range[k]){
    if(f.guard!=0){
     if(time<pairReady)return;
     pairReady=time+.38f;signals++;Event("guardWind"+f.guard);
    }
    threatMask|=1<<f.type;f.duration=f.wind=Warn[k]*(f.type==7&&f.hp<320?.8f:1);
    f.mark=Target(f);Event("warn"+f.type);return;
   }
   V dir=f.dir;
   if(dist<Range[k]*.75f){
    if(k==1||k==6)dir=(dir.Side*(f.id%2==1?1:-1)-dir*.5f).Unit;
    else if(dist<1.25f)dir=dir*(-.55f);
    else dir=dir.Side*.3f;
   }
   float speed=k==5?4.7f:k==3?2.45f:3.35f;
   if(f.guard!=0&&PartnerAlive(f)&&dist>3.2f)dir=(dir+dir.Side*(f.guard==1?.43f:-.43f)).Unit;
   V next=Walk(f.p,dir*(speed*Dt));
   foreach(var b in mobs)if(b!=f&&b.hp>0&&(next-b.p).Len<.83f)next=Walk(next,(next-b.p).Unit*.038f);
   if((next-f.home).Len<10&&(f.guard==0||next.z*sign>21))f.p=next;
  }
  public bool slotProcessed,slotAccepted;
  public void Step(Order o){
   slotProcessed=slotAccepted=false;
   if(lost||won)return;
   age++;shake=Math.Max(0,shake-.012f);flash-=Dt;
   if(stop>0){stop-=Dt;return;}
   time+=Dt;cool-=Dt;rollCd-=Dt;immune-=Dt;chain-=Dt;
   Fade();TickEffects();
   markLeft=Math.Max(0,markLeft-Dt);returnCd=Math.Max(0,returnCd-Dt);
   if(o.recall&&Recall())o=default;
   if(lockTime>0){
    if(style==15&&!hit&&wind<=Dt&&o.hold33&&charge<.65f)charge=Math.Min(.65f,charge+Dt);
    else {lockTime-=Dt;wind-=Dt;}if(!hit&&wind<=0)Strike();
   }
   if(roll>0){pos=Walk(pos,dash*(Dt*16));roll-=Dt;}
   else{
    if(o.pledge&&held==0&&tickets>0){held=tickets;tickets=0;Event("pledge");}
    if(o.equip>0&&!Busy&&stop<=0){slotProcessed=true;slotAccepted=o.place?Place(o.equip-1):Equip(o.equip-1);}
    if(lockTime<=0&&o.aim.Len>.01f)face=o.aim.Unit;
    if(o.roll&&rollCd<=0&&(lockTime<=0||(hit&&style%4!=3&&full-lockTime>=Lead[style]+.1f))){
     if(weapon==5&&ammo<5){ammo=5;Event("reload33");}
     if(hasSeal&&returnCd<=0){anchor=pos;markLeft=1.75f;Event("anchor");}
     lockTime=0;chain=0;roll=.245f;immune=.18f;rollCd=.8f;dash=o.move.Len>.1f?o.move.Unit:face;Event("roll");
    }else{
     if(lockTime<=0){if(o.heavy&&cool<=0)Start(true);else if(o.light)Start(false);}
     V b=pos;pos=Walk(pos,o.move.Unit*(Dt*(lockTime<=0?6.9f:style%4==3?0:3.1f)));travel+=(pos-b).Len;
    }
   }
   for(int i=0;i<2;i++){
    int s=i==0?1:-1;
    if((pos-new V(14,14*s)).Len<5)route|=1<<i;
    if(cache[i]==0&&(pos-new V(31,14*s)).Len<1.55f){
     int k=s==sign?1:2;cache[i]=k;Gain(3);
     if(k==2)max+=30;Heal(36);Event("gift"+k);
    }
   }
   if(!awakened&&pos.z*sign>21){awakened=true;Event("annex");}
   foreach(var f in mobs){Think(f);if(lost)return;}
   if(pos.x>=74&&bossDead){won=true;Event("won");}
  }
 }
}
