using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests
{
    public sealed class M7ArtTests
    {
        [Test] public void M701_FlatGeometry(){
            for(int i=0;i<7;i++){
                Mesh m=i<5?ForgeMesh.Actor(i):i==5?ForgeMesh.Blade():ForgeMesh.Tower();
                try{
                    Assert.AreEqual(4,m.subMeshCount);
                    Assert.Less(m.vertexCount,4800);
                    for(int j=0;j<4;j++)Assert.Greater(m.GetTriangles(j).Length,0);
                    foreach(var n in m.normals)Assert.IsTrue(n.sqrMagnitude>.9f);
                    if(i<5){Assert.GreaterOrEqual(m.bounds.min.y,-.001f);Assert.Less(m.bounds.max.y,2.21f);}
                }finally{Object.DestroyImmediate(m);}
            }
        }
        [Test] public void M702_SweepQueue(){
            var shader=Resources.Load<Shader>("EmberSweep");
            Assert.IsNotNull(shader);Assert.AreEqual("Ember/AshSweep",shader.name);
            Assert.AreEqual(2960,shader.renderQueue);
        }
    }
}
