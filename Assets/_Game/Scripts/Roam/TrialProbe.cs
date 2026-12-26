using System;
namespace Ember.Roam {
 public static class TrialProbe {
  public static int Strike(bool trial,bool front,bool heavy,bool relay){
   var a=new Road(2600){hunt=trial,tickets=1};a.mobs.Clear();
   var p=new V(1.5f,0);
   var f=new Foe{type=3,hp=800,max=800,p=p,home=p,wind=.73f,duration=.73f,dir=new V(front?-1:1,0)};
   a.mobs.Add(f);
   if(relay&&!a.Place(1))throw new Exception("place");
   a.Step(new Order{aim=new V(1,0),light=!heavy,heavy=heavy});
   for(int i=0;i<40;i++)a.Step(default);
   if(a.damage<=0||a.blocks!=(trial&&front&&!heavy?1:0)||800-f.hp!=a.damage)throw new Exception("guard");
   return relay?a.relayDamage:a.damage;
  }
  public static int Chase(bool trial,bool escape){
   var a=new Road(2600){hunt=trial};a.mobs.Clear();
   var p=new V(2,1);
   var f=new Foe{type=5,hp=80,max=80,p=p,home=p};
   a.mobs.Add(f);
   a.Step(new Order{move=new V(1,0),roll=true});
   V lockAt=f.mark;
   if(a.leaps!=(trial?1:0)||f.wind<=0)throw new Exception("lock");
   for(int i=0;i<35;i++){
    a.Step(new Order{move=escape?new V(0,1):default});
    if((f.mark-lockAt).Len>.001f)throw new Exception("retarget");
   }
   return a.received;
  }
  public static string Routes(){
   var csv=new System.Text.StringBuilder("lane,mode,won,hp,taken,blocks,leaps,relay,steps\n");
   for(int lane=0;lane<2;lane++)for(int mode=0;mode<3;mode++){
    var a=new Road(2600){hunt=true};var b=new Pilot(lane);
    for(int i=0;i<5000&&!a.won&&!a.lost;i++){
     var o=mode==2?RelayDriver.Choose(a,b):b.Decide(a);
     if(mode==0)o.roll=false;
     a.Step(o);
    }
    if(!a.won&&!a.lost)throw new Exception("trial timeout");
    csv.AppendLine($"{lane},{mode},{a.won},{a.hp},{a.received},{a.blocks},{a.leaps},{a.relayDamage},{a.age}");
   }
   return csv.ToString();
  }
  public static string Check(){
   int normal=Strike(false,true,false,false),guard=Strike(true,true,false,false),rear=Strike(true,false,false,false);
   int heavy=Strike(true,true,true,false),echo=Strike(true,true,false,true);
   int plain=Chase(false,false),hit=Chase(true,false),avoid=Chase(true,true);
   if(guard!=normal/3||rear!=normal||heavy!=Strike(false,true,true,false)||echo!=46||plain!=0||hit!=23||avoid!=0)throw new Exception($"Trial {normal} {guard} {rear} {heavy} {echo} {plain} {hit} {avoid}");
   return $"normal,guard,rear,heavy,echo,plain,hit,avoid\n{normal},{guard},{rear},{heavy},{echo},{plain},{hit},{avoid}\n";
  }
 }
}
