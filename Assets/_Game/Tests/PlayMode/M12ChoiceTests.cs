using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ember.Tests {
    public sealed class M12ChoiceTests {
        RunDirector run;
        [UnitySetUp] public IEnumerator StartFixture(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(-20381);
        }
        string[] Route(){
            var history=new List<string>();
            for(int i=0;i<5;i++){
                run.SendMessage("Reward");
                history.Add(string.Join("+",run.Offers));
                Assert.IsTrue(run.Choose(i%3));run.Travel();
            }
            run.SendMessage("Reward");Assert.AreEqual(RunMode.Won,run.Mode);
            return history.ToArray();
        }
        [Test] public void M1201_ReplayAllOffers(){
            Assert.IsFalse(run.Retry());Assert.IsFalse(run.CanInspect);
            var first=Route();Assert.IsTrue(run.CanInspect);
            Assert.IsTrue(run.Retry());Assert.AreEqual(-20381,run.Seed);
            Assert.AreEqual(0,run.Build.Owned.Count);Assert.AreEqual(1,run.Stage);
            Assert.IsTrue(run.Record.Empty);Assert.AreEqual(100,run.room.HP.Current);
            CollectionAssert.AreEqual(first,Route());
        }
        [UnityTest] public IEnumerator M1202_InspectDoorAndPause(){
            var kb=InputSystem.AddDevice<Keyboard>("InspectKeys");
            try{
                run.SendMessage("Reward");Assert.IsTrue(run.Choose(0));
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Tab,Key.E));yield return null;
                run.ReadControls();Assert.IsTrue(run.Inspecting);Assert.AreEqual(RunMode.Door,run.Mode);
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Escape));yield return null;
                run.ReadControls();Assert.IsFalse(run.Inspecting);Assert.AreEqual(RunMode.Door,run.Mode);
                run.Travel();run.Pause();
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Tab));yield return null;
                run.ReadControls();Assert.IsTrue(run.Inspecting);
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.R));yield return null;
                run.ReadControls();Assert.AreEqual(RunMode.Paused,run.Mode);
                Assert.AreEqual(1,run.Build.Owned.Count);
                run.NewRun(9);Assert.IsFalse(run.Inspecting);
            }finally{InputSystem.RemoveDevice(kb);}
        }
    }
}
