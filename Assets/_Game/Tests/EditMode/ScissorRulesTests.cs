using UnityEngine;
using NUnit.Framework;
namespace Ember.Tests {
    public sealed class ScissorRulesTests {
        [Test] public void M2201_Opening(){
            Assert.IsFalse(ScissorLine.InRange(2.4f));
            Assert.IsTrue(ScissorLine.InRange(2.401f));
            Assert.IsTrue(ScissorLine.InRange(8));
            Assert.IsFalse(ScissorLine.InRange(8.001f));
        }
        [Test] public void M2202_Strip(){
            var a=Vector3.zero;var b=Vector3.right*5;
            Assert.IsTrue(ScissorLine.Inside(a,b,new Vector3(1,0,.8f)));
            Assert.IsFalse(ScissorLine.Inside(a,b,new Vector3(1,0,.801f)));
            Assert.IsFalse(ScissorLine.Inside(a,b,Vector3.left*.01f));
            Assert.IsFalse(ScissorLine.Inside(a,b,b+Vector3.right*.01f));
            Assert.IsFalse(ScissorLine.Inside(a,a,a));
        }
    }
}
