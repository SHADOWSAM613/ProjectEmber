using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests
{
    public sealed class M8PoseTests
    {
        [Test] public void M801_AllTrianglesAssignedExactlyOnce(){
            for(int i=0;i<5;i++){
                var full=ForgeMesh.Actor(i);
                int count=full.vertexCount;
                Object.DestroyImmediate(full);
                for(int part=0;part<(i==4?7:6);part++){
                    var section=ForgeMesh.Actor(i,part);
                    try{Assert.Greater(section.vertexCount,0);count-=section.vertexCount;}
                    finally{Object.DestroyImmediate(section);}
                }
                Assert.AreEqual(0,count);
            }
        }
        [Test] public void M802_BoundariesAndDirection(){
            for(int i=0;i<4;i++){
                var start=EmberPose.Swing(i,0,.3f,.15f,.35f);
                var before=EmberPose.Swing(i,.29999f,.3f,.15f,.35f);
                var release=EmberPose.Swing(i,.30f,.3f,.15f,.35f);
                var end=EmberPose.Swing(i,.81f,.3f,.15f,.35f);
                Assert.AreEqual(Vector3.zero,start.spine);
                Assert.Less((before.spine-release.spine).magnitude,.01f);
                Assert.Less((before.blade-release.blade).magnitude,.05f);
                Assert.AreEqual(i==1,release.spine.y>0);
                Assert.Less(end.spine.magnitude,.001f);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(end.blade),Quaternion.identity),.1f);
            }
            foreach(MoveType kind in System.Enum.GetValues(typeof(MoveType))){
                var s=new Strike(kind,1,.5f,.2f,.4f,1,1);
                var loaded=EmberPose.Threat(kind,BrainState.Windup,0,s);
                Assert.Greater(loaded.spine.magnitude,10);
                Assert.AreEqual(Vector3.zero,EmberPose.Threat(kind,BrainState.Recovery,0,s).spine);
            }
        }
    }
}
