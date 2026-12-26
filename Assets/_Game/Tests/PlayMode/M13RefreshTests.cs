using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M13RefreshTests {
        RunDirector run;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;run.clock.manual=true;
            run.NewRun(501);
        }
        [UnityTest] public IEnumerator M1303_OneCharge(){
            Assert.IsFalse(run.RefreshOffers());
            run.SendMessage("Reward");Assert.IsTrue(run.RefreshOffers());
            var next=run.Offers;
            Assert.IsFalse(run.Choose(0));Assert.IsFalse(run.RefreshOffers());
            yield return null;
            Assert.IsTrue(run.Choose(1));Assert.AreEqual(next[1],run.Build.Owned[0]);
            run.Travel();run.SendMessage("Reward");
            Assert.IsFalse(run.CanRefresh);Assert.IsFalse(run.RefreshOffers());
            run.NewRun(502);run.SendMessage("Reward");Assert.IsTrue(run.CanRefresh);
        }
        [UnityTest] public IEnumerator M1304_Retry(){
            run.SendMessage("Reward");var original=run.Offers;
            Assert.IsTrue(run.RefreshOffers());var next=run.Offers;
            yield return null;
            Assert.IsTrue(run.Choose(2));run.Travel();
            run.SendMessage("Reward");var second=run.Offers;
            run.SendMessage("Lose");Assert.IsTrue(run.Retry());
            Assert.IsFalse(run.RefreshUsed);run.SendMessage("Reward");
            CollectionAssert.AreEqual(original,run.Offers);
            Assert.IsTrue(run.RefreshOffers());CollectionAssert.AreEqual(next,run.Offers);
            yield return null;
            Assert.IsTrue(run.Choose(2));run.Travel();run.SendMessage("Reward");
            CollectionAssert.AreEqual(second,run.Offers);
        }
    }
}
