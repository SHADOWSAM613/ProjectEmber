using NUnit.Framework;
using UnityEngine;
using Ember.Roam;
namespace Ember.Tests {
 public sealed class Art32BTests {
  [Test] public void M32B01_Resources(){
   foreach(var asset in new[]{"Mask32","Slate32"}){
    var t=Resources.Load<Texture2D>(asset);
    Assert.IsTrue(t!=null&&t.width>=512&&t.height==t.width);
   }
   var shader=Resources.Load<Shader>("M26Ink");
   Assert.IsTrue(shader!=null);
   var m=new Material(shader);
   try{Assert.IsTrue(m.HasProperty("_Mask32")&&m.HasProperty("_Slate32"));}
   finally{Object.DestroyImmediate(m);}
  }
  [Test] public void M32B02_MeshChannels(){
   var go=new GameObject("Test32B");
   var material=new Material(Resources.Load<Shader>("M26Ink"));
   Mesh mesh=null;
   try{
    var road=new Road(2600);
    var ink=new Ink(go.transform,material,"Unit32B");
    mesh=ink.mesh;
    ink.Street(road);
    int floor=0;
    foreach(var c in mesh.colors32)if(c.a==128)floor++;
    Assert.IsTrue(floor>400&&floor%4==0);
    int[] counts={908,872,832,832,932,912};
    for(int w=0;w<6;w++){
     road.weapon=w;ink.Live(road,0);
     int corners=0,count=0;
     foreach(var c in mesh.colors32)if(c.a==0){
      count++;corners|=1<<((c.r>0?1:0)+(c.g>0?2:0));
     }
     Assert.AreEqual(0,count);Assert.AreEqual(0,corners);
     Assert.AreEqual(counts[w],ink.dancerVertices);
    }
   }finally{
    Object.DestroyImmediate(go);
    if(mesh!=null)Object.DestroyImmediate(mesh);
    Object.DestroyImmediate(material);
   }
  }
 }
}
