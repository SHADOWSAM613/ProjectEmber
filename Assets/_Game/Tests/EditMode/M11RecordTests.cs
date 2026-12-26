using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class M11RecordTests {
        [Test] public void M1101_ActualOnly(){
            var b=new BattleRecord();
            b.Observe("1,30,1,1,player,1,Light3,hit,2,3,0,");
            b.Observe("1,30,1,1,player,1,Heavy,hit,3,40,0,");
            b.Observe("1,30,1,1,player,1,Burn,hit,4,1,0,");
            b.Observe("1,30,1,1,player,1,Storm,hit,5,5,0,");
            b.Observe("1,30,1,1,player,1,Blast,hit,6,2,0,");
            b.Observe("1,30,1,1,4,2,Shot,release,player,10,50,");
            Assert.AreEqual(3,b.Light);Assert.AreEqual(40,b.Heavy);
            Assert.AreEqual(8,b.Effects);Assert.AreEqual(0,b.Taken);
        }
        [Test] public void M1102_StatusBoundaries(){
            var go=new GameObject("test roll");
            try{
                var d=go.AddComponent<PlayerDodge>();
                Assert.AreEqual("翻滚就绪",BattleRecord.Status(d));
                Assert.IsTrue(d.TryStart(Vector3.forward,Vector3.forward));
                Assert.AreEqual("翻滚中 · 无敌",BattleRecord.Status(d));
                d.Advance(.18f); Assert.AreEqual("翻滚冷却 0.7 秒",BattleRecord.Status(d));
                d.Advance(.619f); Assert.AreEqual("翻滚冷却 0.1 秒",BattleRecord.Status(d));
                d.Advance(.001f); Assert.AreEqual("翻滚就绪",BattleRecord.Status(d));
            }finally{Object.DestroyImmediate(go);}
        }
    }
}
