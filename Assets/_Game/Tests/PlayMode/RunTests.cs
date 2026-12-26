using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class RunTests
    {
        RunDirector run;
        RoomController r;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberRun");yield return null;yield return null;
            run=Object.FindFirstObjectByType<RunDirector>();r=run.room;
            run.clock.manual=true;run.NewRun(501);
        }
        void Hit(Health h,int amount,string key="isolated"){
            Assert.IsTrue(h.TryApplyDamage(new DamageInfo(r.player.gameObject,1,key,amount,h.transform.position,Vector3.forward)));
        }
        void Complete(){
            for(int i=0;i<r.definition.waves.Length;i++){
                r.Step(.81f);Assert.AreEqual(ArenaState.Fighting,r.State);
                foreach(var e in r.Enemies)Hit(e.life,999);
                r.Step(.01f);
                if(i<r.definition.waves.Length-1)r.Step(2.01f);
            }
            Assert.AreEqual(RunMode.Pick,run.Mode);
        }
        [Test] public void D04_FiveRooms(){
            int[] totals={7,11,11,13,20};
            for(int i=0;i<5;i++){
                Assert.AreEqual(i+1,run.Stage);Complete();
                Assert.AreEqual(totals[i],r.Spawned);
                Assert.AreEqual(3,run.Offers.Distinct().Count());
                Assert.IsTrue(run.Choose(i%3));Assert.IsFalse(run.Choose(0));
                Assert.AreEqual(i+1,run.Build.Owned.Count);
                run.Travel();
            }
            Assert.AreEqual(RunMode.Won,run.Mode);Assert.AreEqual(62,run.Kills);
            run.NewRun(99);Assert.AreEqual(0,run.Build.Owned.Count);Assert.AreEqual(100,r.HP.Current);
        }
        [Test] public void D05_PersistPauseAndDeath(){
            Hit(r.HP,23);Complete();
            r.player.Combat.CarryCooldown(3.125f);
            float old=r.GameTime;run.clock.Advance(default,2);Assert.AreEqual(old,r.GameTime);
            int k=System.Array.FindIndex(run.Offers,x=>x!=Relic.Heart);
            run.Choose(k);run.Travel();
            Assert.AreEqual(77,r.HP.Current);Assert.AreEqual(3.125f,r.player.Combat.HeavyRemaining);
            run.Pause();run.clock.Advance(default,2);Assert.AreEqual(0,r.GameTime);run.Pause();
            Hit(r.HP,100);r.Step(.01f);Assert.AreEqual(RunMode.Lost,run.Mode);
            run.NewRun(501);Assert.AreEqual(100,r.HP.Current);Assert.AreEqual(100,r.HP.Max);
            Assert.AreEqual(0,r.player.Combat.HeavyRemaining);Assert.AreEqual(0,run.Kills);
        }
        [Test] public void D06_FireChainAndHeal(){
            run.Build.Take(Relic.Burn);run.Build.Take(Relic.Blast);run.Build.Take(Relic.Leech);
            r.Step(.81f);Hit(r.HP,20);
            var a=r.Enemies[0];var b=r.Enemies[1];
            a.transform.position=Vector3.forward;b.transform.position=Vector3.right;
            Hit(a.life,56,"Light1");run.ResolveEffects(.5f);
            Assert.AreEqual(0,a.life.Current);Assert.AreEqual(35,b.life.Current);Assert.AreEqual(83,r.HP.Current);
            run.ResolveEffects(1);Assert.AreEqual(35,b.life.Current);
        }
        [Test] public void D07_LiveSwing(){
            run.Build.Take(Relic.Bolt);run.Build.Take(Relic.Haste);run.Build.Take(Relic.Blade);
            r.Step(.81f);var pc=r.player.Combat;
            pc.HitStop.Enabled=false;
            var e=r.Enemies[0];e.transform.position=Vector3.forward;Physics.SyncTransforms();
            for(int i=0;i<3;i++){
                Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
                Assert.AreEqual(.38f/1.15f,pc.CurrentAttack.TotalDuration,.0001f);
                if(i==2)e.life.ResetToFull();
                pc.Advance(.4f,Vector3.forward);run.ResolveEffects(.01f);
            }
            Assert.AreEqual(21,e.life.Current);Assert.AreEqual(20,pc.Attacks[0].Damage);
        }
        [Test] public void D08_HeartAndReset(){
            int i=-1;
            for(int seed=0;seed<64&&i<0;seed++){
                run.NewRun(seed);Complete();i=System.Array.IndexOf(run.Offers,Relic.Heart);
            }
            Assert.IsTrue(run.Choose(i));Assert.AreEqual(125,r.HP.Current);run.Travel();Assert.AreEqual(125,r.HP.Max);
            run.NewRun(1);Assert.AreEqual(100,r.HP.Max);Assert.AreEqual(100,r.HP.Current);
        }
    }
}
