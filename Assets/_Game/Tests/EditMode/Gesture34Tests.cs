using NUnit.Framework;
using Ember.Roam;
using UnityEngine;
namespace Ember.Tests {
 public class Gesture34Tests {
  GameObject go; Material mat; Ink ink; Road a;
  [SetUp]public void Init(){
   go=new GameObject("Rig");mat=new Material(Resources.Load<Shader>("M26Ink"));
   ink=new Ink(go.transform,mat,"Ink34");a=new Road(2600);a.mobs.Clear();ink.Live(a,0);
  }
  [TearDown]public void Dispose(){
   Object.DestroyImmediate(ink.mesh);Object.DestroyImmediate(mat);Object.DestroyImmediate(go);
  }
  void Tick(Order o){
   a.Step(o);string before=a.Bank;V p=a.pos;float t=a.time;
   ink.Live(a,0);Assert.AreEqual(before,a.Bank);Assert.AreEqual(0f,(a.pos-p).Len);
   Assert.AreEqual(t,a.time);Assert.IsTrue(ink.reach34<=.71f);
  }
  [Test]public void M3401_WalkAndRest(){
   for(int i=0;i<20;i++)Tick(default);
   Assert.Greater(ink.breath34,.01f);
   float left=0,right=0;
   for(int i=0;i<43;i++){Tick(new Order{move=new V(1,0)});left=Mathf.Min(left,ink.step34);right=Mathf.Max(right,ink.step34);}
   Assert.Less(left,-.75f);Assert.Greater(right,.75f);
   for(int i=0;i<30;i++)Tick(default);
   Assert.Less(Mathf.Abs(ink.step34),.003f);
  }
  [Test]public void M3402_FreezeAndRecovery(){
   a.knocks++;Tick(default);Assert.Greater(ink.recoil34,.25f);
   float frozen=ink.recoil34;a.stop=.05f;Tick(default);Assert.AreEqual(frozen,ink.recoil34);
   for(int i=0;i<28;i++)Tick(default);
   Assert.AreEqual(0f,ink.recoil34);
   Tick(new Order{roll=true,move=new V(-1,0)});float max=0;
   for(int i=0;i<30;i++){Tick(default);max=Mathf.Max(max,ink.fold34);}
   Assert.Greater(max,.95f);Assert.AreEqual(0f,ink.fold34);
  }
  [Test]public void M3403_Contact(){
   for(int w=0;w<6;w++){
    a=new Road(2600){weapon=w};a.mobs.Clear();ink.Live(a,0);
    Tick(new Order{heavy=true,aim=new V(1,0)});
    for(int i=0;i<38&&!a.hit;i++)Tick(default);
    Assert.IsTrue(a.hit);
    Assert.Less(Mathf.Abs(ink.blade34),.18f);
   }
  }
  [Test]public void M3404_TailMomentumAndFreeze(){
   for(int i=0;i<36;i++)Tick(new Order{move=new V(1,0)});
   Tick(default);V first=ink.MainTip34A,second=ink.OtherTip34A;
   for(int i=0;i<16;i++){Tick(default);Assert.Less(ink.Stretch34A,.0001f);}
   Assert.Greater((ink.MainTip34A-first).Len,.1f);
   Assert.Greater((ink.OtherTip34A-second).Len,.08f);
   first=ink.MainTip34A;second=ink.OtherTip34A;
   a.stop=.05f;Tick(default);
   Assert.Less((ink.MainTip34A-first).Len,.0001f);
   Assert.Less((ink.OtherTip34A-second).Len,.0001f);
  }
 }
}
