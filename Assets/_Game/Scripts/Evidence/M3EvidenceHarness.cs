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
    public sealed class M3EvidenceHarness:MonoBehaviour
    {
        static string Dir=>RunPaths.Root+"/Arena/";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(Environment.GetEnvironmentVariable("EMBER_PHASE")=="Arena" &&
               UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="ArenaTest")
                new GameObject("EmberRecording").AddComponent<M3EvidenceHarness>();
        }
        readonly StringBuilder combat=new StringBuilder("runId,frame,gameTime,wave,actorId,serial,attackId,state,target,damage,hp,reason\n");
        readonly StringBuilder rooms=new StringBuilder("runId,gameTime,wave,pending,alive,spawned,cleared,state,event,hp\n");
        readonly StringBuilder perf=new StringBuilder("wall,frame,frameMs,focused,objects,renderers,materials,runId,wave,recording\n");
        readonly HashSet<string> pictures=new HashSet<string>();
        readonly List<float> durations=new List<float>();
        readonly List<Key> keys=new List<Key>();
        RoomController room;
        Keyboard keyboard;
        Mouse mouse;
        Camera view;
        float nextClick,nextRoll,nextPath;
        Vector3 waypoint;
        bool won,lost,retried;
        int warnings,errors,lastRun;
        void Log(string condition,string trace,LogType kind){
            if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;
            if(kind==LogType.Warning)warnings++;
        }
        void Observe(string kind,EnemyBrain e){
            if(kind!="windup" && kind!="release")return;
            string name=e.Skill.type+"_"+kind;
            if(pictures.Add(name))ScreenCapture.CaptureScreenshot(Dir+name+".png");
        }
        IEnumerator Start(){
            Application.logMessageReceived+=Log;
            Directory.CreateDirectory(Dir);
            room=FindFirstObjectByType<RoomController>();view=Camera.main;
            room.RoomLog+=row=>rooms.AppendLine(row);
            room.CombatLog+=row=>combat.AppendLine(row);
            room.ActionObserved+=Observe;
            var settings=InputSystem.settings;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>("ArenaKeys");
            mouse=InputSystem.AddDevice<Mouse>("ArenaPointer");
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
            yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            float nextSample=0,endedAt=-1,recordStart=-1;
            int objects=0,renderers=0,materials=0,prior=0;
            while(true){
                float wall=(float)(Time.realtimeSinceStartupAsDouble-start);
                if(wall>=181 && (won && lost && retried && pictures.Count==8 || wall>=260))break;
                if(lastRun!=room.RunId){
                    if(lost)retried=true;
                    lastRun=room.RunId;nextClick=nextPath=nextRoll=0;endedAt=-1;
                }
                bool idle= !lost && (won || wall>=100);
                bool retry=false;
                if(room.Ended){
                    if(endedAt<0){
                        endedAt=wall;
                        if(room.State==ArenaState.Cleared)won=true;else lost=true;
                        ScreenCapture.CaptureScreenshot(Dir+"run"+room.RunId+"_"+room.State+".png");
                    }
                    retry=wall-endedAt>.85f;
                }
                Drive(wall,idle||room.Ended,retry);
                if(recordStart<0 && room.State==ArenaState.Fighting){
                    recordStart=wall;gameObject.AddComponent<FrameSequence>().Record(Dir+"Fight",30);
                }
                if(wall>=nextSample){
                    nextSample=wall+2;
                    objects=FindObjectsByType<GameObject>(FindObjectsSortMode.None).Length;
                    renderers=FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
                    materials=Resources.FindObjectsOfTypeAll<Material>().Length;
                }
                yield return null;
                float ms=1000*Time.unscaledDeltaTime;
                durations.Add(ms);
                perf.AppendLine(FormattableString.Invariant($"{Time.realtimeSinceStartupAsDouble-start:F6},{Time.frameCount},{ms:F4},{Application.isFocused},{objects},{renderers},{materials},{room.RunId},{room.WaveIndex},{(recordStart>=0&&wall<recordStart+30?1:0)}"));
                if(wall>prior+30){
                    prior=(int)wall;File.WriteAllText(Dir+"progress.txt",$"{wall} win={won} lost={lost} retry={retried}");
                }
            }
            double duration=Time.realtimeSinceStartupAsDouble-start;
            durations.Sort();int n=durations.Count;
            string status=won&&lost&&retried&&errors==0?"PASS":"INCOMPLETE";
            string summary=FormattableString.Invariant($"{status} C10 win={won} defeat={lost} retry={retried} C11 seconds={duration:F3} frames={n} avg={n/duration:F2} p95ms={durations[(int)(.95*n)]:F3} p99ms={durations[(int)(.99*n)]:F3} maxMs={durations[n-1]:F3} warnings={warnings} errors={errors} shots={pictures.Count}/8");
            File.WriteAllText(Dir+"Performance.csv",perf.ToString());
            File.WriteAllText(Dir+"RoomEvents.csv",rooms.ToString());
            File.WriteAllText(Dir+"CombatEvents.csv",combat.ToString());
            InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
            Application.logMessageReceived-=Log;
            File.WriteAllText(Dir+"result.txt",summary);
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
                            if(!EnemyAttack.Applies(me,enemy.Position,enemy.Facing,enemy.Skill))continue;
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
                else if(!p.Dodge.IsDodging && t>=nextClick){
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
