using NUnit.Framework;
using UnityEngine;
using UnityEditor;
namespace Ember.Tests
{
    public sealed class M6RulesTests
    {
        [Test] public void M601_Samples(){
            Assert.AreEqual(19,ImpactRig.Assets.Length);
            foreach(string key in ImpactRig.Assets){
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Resources/EmberSound/"+key+".wav");
                Assert.IsTrue(clip!=null,key);
                Assert.AreEqual(48000,clip.frequency,key);
                Assert.AreEqual(1,clip.channels,key);
                Assert.Greater(clip.length,.09f,key);
            }
        }
        [Test] public void M602_KickBounded(){
            Assert.Greater(ImpactRig.Offset(0).magnitude,.08f);
            for(int i=0;i<=150;i++)Assert.Less(ImpactRig.Offset(i*.001f).magnitude,.105f);
            Assert.AreEqual(Vector2.zero,ImpactRig.Offset(.145f));
            Assert.AreEqual(Vector2.zero,ImpactRig.Offset(5));
        }
    }
}
