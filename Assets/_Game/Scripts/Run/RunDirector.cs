using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Ember
{
    public enum RunMode { Battle, Pick, Door, Paused, Won, Lost }
    public sealed class RunDirector:MonoBehaviour
    {
        public RoomController room;
        public ArenaClock clock;
        public RoomDefinition[] stages;
        public RelicDefinition[] library;
        public RunMode Mode {get;private set;}
        public RunBuild Build {get;private set;}
        public Relic[] Offers {get;private set;}=Array.Empty<Relic>();
        public bool InFinal=>stages.Length==6 && Stage==6;
        public int Stage {get;private set;}
        public int Seed {get;private set;}
        public int Attempt {get;private set;}
        public int Kills {get;private set;}
        public float Seconds {get;private set;}
        public int LastChoiceFrame {get;private set;}=-1;
        public RelicReport Benefits {get;private set;}=new RelicReport();
        public BattleRecord Record {get;private set;}=new BattleRecord();
        void RecordHit(string row){
            Record.Observe(row);
            if(Mode==RunMode.Battle && Build!=null && Build.Has(Relic.Shade) &&
               row.Contains(",hit,player,") && row.EndsWith(",immune",StringComparison.Ordinal) &&
               Stagecraft.Parry())Trace("parry");
        }
        public HitTotals Totals {get;}=new HitTotals();
        public string Pulse {get;private set;}="";
        public float PulseUntil {get;private set;}
        public event Action<string> Audit;
        public event Action<string,Vector3,Vector3,int,int> RelicVisual;
        System.Random random;
        bool boltReady;
        public bool Challenge {get;set;}
        public readonly ShadowStage Stagecraft=new ShadowStage();
        public int MarkCount=>Stagecraft.Waiting?1:0;
        ContactMarks marks;
        readonly AttackData[] attacks=new AttackData[4];
        Vector3 Feet=>EnemyMotor.Flat(room.player.transform.position);
        public event Action<string> PlayTrace;
        void Trace(string action,int n=0){
            PlayTrace?.Invoke($"{Attempt},{room.RunId},{Time.frameCount},{action},{n},{Stagecraft.Tickets},{Stagecraft.Pledged}");
        }
        void Roll(){
            if(Mode!=RunMode.Battle)return;
            Stagecraft.Roll(Feet);Trace("roll");
        }
        public bool Pledge(){
            if(Mode!=RunMode.Battle||Build==null||!Stagecraft.Pledge())return false;
            Trace("pledge",Stagecraft.Pledged);return true;
        }
        void Awake()
        {
            room.CombatLog+=RecordHit;room.Run=this;room.player.Combat.Run=this;
            if(GetComponent<RunPanel>()){
                gameObject.AddComponent<RelicDisplay>().Bind(this);
                marks=gameObject.AddComponent<ContactMarks>();marks.Bind(this);
            }
            room.RoomCleared+=Reward;room.PlayerDefeated+=Lose;room.WaveCleared+=ClearWave;
            for(int i=0;i<4;i++)attacks[i]=Instantiate(room.player.Combat.Attacks[i]);
        }
        void OnDestroy(){
            if(Build!=null)Build.Rolled-=Roll;
            if(room){
                room.CombatLog-=RecordHit;room.RoomCleared-=Reward;room.PlayerDefeated-=Lose;room.WaveCleared-=ClearWave;
                if(room.player&&room.player.Combat)room.player.Combat.Run=null;
                room.Run=null;
            }
            foreach(var d in attacks)if(d)Destroy(d);
        }
        internal Func<int> AuditSeed;
        public void NewRun()=>NewRun(AuditSeed!=null?AuditSeed():unchecked(Environment.TickCount+Attempt*7919));
        public void NewRun(int seed)
        {
            Benefits=new RelicReport();RefreshUsed=false;refreshFrame=-1;Inspecting=false;Record=new BattleRecord();Seed=seed;Attempt++;Seconds=0;Stage=1;Kills=0;random=new System.Random(seed);
            if(Build!=null)Build.Rolled-=Roll;
            Build=new RunBuild();Build.Rolled+=Roll;Stagecraft.Reset();Trace("reset");Offers=Array.Empty<Relic>();
            room.HP.ConfigureMaxHp(100,room.player.Dodge);
            Enter(false);
        }
        void Enter(bool carry)
        {
            Record.FlashUntil=-1;ClearWave(0);Build.EnterRoom();Totals.Reset();Pulse="";boltReady=false;
            Mode=RunMode.Battle;room.definition=stages[Stage-1];
            room.LoadRoom(carry);if(InFinal)room.HP.Heal(40);Log("enter");
        }
        void ClearWave(int wave){Stagecraft.ClearBoard();boltReady=false;if(marks)marks.Clear();}
        void Reward()
        {
            if(Mode!=RunMode.Battle)return;
            if(InFinal){Mode=RunMode.Won;Log("won");return;}
            Offers=Build.Roll(random);Mode=RunMode.Pick;
            Log("offer-"+string.Join("+",Offers));
        }
        void Lose(){Mode=RunMode.Lost;ClearWave(0);Log("lost");}
        public bool RefreshUsed {get;private set;}
        int refreshFrame=-1;
        public bool CanRefresh=>Mode==RunMode.Pick&&!Inspecting&&!RefreshUsed&&Offers.Length==3;
        public bool RefreshOffers(){
            if(!CanRefresh)return false;
            var next=RelicRefresh.Draw(Build,Offers,Seed,Stage);
            if(next.Length!=3)return false;
            Offers=next;RefreshUsed=true;refreshFrame=Time.frameCount;
            Log("refresh-"+string.Join("+",Offers));
            return true;
        }
        public bool Choose(int i)
        {
            if(Inspecting||refreshFrame==Time.frameCount||Mode!=RunMode.Pick||i<0||i>=Offers.Length)return false;
            var key=Offers[i];if(!Build.Take(key))return false;
            if(key==Relic.Heart)room.HP.Grow(25);
            Offers=Array.Empty<Relic>();LastChoiceFrame=Time.frameCount;Mode=RunMode.Door;Log("pick-"+key);return true;
        }
        public void Travel()
        {
            if(Mode!=RunMode.Door)return;
            if(Stage==stages.Length){Mode=RunMode.Won;Log("won");return;}
            Stage++;Enter(true);
        }
        public void Pause(){
            if(Mode==RunMode.Battle)Mode=RunMode.Paused;else if(Mode==RunMode.Paused)Mode=RunMode.Battle;
        }
        public bool Inspecting {get;private set;}
        public bool CanInspect => Mode!=RunMode.Battle && Build!=null && Build.Owned.Count>0;
        public bool Retry(){
            if(Inspecting || (Mode!=RunMode.Lost && Mode!=RunMode.Won))return false;
            NewRun(Seed);
            return true;
        }
        public void ReadControls()
        {
            var k=Keyboard.current;
            if(Inspecting){
                if(!CanInspect || (k!=null && (k.tabKey.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame)))Inspecting=false;
                return;
            }
            if(k!=null && k.tabKey.wasPressedThisFrame && CanInspect){Inspecting=true;return;}
            if(k!=null && k.tKey.wasPressedThisFrame && Retry())return;
            if(k!=null){
                if(Mode==RunMode.Battle && k.fKey.wasPressedThisFrame && !k.escapeKey.wasPressedThisFrame)Pledge();
                if(k.rKey.wasPressedThisFrame && (Mode==RunMode.Lost||Mode==RunMode.Won||Mode==RunMode.Paused)){NewRun();return;}
                if(k.escapeKey.wasPressedThisFrame){Pause();return;}
                if(Mode==RunMode.Pick){
                    if(k.fKey.wasPressedThisFrame && RefreshOffers())return;
                    if(k.digit1Key.wasPressedThisFrame)Choose(0);
                    else if(k.digit2Key.wasPressedThisFrame)Choose(1);
                    else if(k.digit3Key.wasPressedThisFrame)Choose(2);
                    return;
                }
                if(Mode==RunMode.Door && k.eKey.wasPressedThisFrame && Time.frameCount>LastChoiceFrame){Travel();return;}
            }
            if(Mode==RunMode.Battle){Seconds+=Time.deltaTime;clock.Advance(room.player.ReadFrame(),Time.deltaTime);}
        }
        public AttackData Prepare(AttackData source,int index)
        {
            bool heavy=index==3;
            int damage=Build.Swing(source.Damage,heavy,out boltReady);
            int paid=Stagecraft.Spend();
            damage+=paid*8;
            if(paid>0)Trace(heavy?"heavy":"light",paid);
            float rate=heavy?1:Build.Rate(room.HP.Current,room.HP.Max);
            var d=attacks[index];
            d.Configure(source.AttackId,damage,source.Windup/rate,source.Active/rate,source.Recovery/rate,
                source.Radius+.5f*paid,source.AngleDegrees,source.HitStopSeconds,source.Pattern);
            return d;
        }
        public void Bind(EnemyBrain e)
        {
            int token=room.RunId;
            e.life.Damaged+=(hit,value)=>{
                if(token!=room.RunId || Mode!=RunMode.Battle || value<=0)return;
                bool heavy=hit.attackId=="Heavy";
                if(!heavy && !hit.attackId.StartsWith("Light",StringComparison.Ordinal))return;
                if(marks)marks.Contact(e.Position,heavy);
                if(!Stagecraft.Contact(hit.swingId))return;
                Trace("earn",hit.swingId);
                if(heavy)return;
                if(Build.Has(Relic.Burn)&&Stagecraft.SetPrint(e.Position))Trace("print");
                if(boltReady){
                    boltReady=false;
                    Stagecraft.Thread(Feet,e.Position);Trace("thread",Stagecraft.FromRoll?1:0);
                }
            };
            e.life.Died+=()=>{
                if(token!=room.RunId||Mode!=RunMode.Battle)return;
                Kills++;
                if(Build.Has(Relic.Leech)){
                    int oldHp=room.HP.Current;
                    room.HP.Heal(3);
                    Benefits.Leech(oldHp,room.HP.Current);
                }
                Log("kill");
            };
        }
        void Secondary(EnemyBrain e,string name,int amount,Vector3 origin)
        {
            int before=e.life.Current;
            if(e.life.TryApplyDamage(new DamageInfo(room.player.gameObject,-1,name,amount,e.Position,Vector3.zero))){
                RelicVisual?.Invoke(name,origin,e.Position,e.Id,before-e.life.Current);
                Benefits.Add(name,before-e.life.Current);
                Totals.Add(Time.frameCount,name,before-e.life.Current);
                Pulse=Totals.Label();PulseUntil=Time.unscaledTime+.45f;
            }
        }
        // The historical CSV slots Burn/Storm/Blast mean Print/Thread/Twin from M19.
        public void ResolveEffects(float dt){
            if(Mode!=RunMode.Battle)return;
            var board=Stagecraft;
            if(board.Cut){
                board.Cut=false;
                var origin=board.Start;
                var end=board.End;
                Vector3 extension=end-board.Target;
                end=board.Target+extension.normalized*EnemyMotor.Clear(board.Target,extension.normalized,extension.magnitude,0);
                if(!EnemyMotor.Visible(origin,board.Target)){Trace("blocked");}
                else{
                    int count=0;
                    foreach(var enemy in room.Enemies){
                        if(!enemy.life.IsAlive || EnemyMotor.SegmentDistance(enemy.Position,origin,end)>1.15f ||
                           !EnemyMotor.Visible(origin,enemy.Position))continue;
                        Secondary(enemy,"Storm",ForgeRules.Arc(enemy.life.Max),origin);
                        if(++count>=3)break;
                    }
                    Trace("cut",count);
                }
            }
            if(!board.Advance(dt))return;
            var spot=board.Spot;
            EnemyBrain nearest=null;float best=1.65f;
            foreach(var enemy in room.Enemies){
                if(!enemy.life.IsAlive)continue;
                float distance=Vector3.Distance(spot,enemy.Position);
                if(distance>best || !EnemyMotor.Visible(spot,enemy.Position))continue;
                nearest=enemy;best=distance;
            }
            if(nearest)Secondary(nearest,"Burn",ForgeRules.Cash,spot);
            Trace("resolve",nearest?1:0);
            if(!Build.Has(Relic.Blast))return;
            var pivot=Feet;
            RelicVisual?.Invoke("Ignition",pivot,pivot,0,0);
            int hitCount=0;
            bool open=ScissorLine.Open(spot,pivot);
            Trace("link22",open?Mathf.RoundToInt(Vector3.Distance(spot,pivot)*10000):0);
            foreach(var enemy in room.Enemies){
                if(!enemy.life.IsAlive)continue;
                int lane=ScissorLine.Lane(spot,pivot,enemy.Position,open);
                if(lane==0)continue;
                if(lane==2)Trace("clip22",enemy.Id);
                Secondary(enemy,"Blast",25,lane==2?spot:pivot);hitCount++;
            }
            Trace("twin",hitCount);
        }
        void Log(string action)=>Audit?.Invoke(FormattableString.Invariant($"{Attempt},{Seed},{Stage},{Time.frameCount},{Seconds:F3},{Mode},{action},{room.HP.Current},{room.HP.Max},{Kills},{Build.Owned.Count},{room.player.Combat.HeavyRemaining:F4}"));
    }
}
