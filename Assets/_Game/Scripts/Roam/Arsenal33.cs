using System;
namespace Ember.Roam {
 public partial class Road {
  readonly int[] kit={0,1,2};
  public int Slot=>Array.IndexOf(kit,weapon);
  public int AtSlot(int i)=>kit[i];
  public int Offer(int index){
   for(int w=0;w<6;w++)if(Array.IndexOf(kit,w)<0&&index--==0)return w;
   return -1;
  }
  public readonly V[] boxes={new V(2.5f,1),new V(18,14),new V(18,-14),new V(46,1)};
  public int opened,ammo=5,bolts,collisions,pulls,vaults,pierced,shatters;
  public float charge;
  public int Nearby{
   get{
    if(Busy||won||lost||stop>0||pending!=0)return -1;
    for(int i=0;i<boxes.Length;i++)if((opened&(1<<i))==0&&(boxes[i]-pos).Len<=2.15f&&Sight(pos,boxes[i]))return i;
    return -1;
   }
  }
  public bool Take(int box,int id,int slot){
   if(box<0||box!=Nearby||id<0||id>=6||slot<0||slot>=3||Array.IndexOf(kit,id)>=0)return false;
   string before=Bank;float cd=cool,rc=rollCd;
   kit[slot]=weapon=id;opened|=1<<box;combo=0;chain=0;charge=0;
   if(Bank!=before||cd!=cool||rollCd!=rc)throw new Exception("chest growth");
   Event("chest"+id);return true;
  }
  bool Valid33(Foe f)=>f.hp>0&&(f.guard==0||awakened);
  bool Fixed33(Foe f)=>f.type==7||f.type==3||f.guard!=0;
  Foe First33(V start,V dir,float range,float width){
   Foe best=null;float min=999;
   foreach(var f in mobs){
    if(!Valid33(f)||!Strip(start,dir,range,width,f.p)||!Sight(start,f.p))continue;
    float d=(f.p-start).Len;if(d<min){best=f;min=d;}
   }
   return best;
  }
  void Push33(Foe f,V d,float length,int extra){
   if(f.type==7||f.guard!=0)return;
   var from=f.p;
   V end=Walk(from,d*length,false);
   float dist=(end-from).Len;
   Foe other=null;
   foreach(var b in mobs){
    if(b==f||!Valid33(b))continue;
    V diff=b.p-from;float proj=diff.Dot(d);
    if(proj<=0||proj>dist+.45f||Math.Abs(diff.Dot(d.Side))>.77f||!Sight(from,b.p))continue;
    float gap=Math.Max(0,proj-.79f);
    if(gap<dist){other=b;dist=gap;}
   }
   f.p=Walk(from,d*dist,false);
   Fx(13,from,d,.18f,dist);
   if(other!=null){Hurt(other,extra);collisions++;Event("impact33");}
  }
  void Hook33(Foe f,V start,bool shadow){
   V line=f.p-start;float length=line.Len;
   Fx(14,start,line.Unit,.25f,length);
   if(length<=1.1f)return;
   if(!Fixed33(f)){f.p=Walk(f.p,line.Unit*(-Math.Min(5,length-1.1f)),false);pulls++;}
   else if(!shadow){pos=Walk(start,line.Unit*Math.Min(5,length-1.1f),false);vaults++;}
  }
  bool Strike33(int w,int s,int force,V start){
   bool big=s==3;int before=damage;
   if(w==3){
    float len=big?3.65f:2.85f;
    Fx(12,start,face,.27f,len);
    if(big)force+=(int)(charge*75)*Power/100;
    var target=First33(start,face,len,1.58f);
    foreach(var f in mobs){
     V delta=f.p-start;
     if(!Valid33(f)||delta.Len>len+.3f||delta.Unit.Dot(face)<(s==2?-.25f:.16f)||!Sight(start,f.p))continue;
     if(big&&f.type==3&&f.guard==0){f.wind=0;f.rest=1.25f;shatters++;Event("break33");}
     Hurt(f,!big&&Armored(f)&&(start-f.p).Unit.Dot(f.dir)>.5f?force/3:force);
    }
    if(big&&target!=null&&(target.p-start).Len<=len+.3f&&(target.p-start).Unit.Dot(face)>.16f)Push33(target,face,2.4f+charge*3,force/2);
    charge=0;
   }else if(w==4){
    if(big){
     var target=First33(start,face,8,.85f);
     if(target!=null){Hook33(target,start,false);Hurt(target,force);}
     else Fx(14,start,face,.2f,(Walk(start,face*8,false)-start).Len);
    }else{
     Fx(0,start,face,.2f,3.1f,style);
     foreach(var f in mobs){
      var v=f.p-start;
      if(!Valid33(f)||v.Len>3.35f||v.Unit.Dot(face)<(s==2?-.32f:.2f)||!Sight(start,f.p))continue;
      Hurt(f,Armored(f)&&(start-f.p).Unit.Dot(f.dir)>.5f?force/3:force);
      if(s==2&&!Fixed33(f)&&v.Len>1.6f)f.p=Walk(f.p,v.Unit*(-.5f),false);
     }
    }
   }else{
    ammo--;bool pierce=big||bolts==3;
    float len=(Walk(start,face*11,false)-start).Len;
    var first=First33(start,face,len,big?.72f:.54f);
    if(pierce){
     bolts=0;
     foreach(var f in mobs)if(Valid33(f)&&Strip(start,face,len,big?.72f:.54f,f.p)&&Sight(start,f.p)){
      Hurt(f,big?force:force+20);pierced++;
     }
    }else if(first!=null){
     bolts++;len=(first.p-start).Len;
     Hurt(first,Armored(first)&&(start-first.p).Unit.Dot(first.dir)>.5f?force/3:force);
    }
    Fx(15,start,face,.15f,len,pierce?1:0);
   }
   return damage>before;
  }
  void Shadow33(int w,V dir,float len,int force){
   if(w==3){
    Fx(12,stage,dir,.23f,len);
    foreach(var f in mobs)if(Valid33(f)&&(f.p-stage).Len<=len&&Sight(stage,f.p)){
     V push=(f.p-stage).Unit;Hurt(f,force);relayHits++;
     if(!Fixed33(f))f.p=Walk(f.p,push*1.6f,false);
    }
   }else if(w==4){
    var f=First33(stage,dir,len,.95f);
    if(f!=null){Hook33(f,stage,true);Hurt(f,force);relayHits++;}
    else Fx(14,stage,dir,.18f,len);
   }else{
    for(int i=-1;i<=1;i++){
     var ray=(dir+dir.Side*(i*.27f)).Unit;
     var f=First33(stage,ray,len,.49f);
     Fx(15,stage,ray,.19f,f==null?(Walk(stage,ray*len,false)-stage).Len:(f.p-stage).Len);
     if(f!=null){Hurt(f,force/2);relayHits++;}
    }
   }
  }
 }
}
