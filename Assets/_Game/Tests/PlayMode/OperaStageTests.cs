using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class OperaStageTests {
        [UnityTest] public IEnumerator M2003_RenderOnly(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            var run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(16023);
            var art=run.GetComponent<OperaStage>();Assert.NotNull(art);
            Assert.AreEqual(ForgeBody(),art.HeroVertices);
            Vector3 p=new Vector3(1,0,2);
            Assert.IsTrue(run.Stagecraft.SetPrint(p));yield return null;
            Assert.IsTrue(art.Open);Assert.Less((art.Ground-p-Vector3.up*.113f).magnitude,.001f);
            var paper=art.transform.Find("OperaPaper");
            Assert.AreEqual(3,paper.childCount);Assert.AreEqual(0,paper.GetComponentsInChildren<Collider>(true).Length);
            var arm=paper.Find("Fold2");var rotation=arm.localRotation;
            run.Stagecraft.Advance(.42f);yield return null;
            Assert.Greater(Quaternion.Angle(rotation,arm.localRotation),70);
            run.Pause();yield return null;Assert.IsFalse(art.Open);
            run.Pause();yield return null;Assert.IsTrue(art.Open);
            run.Stagecraft.ClearBoard();yield return null;Assert.IsFalse(art.Open);
            run.Stagecraft.SetPrint(p);yield return null;Assert.IsTrue(art.Open);
            run.NewRun(16014);yield return null;Assert.IsFalse(art.Open);Assert.AreEqual(0,art.Dirty);
            Assert.IsTrue(run.Benefits.Empty);Assert.AreEqual(0,run.Stagecraft.Tickets);
        }
        static int ForgeBody(){
            var m=ForgeMesh.Actor(4,0);
            try{return m.vertexCount;}finally{Object.DestroyImmediate(m);}
        }
    }
}
