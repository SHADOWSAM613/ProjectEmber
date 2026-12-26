using System;
namespace Ember.Roam {
 public sealed class Pilot {
  readonly V[] path;
  public int point;
  readonly int branch;
  public Pilot(int n){
   if(n==2){
    branch=0;path=new[]{new V(14,0),new V(14,14),new V(14,28),new V(23,28),new V(31,28),new V(31,14),new V(31,0),new V(46,0),new V(62,0),new V(66,0),new V(75,0)};
    return;
   }
   branch=n;int z=n==0?14:-14;
   path=new[]{new V(14,0),new V(14,z),new V(31,z),new V(31,0),new V(46,0),new V(62,0),new V(66,0),new V(75,0)};
  }
  public Order Decide(Road a){
   if(point<path.Length-1&&(path[point]-a.pos).Len<1.15f)point++;
   V walk=(path[point]-a.pos).Unit;
   Foe t=null;float min=8.8f;
   foreach(var f in a.mobs){
    if(f.hp<=0||f.guard>0&&!a.awakened)continue;
    float d=(f.p-a.pos).Len;
    if(d<min&&a.Sight(a.pos,f.p)&&(d<5.2f||f.active||f.type==7)){min=d;t=f;}
   }
   int w=1+(point+branch)%3;
   if(path.Length>8&&point>=8)w=2;
   var o=new Order{move=walk,aim=walk,equip=w,pledge=a.tickets>=2};
   if(path.Length>8&&a.hasSeal&&a.returnHits==0&&a.roll<=0&&!a.Busy){
    if(a.markLeft>0&&a.CanRecall)return new Order{recall=true};
    if(a.rollCd<=0&&a.returnCd<=0&&t!=null&&min<3.5f)return new Order{roll=true,move=(t.p-a.pos).Unit};
   }
   if(t==null)return o;
   V aim=(t.p-a.pos).Unit;o.aim=aim;
   o.move=min>(w==3?3.3f:1.48f)?aim:new V();
   o.heavy=a.cool<=0&&min<(w==2?2.75f:5.7f);
   o.light=!o.heavy&&min<(w==3?4:w==2?2.16f:2.7f);
   foreach(var f in a.mobs)if(f.wind>0&&f.wind<.132f&&f.hp>0&&Road.Danger(f,a.pos)&&a.rollCd<=0){
    o.move=aim.Side;o.roll=true;break;
   }
   return o;
  }
  public static string Check(Road a){
   if(!a.won||a.lost||!a.bossDead||a.pos.x<74)return "exit";
   if(a.rank<1||a.route==0||a.cache[0]+a.cache[1]==0||a.swaps<3)return "growth";
   if(a.cutCount==0||a.executed<1)return "cut";
   return "OK";
  }
 }
}
