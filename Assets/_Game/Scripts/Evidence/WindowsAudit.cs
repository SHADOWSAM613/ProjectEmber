#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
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
    [DefaultExecutionOrder(-200)]
    public sealed class WindowsAudit:MonoBehaviour
    {
        readonly StringBuilder combat=new StringBuilder("runId,frame,gameTime,wave,actorId,serial,attackId,state,target,damage,hp,reason\n");
        readonly StringBuilder rooms=new StringBuilder("runId,gameTime,wave,pending,alive,spawned,cleared,state,event,hp\n");

        readonly StringBuilder progression=new StringBuilder("attempt,seed,room,frame,seconds,state,event,hp,max,kills,relics,cooldown\n");
        readonly StringBuilder performance=new StringBuilder("wall,frame,ms,focus,room,state,attempt,width,height\n");
        readonly List<Key> keys=new List<Key>();
        RoomController room;
        Keyboard keyboard;
        Mouse mouse;
        Camera view;
        float nextClick,nextRoll,nextPath;
        Vector3 waypoint;
        string dir;
        RunDirector run;
        DemoShell shell;
        int errors,warnings,completed,wins,seedIndex;
        bool ended;
        readonly int[] seeds={36851968,35567528,35420856,501};
        readonly StringBuilder flow=new StringBuilder("frame,attempt,stage,event,hp,max,kills,relics,cooldown\n");
        readonly StringBuilder boss=new StringBuilder("attempt,frame,event,hp,skill,phase\n");
        struct Sample {
            public int frame,gen0,gen1,gen2,attempt,stage;
            public long start,late,end;
            public float ms;
            public RunMode mode;
        }
        readonly Sample[] samples=new Sample[150000];
        int used;
        bool noShots;
        int paidRoom=-1;
        readonly StringBuilder stage19=new StringBuilder("attempt,runId,frame,action,value,tickets,pledged\n");
        RelicDisplay relicView;
        CourtView court;
        int observed=-1,wrongPlate;
        readonly float[] activeTime=new float[3];
        readonly StringBuilder route=new StringBuilder("attempt,runId,stage,frame,plate,waves,enemies,acolyte,archer,guardian,regent,bound,owned\n");
        readonly StringBuilder pulses=new StringBuilder("attempt,runId,stage,frame,burn,storm,blast,hits,label\n");
        void TrackCourt(){
            if(!court||run.Stage<1||!court.Bound||court.Stage!=run.Stage){wrongPlate++;return;}
            if(observed!=room.RunId){
                observed=room.RunId;
                var counts=new int[4];
                foreach(var w in room.definition.waves)foreach(var slot in w.slots)counts[(int)slot.kind]++;
                route.AppendLine($"{run.Attempt},{observed},{run.Stage},{Time.frameCount},{court.Plate},{room.definition.waves.Length},{CourtView.Count(room.definition)},{counts[0]},{counts[1]},{counts[2]},{counts[3]},{court.Bound},{run.Build.Owned.Count}");
            }
            var t=run.Totals;
            if(t.Frame==Time.frameCount)pulses.AppendLine($"{run.Attempt},{room.RunId},{run.Stage},{Time.frameCount},{t.Burn},{t.Storm},{t.Blast},{t.Hits},{ZhUI.Effect(run.Pulse)}");
        }
        readonly StringBuilder signs=new StringBuilder("attempt,runId,frame,room,kind,target,applied,fromX,fromZ,toX,toZ\n");
        readonly StringBuilder windows=new StringBuilder("frame,mode,attempt,room,visible,lines,owned\n");
        int lastMask=-1,oldRoom=-1;
        RunMode lastMode;
        void NoteSignal(string kind,Vector3 a,Vector3 b,int id,int amount){
            signs.AppendLine(FormattableString.Invariant($"{run.Attempt},{room.RunId},{Time.frameCount},{run.Stage},{kind},{id},{amount},{a.x:F3},{a.z:F3},{b.x:F3},{b.z:F3}"));
        }
        void SigilShots(){
            if(shotFrame==Time.frameCount||noShots||!relicView)return;
            int mask=relicView.VisibleMask;
            for(int j=0;j<3;j++){
                int bit=j==2?8:1<<j;
                activeTime[j]=(mask&bit)!=0?activeTime[j]+Time.unscaledDeltaTime:0;
                if(activeTime[j]<.06f)mask&=~bit;
            }
            if((mask&8)!=0&&captured.Add("M9Blast"))Shot("M9Blast");
            else if((mask&2)!=0&&captured.Add("M9Storm"))Shot("M9Storm");
            else if((mask&1)!=0&&captured.Add("M9Burn"))Shot("M9Burn");
        }
        EmberMotion motion;
        readonly StringBuilder poses=new StringBuilder("frame,attempt,room,mode,attack,phase,elapsed,step,twist,roll,ash,marker,bladeX,bladeY,bladeZ,arc,trail,remainingFx,edge,emitting,trailEnabled,tipActive,lateTrail,lines\n");
        readonly StringBuilder aliases=new StringBuilder("frame,primary,alias\n");
        readonly HashSet<string> captured=new HashSet<string>();
        int shotFrame=-1;
        string primary;
        readonly StringBuilder hud15=new StringBuilder("frame,attempt,runId,mode,bolt,shade,fury,hp,max,owned\n");
        RunPanel panel15;
        int last15=-1,bolt15=-2,shade15=-2,fury15=-2;
        RunMode mode15;
        void ObserveHUD(){
            if(!panel15)panel15=GetComponent<RunPanel>();
            if(!panel15||panel15.StatusFrame!=Time.frameCount||shell.Title)return;
            int b=panel15.BoltShown,s=panel15.ShadeShown,f=panel15.FuryShown;
            if(last15==room.RunId && mode15==run.Mode && bolt15==b && shade15==s && fury15==f)return;
            last15=room.RunId;mode15=run.Mode;bolt15=b;shade15=s;fury15=f;
            hud15.AppendLine($"{Time.frameCount},{run.Attempt},{room.RunId},{run.Mode},{b},{s},{f},{room.HP.Current},{room.HP.Max},{run.Build.Owned.Count}");
        }
        void SampleMotion(){
            if(!motion||!room||!run||run.Attempt>4)return;
            TrackCourt();ObserveHUD();
            if(relicView&&(lastMask!=relicView.VisibleMask||lastMode!=run.Mode||oldRoom!=room.RunId)){
                lastMask=relicView.VisibleMask;lastMode=run.Mode;oldRoom=room.RunId;
                windows.AppendLine($"{Time.frameCount},{lastMode},{run.Attempt},{run.Stage},{lastMask},{relicView.OnScreen},{run.Build.Owned.Count}");
            }
            var pc=room.player.Combat;var v=pc.SwordView;var f=v.SwordPivot.localRotation*Vector3.forward;
            poses.AppendLine(FormattableString.Invariant($"{Time.frameCount},{run.Attempt},{run.Stage},{run.Mode},{pc.AttackId},{pc.Phase},{pc.Elapsed:F5},{motion.Stride:F4},{motion.Twist:F3},{room.player.Dodge.IsDodging},{motion.LiveAsh},{motion.Locator},{f.x:F4},{f.y:F4},{f.z:F4},{v.IsArcVisible},{v.Trail.positionCount},{motion.Leftovers},{v.IsArcEdgeVisible},{v.Trail.emitting},{v.Trail.enabled},{v.Trail.gameObject.activeSelf},{motion.LatePoints},{motion.LiveLines}"));
        }
        void MotionShots(PlayerCombat pc){
            if(shotFrame==Time.frameCount||noShots)return;
            string label=null;
            if(motion.Locator)label="M8Near";
            else if(motion.Falling)label="M8Fall";
            else if(room.player.Dodge.IsDodging && room.player.Dodge.RemainingDuration<.15f)label="M8Evade";
            else if(pc.IsAttacking && pc.Phase==CombatPhase.Active && pc.Elapsed>=pc.CurrentAttack.Windup+pc.CurrentAttack.Active*.38f){
                switch(pc.AttackIndex){case 0:label="M8L1";break;case 1:label="M8L2";break;case 2:label="M8L3";break;case 3:label="M8Spin";break;}
            }else if(!pc.IsAttacking&&!room.player.Dodge.IsDodging){
                if(motion.Stride>.72f)label="M8StepA";
                if(motion.Stride<-.72f)label="M8StepB";
            }
            if(label!=null&&captured.Add(label))Shot(label);
        }
        static long Now()=>System.Diagnostics.Stopwatch.GetTimestamp();
        void Update(){
            if(ended||used>=samples.Length||!run)return;
            samples[used++]=new Sample{frame=Time.frameCount,start=Now(),gen0=GC.CollectionCount(0),
                gen1=GC.CollectionCount(Math.Min(GC.MaxGeneration,1)),gen2=GC.CollectionCount(Math.Min(GC.MaxGeneration,2)),ms=Time.unscaledDeltaTime*1000,
                attempt=run.Attempt,stage=run.Stage,mode=run.Mode};
        }
        void LateUpdate(){
            if(used>0&&samples[used-1].frame==Time.frameCount)samples[used-1].late=Now();
        }
        int brandedFrames,contactFrames,dirtyMarks;
        ContactMarks marks17;
        readonly float[] shares25={-1,-1,-1,-1};
        IEnumerator EndSamples(){
            var wait=new WaitForEndOfFrame();
            while(!ended){
                yield return wait;
                if(!ended){
                    SampleMotion();
                    if(panel15 && panel15.ResultAttempt25>=1 && panel15.ResultAttempt25<=4 &&
                       (run.Mode==RunMode.Won||run.Mode==RunMode.Lost)&&panel15.ResultAttempt25==run.Attempt){
                        shares25[run.Attempt-1]=panel15.LastShare25;
                    }
                    if(!marks17)marks17=run.GetComponent<ContactMarks>();
                    if(marks17){
                        if(marks17.Branded>0)brandedFrames++;
                        if(marks17.Visible>0)contactFrames++;
                        if(run.Mode!=RunMode.Battle && marks17.Branded+marks17.Visible>0)dirtyMarks++;
                    }
                }
                if(used>0&&samples[used-1].frame==Time.frameCount)samples[used-1].end=Now();
            }
        }
        static double Ms(long a,long b)=>a>0&&b>=a?(b-a)*1000d/System.Diagnostics.Stopwatch.Frequency:-1;
        void ExportProbe(){
            using(var writer=new StreamWriter(Path.Combine(dir,"Phases.csv"))){
                writer.WriteLine("frame,attempt,stage,mode,unityMs,updateToLateMs,lateToEndMs,endToNextUpdateMs,updateToNextUpdateMs,gc0,gc1,gc2");
                for(int i=0;i+1<used;i++){
                    var a=samples[i];var b=samples[i+1];
                    writer.WriteLine(FormattableString.Invariant($"{a.frame},{a.attempt},{a.stage},{a.mode},{a.ms:F3},{Ms(a.start,a.late):F3},{Ms(a.late,a.end):F3},{Ms(a.end,b.start):F3},{Ms(a.start,b.start):F3},{b.gen0-a.gen0},{b.gen1-a.gen1},{b.gen2-a.gen2}"));
                }
            }
        }
        readonly StringBuilder feel=new StringBuilder("attempt,runId,frame,unscaledTime,serial,attack,evt,sound,elapsed,contacts,muted\n");
        M6MixCapture recorder;
        bool windupShot,hitShot,tailShot;
        readonly StringBuilder seals24=new StringBuilder("attempt,runId,frame,time,evt,serial,beat,hp,originX,originZ,feetX,feetZ,radius,windup\n");
        void Awake(){
            noShots=Array.IndexOf(Environment.GetCommandLineArgs(),"-emberNoShots")>=0;
            StartCoroutine(EndSamples());
            dir=Environment.GetEnvironmentVariable("EMBER_AUDIT_DIR");
            Directory.CreateDirectory(dir);
            Application.logMessageReceived+=Observe;
            shell=GetComponent<DemoShell>();run=shell.run;room=run.room;motion=room.GetComponent<EmberMotion>();
            run.PlayTrace+=row=>stage19.AppendLine(row);
            shell.Rig.Trace+=row=>feel.AppendLine(row);
            run.AuditSeed=()=>seeds[Math.Min(seedIndex++,seeds.Length-1)];
            run.Audit+=row=>progression.AppendLine(row);
            room.CombatLog+=row=>combat.AppendLine(row);room.RoomLog+=row=>rooms.AppendLine(row);
            room.ActionObserved+=(kind,b)=>{
                if(b.data.kind==Species.Regent && b.SealBeat!=0 && (kind=="windup"||kind=="release")){
                    Vector3 pos24=room.player.transform.position;
                    seals24.AppendLine(FormattableString.Invariant($"{run.Attempt},{room.RunId},{Time.frameCount},{room.GameTime:F5},{kind},{b.Serial},{b.SealBeat},{b.life.Current},{b.Origin.x:F4},{b.Origin.z:F4},{pos24.x:F4},{pos24.z:F4},{b.Skill.range:F3},{b.Skill.windup:F3}"));
                }
                if(b.data.kind==Species.Regent)boss.AppendLine($"{run.Attempt},{Time.frameCount},{kind},{b.life.Current},{b.Skill.type},{(b.Enraged?2:1)}");
            };
        }
        void Observe(string message,string stack,LogType type){
            if(type==LogType.Warning)warnings++;
            if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)errors++;
        }
        void Mark(string name){
            flow.AppendLine(FormattableString.Invariant($"{Time.frameCount},{run.Attempt},{run.Stage},{name},{room.HP.Current},{room.HP.Max},{run.Kills},{run.Build.Owned.Count},{room.player.Combat.HeavyRemaining:F4}"));
        }
        void Shot(string name){
            Mark(name);if(noShots)return;
            if(shotFrame==Time.frameCount){aliases.AppendLine($"{shotFrame},{primary},{name}");return;}
            shotFrame=Time.frameCount;primary=name;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
        }
        void Send(params Key[] input){
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(input));
            InputSystem.QueueStateEvent(mouse,new MouseState());
        }
        readonly StringBuilder ledger=new StringBuilder("attempt,state,light,heavy,effects,taken,hits,avoided,last\n");
        readonly StringBuilder benefits=new StringBuilder("attempt,state,burn,storm,blast,burnHits,stormHits,blastHits,healing\n");
        void Snapshot(){
            var r=run.Benefits;
            benefits.AppendLine($"{run.Attempt},{run.Mode},{r.Burn},{r.Storm},{r.Blast},{r.BurnHits},{r.StormHits},{r.BlastHits},{r.Healing}");
            var b=run.Record;
            ledger.AppendLine($"{run.Attempt},{run.Mode},{b.Light},{b.Heavy},{b.Effects},{b.Taken},{b.Hits},{b.Avoided},{b.Last}");
        }
        void Save(){
            var hud25=GetComponent<RunPanel>();
            using(var file25=new StreamWriter(Path.Combine(dir,"Shares25.csv"))){
                file25.WriteLine("attempt,ratio");
                for(int j25=0;j25<4;j25++)file25.WriteLine(FormattableString.Invariant($"{j25+1},{shares25[j25]:F7}"));
            }
            File.WriteAllText(Path.Combine(dir,"Layout25.csv"),
                "seals,combined,overlaps,pins,results\n"+$"{hud25.SealFrames25},{hud25.Combined25},{hud25.Faults25},{hud25.PinFrames25},{hud25.ResultFrames25}\n");
            var art=run.GetComponent<OperaStage>();
            var cues=run.GetComponent<StageCues>();
            if(cues)File.WriteAllText(Path.Combine(dir,"Cues21.csv"),"prints,locks,twins,occupied,vacant,pins,pledges,dirty\n"+$"{cues.Prints},{cues.Locks},{cues.Twins},{cues.Occupied},{cues.Vacant},{cues.Pins},{cues.Reservations},{cues.Dirty}\n");
            if(art)File.WriteAllText(Path.Combine(dir,"Opera20.txt"),$"body={art.HeroVertices} frames={art.Frames} late={art.LateFrames} pins={art.PinFrames} dirty={art.Dirty}");
            File.WriteAllText(Path.Combine(dir,"RelicHUD.csv"),hud15.ToString());
            File.WriteAllText(Path.Combine(dir,"Benefits.csv"),benefits.ToString());
            File.WriteAllText(Path.Combine(dir,"Stage19.csv"),stage19.ToString());
            File.WriteAllText(Path.Combine(dir,"Marks.txt"),$"brand={brandedFrames} contact={contactFrames} dirty={dirtyMarks} challenge={run.Challenge}");
            File.WriteAllText(Path.Combine(dir,"Ledger.csv"),ledger.ToString());
            File.WriteAllText(Path.Combine(dir,"Impact.csv"),feel.ToString());
            File.WriteAllText(Path.Combine(dir,"Progress.csv"),progression.ToString());
            File.WriteAllText(Path.Combine(dir,"Combat.csv"),combat.ToString());
            File.WriteAllText(Path.Combine(dir,"Rooms.csv"),rooms.ToString());
            File.WriteAllText(Path.Combine(dir,"Boss.csv"),boss.ToString());
            File.WriteAllText(Path.Combine(dir,"Seals24.csv"),seals24.ToString());
            File.WriteAllText(Path.Combine(dir,"Flow.csv"),flow.ToString());
            File.WriteAllText(Path.Combine(dir,"Performance.csv"),performance.ToString());
        }
        int warningMask;
        bool lightSeen,heavySeen;
        void InspectForge(PlayerCombat pc){
            if(pc.Phase==CombatPhase.Active && pc.SwordView.IsArcVisible &&
               pc.SwordView.CurrentArcMaterial==room.GetComponent<ForgeView>().Sweep){
                if(pc.AttackIndex==3&&!heavySeen){heavySeen=true;Shot("M7Heavy");return;}
                if(pc.AttackIndex<3&&!lightSeen){lightSeen=true;Shot("M7Light");return;}
            }
            if(warningMask==15)return;
            foreach(var e in room.Enemies){
                if(!e||!e.warning.Forge||e.State!=BrainState.Windup||e.Left>e.Skill.windup*.42f)continue;
                int bit=1<<(int)e.data.kind;
                if((warningMask&bit)!=0)continue;
                warningMask|=bit;Shot("M7"+e.data.kind);return;
            }
        }
        void Finish(string why){
            var forge=room.GetComponent<ForgeView>();
            File.WriteAllText(Path.Combine(dir,"Forge.txt"),$"species={forge.Seen} seals={forge.Towers} warnings={warningMask} light={lightSeen} heavy={heavySeen} shader={forge.Sweep.shader.name} supported={forge.Sweep.shader.isSupported}");
            if(ended)return;ended=true;Save();ExportProbe();
            File.WriteAllText(Path.Combine(dir,"Route.csv"),route.ToString());
            File.WriteAllText(Path.Combine(dir,"DamageTotals.csv"),pulses.ToString());
            if(court)File.WriteAllText(Path.Combine(dir,"Courts.txt"),$"mask={court.Mask} entries={court.Entries} mismatches={wrongPlate}");
            File.WriteAllText(Path.Combine(dir,"RelicHits.csv"),signs.ToString());
            File.WriteAllText(Path.Combine(dir,"RelicWindows.csv"),windows.ToString());
            if(relicView)File.WriteAllText(Path.Combine(dir,"Relics.txt"),$"icons={relicView.CardMask} equipped={relicView.MaxEquipped} fx={relicView.EverVisible} burn={relicView.BurnHits} storm={relicView.StormHits} blast={relicView.BlastHits} bursts={relicView.Bursts} overflow={relicView.ReusedLive} leaks={relicView.SettlementLeaks}");
            File.WriteAllText(Path.Combine(dir,"Motion.csv"),poses.ToString());
            File.WriteAllText(Path.Combine(dir,"Aliases.csv"),aliases.ToString());
            File.WriteAllText(Path.Combine(dir,"Motion.txt"),$"swings={motion.Swings} threats={motion.Threats} falls={motion.Falls} close={motion.CloseFrames} walk={motion.WalkFrames} roll={motion.RollFrames} settled={motion.Settled} leftovers={motion.Leftovers}");
            File.WriteAllText(Path.Combine(dir,"ZhAudit.txt"),ZhUI.Status+" overflow="+ZhUI.Overflow);
            var rig=shell.Rig;
            var mix=recorder?recorder.Export(dir):"REVIEW no game listener";
            File.WriteAllText(Path.Combine(dir,"Impact.txt"),FormattableString.Invariant($"releases={rig.HeavyReleases} heavy={rig.HeavyHits} light={rig.LightHits} contacts={rig.Contacts} kickFrames={rig.Kicks} peakOffset={rig.PeakKick:F4} mix={mix}"));
            bool ok=rig.HeavyHits>0 && rig.LightHits>0 && rig.Kicks>0 && rig.PeakKick<=.105f && ZhUI.Overflow==0 && why=="done" && errors==0 && completed==3 && wins>0 && shell.Sounds>0 && Screen.width==1920 && Screen.height==1080;
            File.WriteAllText(Path.Combine(dir,"Result.txt"),(ok?"PASS":"FAIL")+
                $" reason={why} completed={completed} wins={wins} errors={errors} warnings={warnings} resolution={Screen.width}x{Screen.height} soundRequests={shell.Sounds} GPU={SystemInfo.graphicsDeviceName}");
            Application.Quit(ok?0:2);
        }
        IEnumerator Start(){
            view=Camera.main;
            court=room.GetComponent<CourtView>();relicView=GetComponent<RelicDisplay>();run.RelicVisual+=NoteSignal;
            keyboard=InputSystem.AddDevice<Keyboard>("AuditKeys");mouse=InputSystem.AddDevice<Mouse>("AuditPointer");
            yield return new WaitForSecondsRealtime(1.2f);
            if(!shell.Title||run.Attempt!=1){Finish("title");yield break;}
            Shot("Title");yield return new WaitForSecondsRealtime(.6f);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-emberPack")>=0){
                yield return ProbePack();yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-emberRoutes")>=0){
                yield return ProbeRoutes();
                yield break;
            }
            Send(Key.Enter);yield return null;Send();yield return new WaitForSecondsRealtime(.4f);
            if(shell.Title){Finish("enter");yield break;}
            Send(Key.Escape);yield return null;Send();yield return new WaitForSecondsRealtime(.25f);
            if(run.Mode!=RunMode.Paused){Finish("pause");yield break;}
            float frozen=run.Seconds;Shot("Paused");yield return new WaitForSecondsRealtime(.45f);
            if(run.Seconds!=frozen){Finish("pause-clock");yield break;}
            Send(Key.Escape);yield return null;Send();yield return null;
            if(run.Mode!=RunMode.Battle){Finish("resume");yield break;}
            var listener=FindFirstObjectByType<AudioListener>();
            if(listener){recorder=listener.gameObject.AddComponent<M6MixCapture>();recorder.Arm();}
            Mark("resume");
            var preference=new[]{Relic.Leech,Relic.Heart,Relic.Blade,Relic.Burn,Relic.Bolt,Relic.Blast,Relic.Haste,Relic.Crush,Relic.Echo,Relic.Shade,Relic.Fury,Relic.Wind};
            double start=Time.realtimeSinceStartupAsDouble;
            int last=-1,phaseShot=0;bool hud=false,pulse=false;
            RunMode previous=RunMode.Paused;
            bool pressed=false;
            float changed=0;
            while(true){
                float t=(float)(Time.realtimeSinceStartupAsDouble-start);
                if(t>1050||errors>0){Finish(errors>0?"exception":"timeout");yield break;}
                performance.AppendLine(FormattableString.Invariant($"{t:F5},{Time.frameCount},{Time.unscaledDeltaTime*1000:F3},{Application.isFocused},{run.Stage},{run.Mode},{run.Attempt},{Screen.width},{Screen.height}"));
                if(!Application.isFocused){Send();yield return null;continue;}
                if(previous!=run.Mode || last!=room.RunId){
                    previous=run.Mode;last=room.RunId;changed=t;pressed=false;
                    nextClick=nextRoll=nextPath=0;
                    if(run.Mode==RunMode.Battle && run.Stage==1){
                        if(run.Attempt!=completed+1 || run.Kills!=0 || run.Build.Owned.Count!=0 || room.HP.Current!=100 || room.HP.Max!=100 || room.player.Combat.HeavyRemaining>.0001f){
                            Finish("restart");yield break;
                        }
                        if(!run.Benefits.Empty||run.RefreshUsed||!run.Record.Empty){Finish("dirty-ledger");yield break;}
                        Snapshot();Mark("clean");phaseShot=0;
                        if(completed==3){
                            // Keep the first three runs intact. Review all cards without a selection.
                            Send();Save();
                            var panel=GetComponent<RunPanel>();
                            run.clock.manual=true;
                            for(int page=0;page<4;page++){
                                panel.reviewPage=page;
                                yield return new WaitForSecondsRealtime(.25f);
                                Shot("ReviewCards"+page);
                                yield return new WaitForSecondsRealtime(.25f);
                            }
                            panel.reviewPage=-1;run.clock.manual=false;
                            // Idle in the fourth room-one entry to capture the actual loss screen.
                            float deadline=Time.realtimeSinceStartup+65;
                            while(run.Mode==RunMode.Battle && Time.realtimeSinceStartup<deadline){
                                Send();yield return null;
                            }
                            if(run.Mode!=RunMode.Lost){Finish("loss-screen");yield break;}
                            Snapshot();Shot("ReviewLost");yield return new WaitForSecondsRealtime(.6f);
                            if(noShots){
                                int seed=run.Seed;
                                Send(Key.T);yield return null;Send();yield return null;
                                if(run.Attempt!=5||run.Seed!=seed||run.Stage!=1||run.Mode!=RunMode.Battle||
                                    !run.Benefits.Empty||run.RefreshUsed||!run.Record.Empty||run.Build.Owned.Count!=0||room.HP.Current!=100){Finish("retry");yield break;}
                                Mark("M12Retry");
                            }
                            Finish("done");yield break;
                        }
                    }
                    if(run.Mode==RunMode.Door && (run.Attempt==1||run.Stage==1||run.Stage==5))Shot("Door"+run.Attempt+"_"+run.Stage);
                    if(run.Mode==RunMode.Pick && run.Stage==1)Shot("Pick"+run.Attempt);
                    if(run.Mode==RunMode.Pick&&run.Attempt==3&&run.Stage==2)Shot("M9Pair");
                    if(run.Mode==RunMode.Lost || run.Mode==RunMode.Won){
                        if(run.Attempt!=completed+1){Finish("attempt");yield break;}
                        if(run.Mode==RunMode.Won){
                            if(run.Stage!=6 || run.Kills!=63 || run.Build.Owned.Count!=5){Finish("win");yield break;}
                            wins++;
                        }
                        Snapshot();completed++;Shot("End"+completed);Save();
                    }
                    if((run.Attempt==1 && run.Mode==RunMode.Pick && run.Stage==3) || run.Mode==RunMode.Won){
                        var original=run.Mode;
                        string name=original==RunMode.Pick?"M12Pick":run.Attempt==1?"M12Won":"M14Won"+run.Attempt;
                        int held=run.Build.Owned.Count;
                        float seconds=run.Seconds;
                        Send();yield return new WaitForSecondsRealtime(.28f);
                        Send(Key.Tab);yield return null;
                        Send();yield return null;
                        if(!run.Inspecting){Finish("tab-open");yield break;}
                        Shot(name);
                        yield return new WaitForSecondsRealtime(.15f);
                        Send(original==RunMode.Pick?Key.Digit1:Key.R,Key.F);yield return null;
                        Send();yield return null;
                        if((original==RunMode.Pick&&run.RefreshUsed)||!run.Inspecting||run.Build.Owned.Count!=held||run.Mode!=original||run.Seconds!=seconds){Finish("tab-input");yield break;}
                        Send(Key.Escape);yield return null;Send();yield return null;
                        if(run.Inspecting||run.Mode!=original){Finish("tab-close");yield break;}
                        Mark(name+"Closed");
                    }
                    if(run.Attempt==1&&run.Stage==5&&run.Mode==RunMode.Pick){
                        Send();yield return new WaitForSecondsRealtime(.3f);
                        if(!run.CanRefresh){Finish("refresh-unavailable");yield break;}
                        Shot("M13Before");
                        yield return new WaitForSecondsRealtime(.2f);
                        var previousOffer=run.Offers;
                        float frozenSeconds=run.Seconds;
                        Send(Key.F,Key.Digit1);yield return null;Send();yield return null;
                        var refreshed=run.Offers;
                        if(run.Mode!=RunMode.Pick||!run.RefreshUsed||run.CanRefresh||refreshed.Length!=3||
                           Array.Exists(refreshed,id=>Array.IndexOf(previousOffer,id)>=0||!run.Build.Eligible(id))){
                            Finish("refresh");yield break;
                        }
                        Shot("M13After");yield return new WaitForSecondsRealtime(.18f);
                        Send(Key.F);yield return null;Send();yield return null;
                        if(run.Mode!=RunMode.Pick||run.Offers!=refreshed||run.Seconds!=frozenSeconds||
                           run.Build.Owned.Count!=4){Finish("refresh-repeated");yield break;}
                        Mark("M13Denied");
                    }
                }
                if(run.Mode==RunMode.Battle){
                    if(run.InFinal && room.Enemies.Count>0){
                        var b=room.Enemies[0];
                        int phase=b.Enraged?2:1;
                        if(!noShots&&b.SealBeat>0&&b.State==BrainState.Windup&&b.Left<.54f&&b.Left>.24f&&shotFrame!=Time.frameCount){
                            string sealShot="M24Seal"+b.SealBeat;
                            if(captured.Add(sealShot))Shot(sealShot);
                        }
                        if(!noShots && shotFrame!=Time.frameCount && b.SealBeat>0 && b.State==BrainState.Windup &&
                           b.Left>.12f && Time.unscaledTime<run.PulseUntil && !string.IsNullOrEmpty(run.Pulse) &&
                           captured.Add("M25Combined"))Shot("M25Combined");
                        if(phase>phaseShot && b.State==BrainState.Windup){
                            phaseShot=phase;Shot("Boss"+run.Attempt+"_"+phase);
                        }
                    }
                    if(!hud&&run.Stage==1&&room.AliveCount>=2){Shot("BattleHUD");hud=true;}
                    if(!pulse&&Time.unscaledTime<run.PulseUntil&&!string.IsNullOrEmpty(run.Pulse)){Shot("Effect");pulse=true;}
                    var pc=room.player.Combat;
                    if(!windupShot && pc.AttackIndex==3 && pc.Phase==CombatPhase.Windup && pc.Elapsed>.205f){
                        windupShot=true;Shot("HeavyDraw");
                    }
                    float age=shell.Rig.Age;
                    if(!hitShot&&age<.055f){hitShot=true;Shot("HeavyContact");}
                    if(!tailShot&&age>.095f&&age<.17f){tailShot=true;Shot("HeavyFollow");}
                    InspectForge(pc);MotionShots(pc);SigilShots();
                    if(!noShots&&shotFrame!=Time.frameCount){
                        if(run.Stagecraft.Waiting&&run.Stagecraft.Delay<.38f&&captured.Add("M19Print"))Shot("M19Print");
                        else if(run.Stagecraft.Waiting&&run.Stagecraft.Delay<.12f&&run.Stagecraft.Delay>.055f&&captured.Add("M20Fold"))Shot("M20Fold");
                        else if(run.Stagecraft.Waiting&&run.Build.Has(Relic.Blast)&&run.Stagecraft.Delay<.32f&&run.Stagecraft.Delay>.17f&&captured.Add("M21Twin"))Shot("M21Twin");
                        else if(run.Stagecraft.Waiting&&run.Build.Has(Relic.Blast)&&ScissorLine.Open(run.Stagecraft.Spot,EnemyMotor.Flat(room.player.transform.position))&&captured.Add("M22Link"))Shot("M22Link");
                        else if(run.Build.Has(Relic.Bolt)&&run.Stagecraft.Life>0&&run.Stagecraft.Life<3.65f&&captured.Add("M19Pin"))Shot("M19Pin");
                        else if(run.Stagecraft.Pledged>0&&captured.Add("M19Pledge"))Shot("M19Pledge");
                    }
                    if(run.Attempt==1&&room.GameTime>.95f&&room.State==ArenaState.Fighting&&shotFrame!=Time.frameCount){
                        string plate="M10Court"+run.Stage;
                        if(captured.Add(plate))Shot(plate);
                    }
                    if(run.Stage>=2 && shotFrame!=Time.frameCount){
                        var d=room.player.Dodge;
                        var b=run.Record;
                        string key=b.Blocked&&Time.unscaledTime<b.FlashUntil?"M11Avoid":
                            d.IsInvulnerable?"M11Roll":d.CooldownRemaining>.25f&&d.CooldownRemaining<.5f?"M11Recharge":null;
                        if(key!=null&&captured.Add(key))Shot(key);
                    }
                    if(run.Build.Has(Relic.Bolt)&&shotFrame!=Time.frameCount&&room.GameTime>1f){
                        string hudKey="M15Bolt"+RelicStatus.Bolt(run.Build);
                        if(captured.Add(hudKey))Shot(hudKey);
                    }
                    Drive(t,false,false);
                }else if(!pressed&&t-changed>.8f){
                    pressed=true;
                    if(run.Mode==RunMode.Pick){
                        int ix=-1;
                        foreach(var k in preference){ix=Array.IndexOf(run.Offers,k);if(ix>=0)break;}
                        if(ix<0){Finish("offer");yield break;}
                        Send(new[]{Key.Digit1,Key.Digit2,Key.Digit3}[ix]);
                    }else if(run.Mode==RunMode.Door)Send(Key.E);
                    else Send(Key.R);
                }else{
                    Send();if(t-changed>6){Finish("transition");yield break;}
                }
                yield return null;
            }
        }
        void FinishRoutes(string reason){
            if(ended)return;
            ended=true;
            Save();
            bool ok=reason=="done" && errors==0 && warnings==0 && ZhUI.Overflow==0;
            File.WriteAllText(Path.Combine(dir,"RouteProbe.txt"),$"{(ok?"PASS":"FAIL")} reason={reason} seed={run.Seed} stage={run.Stage} errors={errors} warnings={warnings} overflow={ZhUI.Overflow}");
            Application.Quit(ok?0:2);
        }
        IEnumerator ProbePack(){
            Send(Key.F2);yield return null;Send();yield return null;
            Shot("Challenge23");yield return new WaitForSecondsRealtime(.3f);
            Send(Key.Enter);yield return null;Send();yield return null;
            var log=new StringBuilder("frame,seconds,id,x,z,side,wingSteps,waitSteps,state,focus\n");
            float until=Time.realtimeSinceStartup+14;
            bool wings=false,attack=false,focus=true;
            while(run.Seconds<5f&&run.Mode==RunMode.Battle&&Time.realtimeSinceStartup<until){
                focus&=Application.isFocused;
                bool flank=false,wind=false;
                foreach(var unit in room.Enemies){
                    if(!unit.life.IsAlive)continue;
                    var pos=unit.Position;
                    log.AppendLine(FormattableString.Invariant($"{Time.frameCount},{run.Seconds:F4},{unit.Id},{pos.x:F4},{pos.z:F4},{unit.WingSide},{unit.WingSteps},{unit.WaitSteps},{unit.State},{Application.isFocused}"));
                    flank|=unit.WingSteps>3;
                    wind|=unit.State==BrainState.Windup;
                }
                if(!wings&&flank){Shot("Wings23");wings=true;}
                else if(!attack&&wind){Shot("Beat23");attack=true;}
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.25f);
            File.WriteAllText(Path.Combine(dir,"Pack.csv"),log.ToString());
            File.WriteAllText(Path.Combine(dir,"Combat.csv"),combat.ToString());
            bool ok=focus&&run.Challenge&&!shell.Title&&run.Seconds>=4.5f&&wings&&attack&&errors==0&&warnings==0&&ZhUI.Overflow==0;
            File.WriteAllText(Path.Combine(dir,"Result.txt"),$"{(ok?"PASS":"FAIL")} focus={focus} challenge={run.Challenge} wings={wings} attack={attack} errors={errors} warnings={warnings} overflow={ZhUI.Overflow}");
            Application.Quit(ok?0:2);
        }
        IEnumerator ProbeRoutes(){
            var delay=new WaitForSecondsRealtime(.32f);
            Send(Key.F2);yield return null;Send();yield return null;
            if(!run.Challenge){FinishRoutes("challenge-on");yield break;}
            Shot("ChallengeOn");yield return delay;
            Send(Key.F2);yield return null;Send();yield return null;
            if(run.Challenge){FinishRoutes("challenge-off");yield break;}
            var choices=new[]{Key.Digit2,Key.Digit3,Key.Digit1,Key.Digit4};
            int[] expected={1,2,0,3};
            for(int option=0;option<choices.Length;option++){
                Send(choices[option]);yield return null;Send();yield return null;
                if(!shell.Title||shell.SelectedRoute!=expected[option]||run.Attempt!=1||run.Seconds!=0){
                    FinishRoutes("title-switch");yield break;
                }
                Shot("Route"+expected[option]);yield return delay;
            }
            Send(Key.Enter);yield return null;Send();yield return null;
            if(shell.Title||run.Seed!=16008||run.Stage!=1||run.Build.Owned.Count!=0||run.Attempt!=2){
                FinishRoutes("route-start");yield break;
            }
            for(int stage=1;stage<=2;stage++){
                float limit=Time.realtimeSinceStartup+110f;
                nextClick=nextRoll=nextPath=0;
                while(run.Mode==RunMode.Battle && Time.realtimeSinceStartup<limit){
                    if(!Application.isFocused){FinishRoutes("focus");yield break;}
                    Drive(Time.realtimeSinceStartup,false,false);yield return null;
                }
                Send();yield return delay;
                if(run.Mode!=RunMode.Pick||run.Stage!=stage){FinishRoutes("battle");yield break;}
                int card=Array.IndexOf(run.Offers,stage==1?Relic.Shade:Relic.Fury);
                if(card<0){FinishRoutes("offer");yield break;}
                Shot("RoutePick"+stage);yield return delay;
                Send(new[]{Key.Digit1,Key.Digit2,Key.Digit3}[card]);yield return null;
                Send();yield return delay;
                if(run.Mode!=RunMode.Door){FinishRoutes("choice");yield break;}
                Send(Key.E);yield return null;Send();yield return null;
                if(run.Stage!=stage+1||run.Mode!=RunMode.Battle){FinishRoutes("travel");yield break;}
                if(stage==1){
                    float readyBy=Time.realtimeSinceStartup+4f;
                    while((!room.player.Dodge.CanStart||room.player.Combat.IsAttacking)&&Time.realtimeSinceStartup<readyBy){
                        Send();yield return null;
                    }
                    Send(Key.Space,Key.W);yield return null;Send();yield return null;
                    if(!run.Build.ShadePrimed){FinishRoutes("shade");yield break;}
                    Shot("ShadeOn");yield return delay;
                }
            }
            yield return new WaitForSecondsRealtime(.12f);
            if(!run.Build.Has(Relic.Fury)||!run.Build.Has(Relic.Shade)||run.Build.ShadePrimed){
                FinishRoutes("build");yield break;
            }
            Shot("FuryEntry");
            float deadline=Time.realtimeSinceStartup+70f;
            while(run.Mode==RunMode.Battle && RelicStatus.Fury(run.Build,room.HP.Current,room.HP.Max)!=1 &&
                  Time.realtimeSinceStartup<deadline){Send();yield return null;}
            if(run.Mode!=RunMode.Battle||room.HP.Current<=0||room.HP.Current*5>=room.HP.Max*2){
                FinishRoutes("fury");yield break;
            }
            Shot("FuryOn");yield return new WaitForSecondsRealtime(.65f);
            FinishRoutes("done");
        }
        void Drive(float t,bool idle,bool retry){
            keys.Clear();if(retry)keys.Add(Key.R);
            if(!idle&&!retry&&run.Mode==RunMode.Battle&&room.State==ArenaState.Fighting &&
               paidRoom!=room.RunId&&run.Stagecraft.Tickets==3&&run.Stagecraft.Pledged==0){
                paidRoom=room.RunId;keys.Add(Key.F);
            }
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
