using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class OperaMeshTests {
        [Test] public void M2001_MeshBudget(){
            int[] expected={2208,2448,2496,2832,3792,888,264,360,480,984};
            for(int i=0;i<expected.Length;i++){
                Mesh m=i<5?ForgeMesh.Actor(i):i<8?ForgeMesh.Effigy(i-5):i==8?ForgeMesh.Blade():ForgeMesh.Tower();
                try{
                    Assert.AreEqual(expected[i],m.vertexCount);
                    Assert.AreEqual(4,m.subMeshCount);
                    foreach(var n in m.normals)Assert.Greater(n.sqrMagnitude,.9f);
                }finally{Object.DestroyImmediate(m);}
            }
        }
        [Test] public void M2002_Arm(){
            Assert.AreEqual(-56f,OperaStage.Sweep(0),.001f);
            Assert.AreEqual(45f,OperaStage.Sweep(1),.001f);
            Assert.Less(OperaStage.Sweep(.25f),OperaStage.Sweep(.75f));
        }
    }
}
