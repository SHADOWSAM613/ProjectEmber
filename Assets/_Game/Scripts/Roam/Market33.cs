using System;
using UnityEngine;
namespace Ember.Roam {
 public sealed partial class NightRoad {
  int box33=-1,choice33,voices33;
  readonly AudioClip[] timbre33=new AudioClip[9];
  void Voice33(int w,int mode){
   if(w<3){Play31(3*w+mode);return;}
   if(mute)return;
   int index=(w-3)*3+mode;
   sound.PlayOneShot(timbre33[index],mode==2?.68f:.54f);
   voices33|=1<<index;
  }
  bool Open33(){
   int n=a.Nearby;if(n<0)return false;
   box33=n;choice33=0;Clear();return true;
  }
  bool Claim33(int slot){
   if(!a.Take(box33,a.Offer(choice33),slot))return false;
   box33=-1;Clear();live.Live(a,0);return true;
  }
  static readonly string[] Tag33={"穿身延迟斩","双刃回旋","直线贯穿","蓄力破甲","牵引换位","翻滚装填"};
  static readonly string[] Skill33={"重击穿过敌阵，稍后结算","重击同时斩击四周","重击贯穿整条直线","按住右键蓄力，击飞撞敌","右键拉近轻敌，遇重敌飞身靠近","五发一匣，命中三次后下发穿透"};
  static readonly string[] Echo33={"留影沿两处之间斩击","留影在原地回旋","留影与当前方向同刺","留影震退周围敌人","留影把轻敌拉向旧位","留影射出三箭"};
  void Panel33(){
   Box(0,0,1280,720,new Color(.02f,.02f,.06f,.85f));
   Cut31(170,78,446,62,-3,lacquer);
   Text(196,83,410,"百兵谱   /   取一件",Milk,32);
   Text(660,92,454,"武阶 "+a.Level+"    经验 "+a.xp+"    戏票 "+(a.tickets+a.held)+"    遗物保留",Amber,18,true);
   for(int j=0;j<3;j++){
    int w=a.Offer(j);float x=135+j*343,y=j==choice33?194:212;
    Cut31(x,y,316,230,-2,j==choice33?lacquer:Dark);
    Box(x+6,y+8,304,206,Dark);
    Text(x+18,y+20,278,Names[w],j==choice33?Amber:Milk,30,true);
    Text(x+18,y+75,278,Tag33[w],Teal,19,true);
    Text(x+13,y+124,288,Skill33[w],Milk,16,true);
    Text(x+13,y+165,288,Echo33[w],Amber,15,true);
    Box(x,504,316,56,Dark);
    Text(x+8,514,300,(j+1)+"   替换   "+Names[a.AtSlot(j)],Milk,19,true);
   }
   Text(170,600,940,"滚轮或 A / D 选武器     按 1 / 2 / 3 确认替换对应槽位     Esc 离开",Milk,18,true);
  }
 }
}
