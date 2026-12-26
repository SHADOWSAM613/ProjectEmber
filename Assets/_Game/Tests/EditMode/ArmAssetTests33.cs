using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
 public class ArmAssetTests33 {
  [Test] public void M3307_Score(){
   for(int i=0;i<9;i++){
    var clip=Resources.Load<AudioClip>("Arm33/c"+i);
    Assert.IsTrue(clip!=null&&clip.samples>=6000&&clip.channels==1);
   }
  }
 }
}
