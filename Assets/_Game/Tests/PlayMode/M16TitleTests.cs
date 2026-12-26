using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M16TitleTests {
        [UnityTest] public IEnumerator M1603_TitleSelection(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            var demo=Object.FindFirstObjectByType<DemoShell>();
            var kb=InputSystem.AddDevice<Keyboard>("TrialKeys");
            try{
                int attempt=demo.run.Attempt;
                Assert.IsTrue(demo.Title);Assert.AreEqual(0,demo.SelectedRoute);
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Digit2));yield return null;
                Assert.AreEqual(1,demo.SelectedRoute);Assert.AreEqual(attempt,demo.run.Attempt);
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Enter));yield return null;
                Assert.IsFalse(demo.Title);Assert.AreEqual(16023,demo.run.Seed);
                Assert.AreEqual(0,demo.run.Build.Owned.Count);
                Assert.AreEqual(100,demo.run.room.HP.Current);
            }finally{InputSystem.RemoveDevice(kb);}
        }
        [UnityTest] public IEnumerator M1604_Retry(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            var director=Object.FindFirstObjectByType<DemoShell>().run;
            director.clock.manual=true;
            director.NewRun(TrialRoutes.Seed(2));
            director.SendMessage("Reward");
            var original=director.Offers;
            Assert.IsTrue(director.Choose(System.Array.IndexOf(original,Relic.Bolt)));
            director.Travel();director.SendMessage("Reward");
            CollectionAssert.Contains(director.Offers,Relic.Haste);
            director.SendMessage("Lose");Assert.IsTrue(director.Retry());
            Assert.AreEqual(16014,director.Seed);Assert.AreEqual(0,director.Build.Owned.Count);
            director.SendMessage("Reward");CollectionAssert.AreEqual(original,director.Offers);
        }
    }
}
