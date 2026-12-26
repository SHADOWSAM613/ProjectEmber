using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class EmberFocusTests {
        RunDirector director;
        [UnitySetUp] public IEnumerator Setup(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            director=Object.FindFirstObjectByType<DemoShell>().run;
            director.clock.manual=true;director.NewRun(16023);
        }
        [UnityTest] public IEnumerator M2503_ResumeOnlyOnCommand(){
            director.Stagecraft.SetPrint(Vector3.zero);director.Stagecraft.Contact(11);
            Assert.IsTrue(EmberLayout.Suspend(director,false,false,false));
            director.ResolveEffects(.7f);yield return null;
            Assert.IsFalse(EmberLayout.Suspend(director,true,false,false));
            Assert.IsFalse(EmberLayout.Suspend(director,false,false,false));
            Assert.AreEqual(RunMode.Paused,director.Mode);
            Assert.AreEqual(.5f,director.Stagecraft.Delay,.001f);
            director.Pause();Assert.AreEqual(RunMode.Battle,director.Mode);
            Assert.AreEqual(1,director.Stagecraft.Tickets);
        }
        [Test] public void M2504_NonCombat(){
            Assert.IsFalse(EmberLayout.Suspend(director,false,true,false));
            Assert.IsFalse(EmberLayout.Suspend(director,false,false,true));
            Assert.AreEqual(RunMode.Battle,director.Mode);
            director.SendMessage("Reward");Assert.AreEqual(RunMode.Pick,director.Mode);
            Assert.IsFalse(EmberLayout.Suspend(director,false,false,false));
            Assert.AreEqual(RunMode.Pick,director.Mode);
        }
    }
}
