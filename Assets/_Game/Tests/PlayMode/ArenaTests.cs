using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ember.Tests
{
    public sealed class ArenaTests
    {
        RoomController room;
        ArenaClock clock;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("ArenaTest");
            yield return null;yield return null;
            room=Object.FindFirstObjectByType<RoomController>();
            clock=room.GetComponent<ArenaClock>();clock.manual=true;
            room.Restart();room.player.Combat.HitStop.Enabled=false;
        }
        EnemyBrain Alone(int index,Vector3 p){
            room.Restart();room.Step(.81f);
            foreach(var other in room.Enemies)other.Stop();
            var e=Object.Instantiate(room.spawner.prefabs[index],p,Quaternion.identity);
            room.Register(e);Physics.SyncTransforms();return e;
        }
        void Run(EnemyBrain e,int frames){for(int i=0;i<frames;i++)e.Tick(.01f);}
        static void Kill(Health h)=>h.TryApplyDamage(new DamageInfo(null,1,"isolation",1000,Vector3.zero,Vector3.forward));
        [Test] public void C01_Load(){
            Assert.IsNull(Object.FindFirstObjectByType<CombatLab>());
            Assert.IsNull(Object.FindFirstObjectByType<TrainingDummy>());
            Assert.AreEqual(1,Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length);
            Assert.IsFalse(room.player.AutoTick);Assert.AreEqual(100,room.HP.Current);
        }
        [Test] public void C02_SwordHitsOncePerEnemy(){
            for(int k=0;k<3;k++){
                var e=Alone(k,Vector3.forward*1.4f);
                int deaths=0;e.life.Died+=()=>deaths++;
                var pc=room.player.Combat;
                int[] expected=k==0?new[]{40,15,0}:k==1?new[]{20,0}:new[]{160,135,95,75,50,10,0};
                for(int j=0;j<expected.Length;j++){
                    var d=pc.Attacks[j%3];pc.Detector.BeginSwing(101+j);
                    for(int t=0;t<4;t++)pc.Detector.Sample(Vector3.zero,Vector3.forward,d);
                    pc.Detector.EndSwing();
                    Assert.AreEqual(expected[j],e.life.Current);
                }
                Assert.AreEqual(1,deaths);
            }
        }
        [Test] public void C03_LockedAndInterruptible(){
            var e=Alone(0,Vector3.forward*1.4f);
            e.Begin(e.data.primary,Vector3.back);Run(e,54);Assert.AreEqual(100,room.HP.Current);
            Run(e,15);Assert.AreEqual(90,room.HP.Current);
            e=Alone(0,Vector3.forward);e.Begin(e.data.primary,Vector3.back);
            room.player.ResetForLab(Vector3.right*1.6f,Quaternion.identity);Run(e,70);Assert.AreEqual(100,room.HP.Current);
            e=Alone(2,Vector3.forward*2);e.Begin(e.data.secondary,Vector3.back);
            Run(e,89);Assert.AreEqual(100,room.HP.Current);Run(e,20);Assert.AreEqual(84,room.HP.Current);
            e=Alone(2,Vector3.forward*3.21f);e.Begin(e.data.secondary,Vector3.back);Run(e,110);Assert.AreEqual(100,room.HP.Current);
            e=Alone(0,Vector3.forward);e.Begin(e.data.primary,Vector3.back);Kill(e.life);Run(e,75);Assert.AreEqual(100,room.HP.Current);
            Assert.IsFalse(EnemyMotor.Visible(new Vector3(5,0,1.8f),new Vector3(5,0,4.2f)));
        }
        [Test] public void C04_Projectile(){
            var e=Alone(1,Vector3.forward*6);
            e.Begin(e.data.primary,Vector3.back);Run(e,75);Assert.AreEqual(1,room.Bolts.Count);
            var b=room.Bolts[0];Assert.IsTrue(b.Step(.6f));Assert.IsFalse(b.Step(.30f));Assert.AreEqual(92,room.HP.Current);
            b.Launch(room,1,2,new Vector3(5,0,1),Vector3.forward,e.data.primary);
            Assert.IsFalse(b.Step(.30f));Assert.AreEqual(92,room.HP.Current);
            b.Launch(room,1,3,Vector3.left*12,Vector3.right,e.data.primary);
            room.player.ResetForLab(Vector3.forward*5,Quaternion.identity);Assert.IsFalse(b.Step(2.5f));
            e=Alone(1,Vector3.forward*2);Run(e,20);Assert.Greater(e.Position.z,2);
            e=Alone(1,Vector3.forward*11);Run(e,20);Assert.Less(e.Position.z,11);
        }
        [Test] public void C05_Charge(){
            var e=Alone(2,Vector3.forward*4);e.Begin(e.data.primary,Vector3.back);Run(e,162);
            Assert.AreEqual(6,e.Travel,.03);Assert.AreEqual(82,room.HP.Current);
            Assert.Greater(e.ChargeCooldown,3.3f);
            e=Alone(2,new Vector3(5,0,0));e.Begin(e.data.primary,Vector3.forward);Run(e,165);
            Assert.Less(e.Position.z,1.6f);Assert.AreEqual(BrainState.Recovery,e.State);
            e=Alone(2,Vector3.forward*4);e.Begin(e.data.primary,Vector3.back);
            room.player.ResetForLab(Vector3.right*2,Quaternion.identity);Run(e,165);Assert.AreEqual(100,room.HP.Current);
        }
        [Test] public void C06_PathAndCrowd(){
            for(int i=0;i<3;i++){
                var e=Alone(i,new Vector3(7.5f,0,4.5f));
                for(int n=0;n<1000 && e.Serial==0;n++)e.Tick(.01f);
                Assert.Greater(e.Serial,0,"pillar "+i);
            }
            room.Restart();room.Step(.81f);
            foreach(var p in new[]{Vector3.left*5,Vector3.right*5,Vector3.forward*5}){
                var e=Object.Instantiate(room.spawner.prefabs[0],p,Quaternion.identity);room.Register(e);
            }
            var overlap=new int[6,6];
            for(int f=0;f<1000;f++){
                room.HP.ResetToFull();
                foreach(var e in room.Enemies)e.Tick(.01f);
                for(int i=0;i<6;i++)for(int j=0;j<i;j++){
                    bool near=Vector3.Distance(room.Enemies[i].Position,room.Enemies[j].Position)<.3f;
                    overlap[i,j]=near?overlap[i,j]+1:0;
                    Assert.LessOrEqual(overlap[i,j],50);
                }
            }
        }
        [Test] public void C07_Timing(){
            foreach(int fps in new[]{30,60,120}){
                var e=Alone(0,Vector3.forward*1.5f);e.Begin(e.data.primary,Vector3.back);
                for(int i=0;i<fps;i++)clock.Advance(default,1f/fps);
                Assert.AreEqual(90,room.HP.Current);Assert.AreEqual(1,e.Serial);
            }
            foreach(float at in new[]{.179f,.180f}){
                var e=Alone(1,Vector3.forward);room.player.Dodge.TryStart(Vector3.forward,Vector3.forward);
                room.player.Dodge.Advance(at);
                e.Begin(e.data.primary,Vector3.back);room.Fire(e);
                var b=room.Bolts[0];b.Launch(room,2,3,Vector3.forward,Vector3.back,e.data.primary);
                Assert.IsFalse(b.Step(.2f));Assert.AreEqual(at<.18f?100:92,room.HP.Current);
            }
            var archer=Alone(1,Vector3.forward*6);
            archer.Begin(archer.data.primary,Vector3.back);room.Fire(archer);
            var stop=room.player.Combat.HitStop;stop.Enabled=true;stop.Request(.055f);
            float t=room.GameTime;var pos=room.Bolts[0].transform.position;
            clock.Advance(default,.05f);Assert.AreEqual(t,room.GameTime,.0001);
            Assert.AreEqual(pos,room.Bolts[0].transform.position);Assert.AreEqual(.75f,archer.Left,.0001);
            clock.Advance(default,.025f);Assert.AreEqual(t+.02f,room.GameTime,.0001);
        }
        [Test] public void C08_Waves(){
            int waves=0,won=0;
            room.WaveCleared+=_=>waves++;room.RoomCleared+=()=>won++;
            for(int w=1;w<=3;w++){
                Assert.AreEqual(ArenaState.Spawning,room.State);
                room.Step(.81f);Assert.AreEqual(w==1?3:4,room.AliveCount);
                if(w==2){var a=room.Enemies.Last();a.Begin(a.data.primary,Vector3.forward);room.Fire(a);}
                foreach(var e in room.Enemies)Kill(e.life);
                room.Step(.01f);Assert.AreEqual(0,room.Bolts.Count);
                room.Step(2.05f);
            }
            Assert.AreEqual(11,room.Spawned);Assert.AreEqual(3,waves);Assert.AreEqual(1,won);
            room.Restart();room.player.ResetForLab(room.spawner.Point(0),Quaternion.identity);room.Step(.81f);
            Assert.AreEqual(ArenaState.Spawning,room.State);
            Assert.GreaterOrEqual(Vector3.Distance(room.spawner.Point(0),room.player.transform.position),4);
        }
        [Test] public void C09_RestartAndDeath(){
            int lost=0,won=0;room.PlayerDefeated+=()=>lost++;room.RoomCleared+=()=>won++;
            room.Step(.81f);foreach(var e in room.Enemies)Kill(e.life);
            Kill(room.HP);room.Step(.01f);room.Step(5);
            Assert.AreEqual(1,lost);Assert.AreEqual(0,won);Assert.AreEqual(ArenaState.Failed,room.State);
            for(int i=0;i<10;i++){
                room.Restart();Assert.AreEqual(100,room.HP.Current);Assert.AreEqual(0,room.AliveCount);
                Assert.AreEqual(0,room.Bolts.Count);Assert.AreEqual(3,room.spawner.Pending);
                if(i%3>0)room.Step(.81f);
                if(i%3==2){foreach(var e in room.Enemies)Kill(e.life);room.Step(.01f);}
            }
        }
    }
}
