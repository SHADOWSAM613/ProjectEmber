using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class M17RulesTests {
        [Test] public void M1701_Tiers(){
            Assert.AreEqual(15,ForgeRules.Arc(60));
            Assert.AreEqual(40,ForgeRules.Arc(180));
            Assert.AreEqual(40,ForgeRules.Arc(900));
            Assert.AreEqual(24,ForgeRules.Cash);
            Assert.AreEqual(10,ForgeRules.Incoming(10,false));
            Assert.AreEqual(13,ForgeRules.Incoming(10,true));
            Assert.AreEqual(20,ForgeRules.Incoming(16,true));
        }
        [Test] public void M1702_Descriptions(){
            var chars=Resources.Load<TextAsset>("EmberZhChars").text;
            foreach(var k in new[]{Relic.Burn,Relic.Blast,Relic.Bolt}){
                var d=ScriptableObject.CreateInstance<RelicDefinition>();
                try{
                    d.Configure(k);
                    StringAssert.Contains(k==Relic.Bolt?"40":k==Relic.Burn?"24":"25",d.description);
                    foreach(char ch in d.description)if(ch>127)Assert.IsTrue(chars.Contains(ch.ToString()));
                }finally{Object.DestroyImmediate(d);}
            }
        }
    }
}
