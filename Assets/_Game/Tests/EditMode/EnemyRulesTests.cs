using UnityEditor;
using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests
{
    public class EnemyRulesTests
    {
        [TestCase("Acolyte",60,.35f,3.2f,10,.55f,.12f,.85f,2f)]
        [TestCase("Archer",40,.32f,2.7f,8,.75f,0,1.35f,20f)]
        [TestCase("Guardian",180,.55f,2.1f,18,1f,.60f,1.30f,6f)]
        public void C01_EnemySpec(string name,int hp,float radius,float speed,int damage,float windup,float active,float recovery,float range)
        {
            var d=AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Settings/Enemies/"+name+".asset");
            Assert.IsNotNull(d);Assert.AreEqual(hp,d.hp);Assert.AreEqual(radius,d.radius);Assert.AreEqual(speed,d.speed);
            Assert.AreEqual(damage,d.primary.damage);Assert.AreEqual(windup,d.primary.windup);
            Assert.AreEqual(active,d.primary.active);Assert.AreEqual(recovery,d.primary.recovery);Assert.AreEqual(range,d.primary.range);
            var e=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/"+name+".prefab").GetComponent<EnemyBrain>();
            Assert.AreSame(d,e.data);Assert.AreEqual(2,e.GetComponentsInChildren<SphereCollider>().Length);
            if(name=="Guardian"){
                Assert.AreEqual(16,d.secondary.damage);Assert.AreEqual(.9f,d.secondary.windup);
                Assert.AreEqual(.15f,d.secondary.active);Assert.AreEqual(1.4f,d.secondary.recovery);
                Assert.AreEqual(3.2f,d.secondary.range);Assert.AreEqual(5f,d.primary.cooldown);
            }
        }
        [Test] public void C03_SectorLimits(){
            Assert.IsTrue(EnemyAttack.InSector(Vector3.forward*2,Vector3.forward,2,45));
            Assert.IsFalse(EnemyAttack.InSector(Vector3.right,Vector3.forward,2,45));
            Assert.IsFalse(EnemyAttack.InSector(Vector3.back*3.21f,Vector3.forward,3.2f,180));
        }
        [Test] public void C04_SweepAcrossEntirePlayer(){
            Assert.AreEqual(0,EnemyMotor.SegmentDistance(Vector3.zero,Vector3.left*4,Vector3.right*4),.00001);
        }
    }
}
