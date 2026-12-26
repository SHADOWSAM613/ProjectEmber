using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class EmberLayoutRulesTests {
        [Test] public void M2501_SeparateLayers(){
            foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(1920,1080),new Vector2(2560,1600),new Vector2(1024,768),new Vector2(3440,1440)}){
                float k=Mathf.Min(size.x/1280,size.y/720);
                float w=size.x/k,h=size.y/k;
                Rect seal=EmberLayout.Seal(w/2),pulse=EmberLayout.Pulse(w/2,h,true);
                Assert.IsFalse(EmberLayout.Conflict(pulse,seal,h));
                Assert.IsTrue(EmberLayout.Conflict(new Rect(w/2-238,53,476,38),seal,h));
                for(int j=0;j<5;j++){
                    var pin=EmberLayout.Pin(38+j*150,h-51);
                    Assert.Greater(pin.yMin,pulse.yMax);Assert.Less(pin.yMax,h-55);
                }
            }
        }
        [Test] public void M2502_NoDamage(){
            Assert.AreEqual(0f,EmberLayout.Share(0,0));
            Assert.AreEqual(1377f/5240,EmberLayout.Share(1377,5240),.00001f);
            Assert.AreEqual(1f,EmberLayout.Share(8,8));
        }
    }
}
