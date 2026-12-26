using UnityEngine;
using static Ember.EnemyMotor;
namespace Ember
{
    public sealed class EnemyBrain:MonoBehaviour
    {
        public EnemyDefinition data;
        public CharacterController body;
        public Health life;
        public EnemyTelegraph warning;
        public Transform model;
        public BrainState State {get;private set;}
        public Strike Skill {get;private set;}
        public Vector3 Facing {get;private set;}
        public int Id {get;private set;}
        public float Left {get;private set;}
        public float ChargeCooldown {get;private set;}
        public bool Enraged=>data.kind==Species.Regent && life.Current*2<=life.Max;
        public Vector3 Origin {get;private set;}
        bool erupted;
        public int SealBeat {get;private set;}
        public Vector3 EchoPoint {get;private set;}
        void ClearSeal(){SealBeat=0;EchoPoint=Vector3.zero;}
        int pattern;
        public int Serial {get;private set;}
        public float Travel {get;private set;}
        RoomController room;
        int generation;
        float pathAge,cornered,flash;
        bool attempted;
        Vector3 goal,recoil;
        Renderer[] parts;
        MaterialPropertyBlock white;
        public Vector3 Position=>Flat(transform.position);
        Vector3 Target=>Flat(room.player.transform.position);
        public void Initialize(RoomController owner,int id)
        {
            ClearSeal();erupted=false;pattern=0;room=owner;generation=room.RunId;Id=id;
            if(owner.TryGetComponent<ForgeView>(out var forge))forge.Dress(this);
            parts=model.GetComponentsInChildren<Renderer>();
            white=new MaterialPropertyBlock();white.SetColor("_BaseColor",Color.white);
            life.ConfigureMaxHp(data.hp,null);
            life.Damaged+=OnDamage; life.Died+=OnDeath;
            State=BrainState.Pursue;Facing=Vector3.forward;
        }
        void OnDamage(DamageInfo d,int applied)
        {
            flash=.16f;recoil=Flat(d.direction).normalized*.12f;
            if(d.attackId=="Heavy" && room.Run && room.player.Combat.SwordView && room.player.Combat.SwordView.EmberHeavy){
                var radial=Flat(Position-room.player.transform.position);
                if(radial.sqrMagnitude<.0001f)radial=Flat(d.direction);
                recoil=radial.normalized*(data.kind==Species.Regent?.14f:.26f);
                model.localPosition=recoil;
            }
            foreach(var r in parts) r.SetPropertyBlock(white);
            room.LogHit(Id,d.swingId,d.attackId,applied,life.Current,"");
        }
        void OnDeath()
        {
            ClearSeal();State=BrainState.Dead;warning.Hide();
            gameObject.SetActive(false);
            room.Remove(this,generation);
        }
        public void Stop(){ClearSeal();warning.Hide();if(life.IsAlive)State=BrainState.Stopped;}
        public void Tick(float dt)
        {
            if(!life.IsAlive||State==BrainState.Stopped)return;
            float total=dt;
            while(total>0.000001f && room.HP.IsAlive){
                float piece=Mathf.Min(total,1f/120);
                if(Left>0.00001f && (State==BrainState.Active || State==BrainState.Recovery || State==BrainState.Windup)) piece=Mathf.Min(piece,Left);
                Simulate(piece);total-=piece;
            }
        }
        void Simulate(float dt)
        {
            ChargeCooldown=Mathf.Max(0,ChargeCooldown-dt);
            if(flash>0){
                flash=Mathf.Max(0,flash-dt);
                model.localPosition=recoil*(flash/.16f);
                if(flash<=.08f)foreach(var r in parts)r.SetPropertyBlock(null);
            }
            if(State==BrainState.Pursue||State==BrainState.Reposition){Seek(dt);return;}
            float step=Mathf.Min(dt,Left);
            Left-=step;
            if(State==BrainState.Windup){
                warning.SetProgress(1-Left/Skill.windup);
                if(Left>.00001f)return;
                warning.Hide();
                if(SealBeat==1)EchoPoint=Target;
                room.Record("release",this);
                if(Skill.type==MoveType.Shot){
                    room.Fire(this);Recover();return;
                }
                State=BrainState.Active;Left=Skill.active;
                Active(0);
            }else if(State==BrainState.Active){
                Active(step);
                if(Left<.00001f)Recover();
            }else if(Left<.00001f){
                if(SealBeat==1&&room.HP.IsAlive){
                    pattern=2;
                    StartStrike(RegentSeal.Reprise(),EchoPoint-Position,2);
                    return;
                }
                ClearSeal();State=BrainState.Pursue;pathAge=0;
            }
        }
        void Recover(){State=BrainState.Recovery;Left=Skill.recovery;}
        void Active(float dt)
        {
            Vector3 a=Position;
            if(Skill.type==MoveType.Charge){
                float ask=Mathf.Min(Skill.velocity*dt,Mathf.Max(0,Skill.range-Travel));
                float move=Clear(a,Facing,ask,data.radius);
                if(move>0)body.Move(Facing*move);
                Travel+=Vector3.Distance(a,Position);
                if(!attempted && SegmentDistance(Target,a,Position)<=Skill.halfWidth && Visible(Position,Target))Hit();
                if(move<ask || Travel>=Skill.range-.0001f)Recover();
            }else if(!attempted && EnemyAttack.Applies(Target,Skill.type==MoveType.Eruption?Origin:a,Facing,Skill))Hit();
        }
        void Hit(){attempted=true;room.StrikePlayer(Id,Serial,Skill,Facing);}
        public void Begin(Strike s,Vector3 direction){StartStrike(s,direction,0);}
        void StartStrike(Strike s,Vector3 direction,int beat)
        {
            if(!life.IsAlive)return;
            if(beat!=2)ClearSeal();
            SealBeat=beat;
            Skill=s;Serial++;attempted=false;Travel=0;cornered=0;
            Facing=Flat(direction).sqrMagnitude>.00001f?Flat(direction).normalized:Vector3.forward;
            transform.rotation=Quaternion.LookRotation(Facing);
            State=BrainState.Windup;Left=s.windup;
            if(s.type==MoveType.Charge) ChargeCooldown=s.cooldown;
            float range=Clear(Position,Facing,s.range,s.type==MoveType.Charge?data.radius:s.type==MoveType.Shot?s.halfWidth:0);
            Origin=beat==2?EchoPoint:(s.type==MoveType.Eruption?Target:Position);
            warning.Show(Origin,Facing,s,range);room.Record("windup",this);
        }
        public int WingSteps {get;private set;}
        public int WaitSteps {get;private set;}
        public int EscortSteps {get;private set;}
        public int WingSide {get;private set;}
        void Seek(float dt)
        {
            bool pack=data.kind==Species.Acolyte && room.Run && room.Run.Challenge;
            WingSide=0;
            Vector3 delta=Target-Position;
            float distance=delta.magnitude;
            Vector3 dir=distance>.001f?delta/distance:Vector3.forward;
            bool visible=Visible(Position,Target);
            if(data.kind==Species.Archer&&distance<5 && visible)cornered+=dt;else cornered=0;
            if(visible && room.OnScreen(Position)){
                switch(data.kind){
                    case Species.Acolyte:
                        if(distance<=1.6f){
                            if(pack && PackTactics.Delay(this,room)){
                                WaitSteps++;transform.rotation=Quaternion.LookRotation(dir);return;
                            }
                            Begin(data.primary,dir);return;
                        }
                        break;
                    case Species.Archer: if(distance<=10 && (distance>=5||cornered>=1.5f)){Begin(data.primary,dir);return;}break;
                    case Species.Regent:
                        if(Enraged && (!erupted || pattern%3==0)){
                            bool opening=!erupted&&room.Run!=null;
                            erupted=true;pattern=1;
                            if(opening)StartStrike(RegentSeal.Opening(),dir,1);
                            else Begin(new Strike(MoveType.Eruption,18,.86f,.12f,.78f,2.65f,180),dir);
                            return;
                        }
                        if(distance<=3.2f){
                            bool slam=pattern%2==1;
                            pattern++;
                            var move=slam?new Strike(MoveType.Slam,17,.94f,.14f,1.10f,3.8f,180):data.secondary;
                            if(Enraged){move.windup-=.12f;move.recovery-=.18f;}
                            Begin(move,dir);return;
                        }
                        if(distance<=8 && ChargeCooldown<=.00001f){pattern++;Begin(data.primary,dir);return;}
                        break;
                    case Species.Guardian:
                        if(distance<=3){Begin(data.secondary,dir);return;}
                        if(distance<=8 && ChargeCooldown<=.00001f){Begin(data.primary,dir);return;}break;
                }
            }
            State=BrainState.Pursue;
            pathAge-=dt;
            if(pathAge<=0){
                goal=Waypoint(Position,Target,data.radius-.025f);
                pathAge=.16f;
            }
            Vector3 motion=Flat(goal-Position).normalized;
            if(pack&&visible&&distance>2.15f&&distance<=10){
                int side=PackTactics.Wing(this,room,Target,out bool escort);
                if(side!=0){
                    var flank=PackTactics.Approach(dir,side,escort);
                    if(Clear(Position,flank,.75f,data.radius)>=.6f){
                        motion=flank;WingSide=side;WingSteps++;
                        if(escort)EscortSteps++;
                    }
                }
            }
            if(data.kind==Species.Archer && visible && distance<5){
                State=BrainState.Reposition;motion=-dir;
                if(Clear(Position,motion,1,data.radius)<.4f){
                    motion=Vector3.Cross(Vector3.up,dir);
                    if(Clear(Position,motion,1,data.radius)<.4f)motion=-motion;
                }
            }
            foreach(var other in room.Enemies){
                if(other==this||!other.life.IsAlive)continue;
                Vector3 gap=Position-other.Position;
                float spacing=data.radius+other.data.radius+.22f;
                if(gap.magnitude>=spacing)continue;
                if(gap.sqrMagnitude<.00001f)gap=Vector3.right*(Id<other.Id?-.001f:.001f);
                motion+=gap.normalized*2.2f*(1-gap.magnitude/spacing);
            }
            transform.rotation=Quaternion.LookRotation(dir);
            body.Move(Vector3.ClampMagnitude(motion,1)*data.speed*dt);
        }
    }
}
