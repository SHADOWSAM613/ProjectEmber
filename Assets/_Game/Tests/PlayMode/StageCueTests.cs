using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class StageCueTests {
        [UnityTest] public IEnumerator M2103_TwinAndPin(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            var r=Object.FindFirstObjectByType<DemoShell>().run;
            r.clock.manual=true;r.NewRun(16023);
            var c=r.GetComponent<StageCues>();Assert.NotNull(c);
            var s=r.Stagecraft;
            Assert.IsTrue(r.Build.Take(Relic.Burn));
            Assert.IsTrue(s.SetPrint(Vector3.zero));yield return null;
            Assert.AreEqual(1,c.Bits&13);
            Assert.IsTrue(r.Build.Take(Relic.Blast));Assert.IsTrue(r.Build.Take(Relic.Bolt));
            s.Roll(Vector3.right);yield return null;
            Assert.AreEqual(13,c.Bits&13);
            Assert.AreEqual(.5f,s.Delay);Assert.AreEqual(4f,s.Life);
            r.Pause();yield return null;Assert.AreEqual(0,c.Bits);
            r.Pause();yield return null;Assert.AreEqual(13,c.Bits&13);
            s.Advance(.5f);yield return null;Assert.AreEqual(8,c.Bits);
            s.Advance(3.5f);yield return null;Assert.AreEqual(0,c.Bits);
            Assert.AreEqual(c.Twins,c.Occupied+c.Vacant);Assert.AreEqual(0,c.Dirty);
        }
        [UnityTest] public IEnumerator M2104_PledgeAcrossWaves(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            var r=Object.FindFirstObjectByType<DemoShell>().run;
            r.clock.manual=true;r.NewRun(16014);
            var c=r.GetComponent<StageCues>();
            var s=r.Stagecraft;
            for(int n=1;n<=3;n++){
                for(int j=0;j<n;j++)s.Contact(n*10+j);
                Assert.IsTrue(s.Pledge());s.ClearBoard();yield return null;
                Assert.AreEqual(StageCues.TicketMask(n),c.Bits);
                Assert.AreEqual(n,s.Spend());yield return null;Assert.AreEqual(0,c.Bits);
            }
            s.Contact(90);s.Pledge();yield return null;Assert.AreEqual(16,c.Bits);
            r.NewRun(16008);yield return null;Assert.AreEqual(0,c.Bits);
            Assert.AreEqual(0,c.Dirty);
        }
    }
}
