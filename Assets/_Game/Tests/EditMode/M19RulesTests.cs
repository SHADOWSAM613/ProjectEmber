using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class M19RulesTests {
        [Test] public void M1901_TicketConservation(){
            var s=new ShadowStage();Assert.IsFalse(s.Pledge());
            Assert.IsTrue(s.Contact(1));Assert.IsFalse(s.Contact(1));
            s.Contact(2);s.Contact(3);s.Contact(4);Assert.AreEqual(3,s.Tickets);
            Assert.IsTrue(s.Pledge());Assert.AreEqual(0,s.Tickets);
            s.Contact(5);Assert.IsFalse(s.Pledge());
            s.ClearBoard();Assert.AreEqual(3,s.Spend());Assert.AreEqual(0,s.Spend());
            Assert.AreEqual(1,s.Tickets);s.Reset();Assert.AreEqual(0,s.Tickets);
        }
        [Test] public void M1902_TimingAndThread(){
            var s=new ShadowStage();s.Roll(Vector3.left*3);
            Assert.IsTrue(s.Parry());Assert.IsFalse(s.Parry());
            Assert.IsTrue(s.SetPrint(Vector3.zero));
            Assert.IsFalse(s.SetPrint(Vector3.one));
            Assert.IsFalse(s.Advance(.499f));Assert.IsTrue(s.Advance(.001f));
            Assert.IsFalse(s.Advance(1));s.Thread(Vector3.zero,Vector3.right);
            Assert.IsTrue(s.FromRoll);Assert.AreEqual(Vector3.left*3,s.Start);
            s.Roll(Vector3.forward);s.Advance(4);s.Thread(Vector3.zero,Vector3.right);
            Assert.IsFalse(s.FromRoll);Assert.AreEqual(Vector3.zero,s.Start);
            s.Roll(Vector3.left*11);s.Thread(Vector3.zero,Vector3.right);Assert.IsFalse(s.FromRoll);
        }
    }
}
