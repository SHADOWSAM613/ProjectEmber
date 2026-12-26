#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace Ember.Evidence
{
    // No debug damage, teleport, forced AI or direct gameplay input. Only queues devices.
    public sealed class M5AEvidenceHarness:MonoBehaviour
    {
        static string Dir=>RunPaths.Root+"/M5A/";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(Environment.GetEnvironmentVariable("EMBER_PHASE")=="M5A" &&
               UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="EmberFinal")
                new GameObject("EmberRecording").AddComponent<M5AEvidenceHarness>();
        }
        readonly StringBuilder combat=new StringBuilder("runId,frame,gameTime,wave,actorId,serial,attackId,state,target,damage,hp,reason\n");
        readonly StringBuilder rooms=new StringBuilder("runId,gameTime,wave,pending,alive,spawned,cleared,state,event,hp\n");

        readonly StringBuilder progression=new StringBuilder("attempt,seed,room,frame,seconds,state,event,hp,max,kills,relics,cooldown\n");
        readonly StringBuilder performance=new StringBuilder("wall,frame,ms,focus,room,state\n");
        readonly List<Key> keys=new List<Key>();
        RoomController room;
        Keyboard keyboard;
        Mouse mouse;
        Camera view;
        float nextClick,nextRoll,nextPath;
        Vector3 waypoint;
        int errors;
        void Log(string msg,string stack,LogType kind){
            if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;
        }
        IEnumerator Start(){
            Directory.CreateDirectory(Dir);
            Application.logMessageReceived+=Log;
            var run=FindFirstObjectByType<RunDirector>();
            room=run.room;view=Camera.main;
            var bossLog=new StringBuilder("attempt,frame,gameTime,event,hp,phase,serial,skill,cx,cz,playerHP\n");
            int phaseOne=-1,phaseTwo=-1,captured=-1;
            string capture=null;
            room.ActionObserved+=(kind,b)=>{
                if(b.data.kind!=Species.Regent)return;
                int phase=b.Enraged?2:1;
                bossLog.AppendLine(FormattableString.Invariant($"{run.Attempt},{Time.frameCount},{room.GameTime:F4},{kind},{b.life.Current},{phase},{b.Serial},{b.Skill.type},{b.Origin.x:F3},{b.Origin.z:F3},{room.HP.Current}"));
                if(kind=="windup"){
                    if(phase==1)phaseOne=run.Attempt;
                    if(b.Skill.type==MoveType.Eruption)phaseTwo=run.Attempt;
                    ScreenCapture.CaptureScreenshot(Dir+$"boss_{run.Attempt}_{phase}_{b.Serial}_{b.Skill.type}.png");
                }
            };
            room.RoomLog+=row=>rooms.AppendLine(row);
            room.CombatLog+=row=>combat.AppendLine(row);
            run.Audit+=row=>progression.AppendLine(row);
            var settings=InputSystem.settings;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>("RunKeys");mouse=InputSystem.AddDevice<Mouse>("RunPointer");
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
            yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            float changed=-1,stable=0;
            int last=-1,modeFrame=-1;bool pressed=false,won=false,finished=false,valid=true;
            RunMode previous=RunMode.Lost;
            var preference=new[]{Relic.Leech,Relic.Heart,Relic.Blade,Relic.Burn,Relic.Bolt,Relic.Blast,Relic.Haste,Relic.Crush,Relic.Echo,Relic.Shade,Relic.Fury,Relic.Wind};
            while(!finished){
                float t=(float)(Time.realtimeSinceStartupAsDouble-start);
                if(t>=960)break;
                performance.AppendLine(FormattableString.Invariant($"{t:F5},{Time.frameCount},{Time.unscaledDeltaTime*1000:F3},{Application.isFocused},{run.Stage},{run.Mode}"));
                if(!Application.isFocused){stable=0;yield return null;continue;}
                stable+=Time.unscaledDeltaTime;
                if(stable<.25f){yield return null;continue;}
                if(previous!=run.Mode || last!=room.RunId){
                    previous=run.Mode;last=room.RunId;changed=t;pressed=false;modeFrame=Time.frameCount;
                    if(run.Mode==RunMode.Battle){
                        nextClick=nextRoll=nextPath=0;
                        if(won){finished=run.Stage==1&&run.Build.Owned.Count==0&&room.HP.Current==100;break;}
                    }else{
                        ScreenCapture.CaptureScreenshot(Dir+$"run{run.Attempt}_room{run.Stage}_{run.Mode}.png");
                        if(run.Mode==RunMode.Won)won=run.Stage==6 && run.Build.Owned.Count==5 && run.Kills==63 && phaseOne==run.Attempt && phaseTwo==run.Attempt && captured==run.Attempt;
                    }
                }
                if(run.Mode==RunMode.Battle){
                    if(run.InFinal && captured!=run.Attempt && room.State==ArenaState.Fighting){
                        captured=run.Attempt;capture=Dir+"BossTake"+captured;
                        gameObject.AddComponent<FrameSequence>().Record(capture,18);
                    }
                    Drive(t,false,false);
                }else{
                    keys.Clear();
                    if(t-changed>.85f&&!pressed&&Time.frameCount>modeFrame+1){
                        pressed=true;
                        if(run.Mode==RunMode.Pick){
                            int ix=-1;
                            foreach(var k in preference){ix=Array.IndexOf(run.Offers,k);if(ix>=0)break;}
                            if(ix<0){valid=false;break;}
                            keys.Add(new[]{Key.Digit1,Key.Digit2,Key.Digit3}[ix]);
                        }
                        else if(run.Mode==RunMode.Door)keys.Add(Key.E);
                        else keys.Add(Key.R);
                    }
                    if(t-changed>4){valid=false;break;}
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                }
                yield return null;
            }
            if(won && finished && capture!=null){
                double deadline=Time.realtimeSinceStartupAsDouble+22;
                while(!File.Exists(capture+"/times.csv") && Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                if(File.Exists(capture+"/times.csv"))Directory.Move(capture,Dir+"Sequence");else valid=false;
            }
            File.WriteAllText(Dir+"Boss.csv",bossLog.ToString());
            InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
            Application.logMessageReceived-=Log;
            File.WriteAllText(Dir+"Progress.csv",progression.ToString());
            File.WriteAllText(Dir+"CombatEvents.csv",combat.ToString());
            File.WriteAllText(Dir+"RoomEvents.csv",rooms.ToString());
            File.WriteAllText(Dir+"Performance.csv",performance.ToString());
            string status=finished&&valid&&won&&errors==0?"PASS":"INCOMPLETE";
            File.WriteAllText(Dir+"result.txt",$"{status} regentDefeated={won} cleanRestart={finished} attempts={run.Attempt} errors={errors}");
        }
        void Drive(float t,bool idle,bool retry){
            keys.Clear();if(retry)keys.Add(Key.R);
            var p=room.player;var pc=p.Combat;
            Vector3 me=EnemyMotor.Flat(p.transform.position);
            Vector3 aim=me+Vector3.forward;
            bool light=false,heavy=false;
            EnemyBrain nearest=null;
            float best=float.PositiveInfinity;int nearby=0;
            if(!idle)foreach(var e in room.Enemies){
                if(!e.life.IsAlive)continue;
                float d=Vector3.Distance(e.Position,me);
                if(!EnemyMotor.Visible(me,e.Position))d+=7;
                if(d<=3.24f)nearby++;
                if(d<best){nearest=e;best=d;}
            }
            if(nearest){
                aim=nearest.Position;
                var delta=aim-me;
                Vector3 dir=delta.normalized;
                if(t>=nextPath){waypoint=EnemyMotor.Waypoint(me,aim,.34f);nextPath=t+.105f;}
                Vector3 motion=best>1.4f?(waypoint-me).normalized:Vector3.zero;
                bool evade=false;
                if(t>nextRoll && p.Dodge.CanStart && (!pc.IsAttacking||pc.CanCancelWithDodge)){
                    foreach(var enemy in room.Enemies){
                        if(!enemy.life.IsAlive||enemy.State!=BrainState.Windup||enemy.Left>.115f)continue;
                        if(enemy.Skill.type==MoveType.Shot)continue;
                        if(enemy.Skill.type==MoveType.Charge){
                            if(EnemyMotor.SegmentDistance(me,enemy.Position,enemy.Position+enemy.Facing*6)>1)continue;
                            motion=Vector3.Cross(Vector3.up,enemy.Facing);
                        }else{
                            if(!EnemyAttack.Applies(me,enemy.Skill.type==MoveType.Eruption?enemy.Origin:enemy.Position,enemy.Facing,enemy.Skill))continue;
                            motion=(me-enemy.Position).normalized;
                        }
                        evade=true;break;
                    }
                    foreach(var b in room.Bolts){
                        var away=me-EnemyMotor.Flat(b.transform.position);
                        if(away.magnitude<1.32f){evade=true;motion=-away.normalized;break;}
                    }
                }
                if(evade){keys.Add(Key.Space);nextRoll=t+.25f;}
                else if(!p.Dodge.IsDodging && t>=nextClick && !(room.Run.InFinal && nearest.State==BrainState.Windup && nearest.Left<.38f)){
                    if(!pc.IsAttacking && pc.HeavyReady && best<3.15f && (nearby>=2||nearest.data.kind==Species.Guardian||best<2.05f)){
                        heavy=true;nextClick=t+.09f;
                    }else if(best<2.03f && (!pc.IsAttacking || pc.AttackIndex<2&&pc.Elapsed>=pc.CurrentAttack.TotalDuration-.13f&&!pc.HasBufferedLight)){
                        light=true;nextClick=t+.085f;
                    }
                }
                if(motion.x>.32f)keys.Add(Key.D);else if(motion.x<-.32f)keys.Add(Key.A);
                if(motion.z>.32f)keys.Add(Key.W);else if(motion.z<-.32f)keys.Add(Key.S);
                if(dir.sqrMagnitude<.01f)aim=me+Vector3.forward;
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));
            Vector3 pixel=view.WorldToScreenPoint(aim);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(pixel.x,pixel.y)}.WithButton(MouseButton.Left,light).WithButton(MouseButton.Right,heavy));
        }
    }
}
#endif
