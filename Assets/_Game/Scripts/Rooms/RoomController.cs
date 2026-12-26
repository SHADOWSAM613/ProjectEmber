using System;
using System.Collections.Generic;
using UnityEngine;
namespace Ember
{
    public enum ArenaState { Ready, Spawning, Fighting, Intermission, Cleared, Failed }
    public sealed class RoomController:MonoBehaviour
    {
        public RoomDefinition definition;
        public PlayerController player;
        public CameraFollow follow;
        public EnemySpawner spawner;
        public ArenaState State {get;private set;}
        public int RunId {get;private set;}
        public int WaveIndex {get;private set;}
        public float GameTime {get;private set;}
        public int AliveCount=>live.Count;
        public int Spawned {get;private set;}
        public int ClearedWaves {get;private set;}
        public bool Ended=>State==ArenaState.Failed||State==ArenaState.Cleared;
        public Health HP=>player.Combat.Health;
        public readonly List<EnemyBrain> Enemies=new List<EnemyBrain>();
        public readonly List<EmberBolt> Bolts=new List<EmberBolt>();
        readonly HashSet<int> live=new HashSet<int>();
        public event Action<int> WaveCleared;
        public event Action RoomCleared,PlayerDefeated;
        public event Action<string> RoomLog,CombatLog;
        public event Action<string,EnemyBrain> ActionObserved;
        float left;
        Camera view;
        void Awake(){player.AutoTick=false;view=follow.GetComponent<Camera>();}
        public RunDirector Run {get;set;}
        void Start(){if(Run)Run.NewRun();else BeginRoom();}
        void OnDestroy(){ClearActors();}
        public bool OnScreen(Vector3 pos){
            var p=view.WorldToViewportPoint(EnemyMotor.Chest(pos));
            return p.z>0&&p.x>.02f&&p.x<.98f&&p.y>.04f&&p.y<.96f;
        }
        public void BeginRoom()=>Restart();
        public void Restart()=>LoadRoom(false);
        public void LoadRoom(bool carry){
            float cd=player.Combat.HeavyRemaining;
            RunId++;State=ArenaState.Ready;WaveIndex=1;Spawned=ClearedWaves=0;GameTime=0;
            ClearActors();if(!carry)HP.ResetToFull();player.ResetForLab(Vector3.zero,Quaternion.identity);
            if(carry) player.Combat.CarryCooldown(cd);
            player.Combat.HitFeedback?.ResetFeedback();follow.SnapToTarget();
            StartWave();
        }
        void StartWave(){
            State=ArenaState.Spawning;left=definition.spawnDelay;
            spawner.Prepare(definition.waves[WaveIndex-1],player.transform.position);
            Log("telegraph");
        }
        public void Register(EnemyBrain e){
            // Local collision pairs only. Do not change global project physics settings.
            Physics.IgnoreCollision(e.body,player.Motor.Controller,true);
            foreach(var other in Enemies)if(other.body.enabled && other.gameObject.activeInHierarchy)
                Physics.IgnoreCollision(e.body,other.body,true);
            Spawned++;live.Add(Spawned);Enemies.Add(e);e.Initialize(this,Spawned);
            if(Run) Run.Bind(e);
            Record("spawn",e);
        }
        public void Remove(EnemyBrain e,int generation){
            if(generation!=RunId||!live.Remove(e.Id))return;
            Record("death",e);
        }
        void ClearBolts(){
            foreach(var b in Bolts)if(b){b.gameObject.SetActive(false);Destroy(b.gameObject);}
            Bolts.Clear();
        }
        void ClearActors(){
            if(spawner)spawner.Clear();
            foreach(var e in Enemies)if(e){e.gameObject.SetActive(false);Destroy(e.gameObject);}
            Enemies.Clear();live.Clear();ClearBolts();
        }
        public void Fire(EnemyBrain source){
            var b=Instantiate(spawner.bolt);
            b.Launch(this,source.Id,source.Serial,source.Position,source.Facing,source.Skill);
            Bolts.Add(b);
        }
        public void StrikePlayer(int id,int serial,Strike s,Vector3 dir){
            if(Ended||!HP.IsAlive)return;
            int before=HP.Current;
            var from=Enemies.Find(e=>e.Id==id);
            var info=new DamageInfo(from?from.gameObject:gameObject,serial,s.type.ToString(),ForgeRules.Incoming(s.damage,Run && Run.Challenge),player.transform.position,dir);
            bool applied=HP.TryApplyDamage(info);
            CombatLog?.Invoke(FormattableString.Invariant($"{RunId},{Time.frameCount},{GameTime:F5},{WaveIndex},{id},{serial},{s.type},hit,player,{before-HP.Current},{HP.Current},{(applied?"":"immune")}"));
        }
        public void Record(string kind,EnemyBrain e){
            CombatLog?.Invoke(FormattableString.Invariant($"{RunId},{Time.frameCount},{GameTime:F5},{WaveIndex},{e.Id},{e.Serial},{e.Skill.type},{kind},player,0,{e.life.Current},"));
            ActionObserved?.Invoke(kind,e);
        }
        public void LogHit(int target,int swing,string action,int damage,int hp,string reason){
            CombatLog?.Invoke(FormattableString.Invariant($"{RunId},{Time.frameCount},{GameTime:F5},{WaveIndex},player,{swing},{action},hit,{target},{damage},{hp},{reason}"));
        }
        void Log(string kind)=>RoomLog?.Invoke(FormattableString.Invariant($"{RunId},{GameTime:F5},{WaveIndex},{spawner.Pending},{live.Count},{Spawned},{ClearedWaves},{State},{kind},{HP.Current}"));
        void Defeat(){
            State=ArenaState.Failed;spawner.Clear();ClearBolts();
            foreach(var e in Enemies)if(e.life.IsAlive)e.Stop();
            Log("defeat");PlayerDefeated?.Invoke();
        }
        public void Step(float dt){
            if(Ended||dt<=0)return;
            GameTime+=dt;
            if(!HP.IsAlive){Defeat();return;}
            if(State==ArenaState.Spawning){
                left-=dt;
                if(left<=.00001f){
                    if(!spawner.SpawnWave(this)){left=definition.spawnDelay;return;}
                    State=ArenaState.Fighting;Log("spawned");
                }
                return;
            }
            if(State==ArenaState.Intermission){
                left-=dt;if(left<=.00001f){WaveIndex++;StartWave();}
                return;
            }
            if(State!=ArenaState.Fighting)return;
            if(Run)Run.ResolveEffects(dt);
            if(live.Count==0 && spawner.Pending==0){
                ClearedWaves++;ClearActors();
                bool final=WaveIndex==definition.waves.Length;
                State=final?ArenaState.Cleared:ArenaState.Intermission;
                left=definition.breakTime;Log("waveClear");WaveCleared?.Invoke(WaveIndex);
                if(final){Log("victory");RoomCleared?.Invoke();}
                return;
            }
            for(int i=Bolts.Count-1;i>=0&&HP.IsAlive;i--){
                var b=Bolts[i];
                if(!b.Step(dt)){b.gameObject.SetActive(false);Destroy(b.gameObject);Bolts.RemoveAt(i);}
            }
            foreach(var e in Enemies){
                if(!HP.IsAlive)break;
                if(e.life.IsAlive)e.Tick(dt);
            }
            if(!HP.IsAlive)Defeat();
        }
    }
}
