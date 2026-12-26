using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Ember.Roam {
 public sealed partial class NightRoad {
  readonly StringBuilder joints34=new StringBuilder("run,step,weapon,vertices,stride,fold,pain,reach,lean,blade,breath,tailX,tailY,shortX,shortY,bend,error\n");
  void Record34(){
   joints34.AppendLine($"{run},{a.age},{a.weapon},{live.dancerVertices},{live.step34:F4},{live.fold34:F4},{live.recoil34:F4},{live.reach34:F4},{live.tilt34:F4},{live.blade34:F4},{live.breath34:F4},{live.MainTip34A.x:F4},{live.MainTip34A.z:F4},{live.OtherTip34A.x:F4},{live.OtherTip34A.z:F4},{live.TailLag34A:F4},{live.Stretch34A:F6}");
  }
  readonly StringBuilder motion=new StringBuilder("run,step,style,weapon,yaw,drive,tuck,draw,turn,vertices,hit,stop\n");
  readonly StringBuilder shots28=new StringBuilder("name,run,step,frame\n");
  readonly StringBuilder relay=new StringBuilder("run,step,active,paid,used,faded,mask,hitMask,hits,hpLost,healed,extended,stageX,stageZ,seconds\n");
  readonly StringBuilder diag=new StringBuilder("run,step,simMs,viewMs,outsideMs,gc0,gc1,gc2,guardDown,seal,marker,returns,hits,hitHp\n");
  int gen0,gen1,gen2;
  readonly StringBuilder events26=new StringBuilder("run,step,event,x,z,hp,weapon,level,xp,tickets,held,north,south,cooldown,kills,damage\n");
  readonly StringBuilder frames26=new StringBuilder("run,step,frame,ms,focus,x,z,hp,weapon,style,wind,roll,remaining,threats\n");
  readonly StringBuilder totals=new StringBuilder("run,result,steps,route,kills,received,hp,rank,swaps,executed,echoes,attacks,threats,north,south\n");
  readonly HashSet<string> pictures=new HashSet<string>();
  Pilot bot;int run,wait,errors,warnings;bool closed,quiet;
  string folder;double prev;
  int hudTicks,hudShown,hudHidden,skipName,skipBar,skipDamage;
  bool reel32;
  void BeginAudit(){
   armLab=Array.IndexOf(Environment.GetCommandLineArgs(),"-arm33")>=0;
   reel32=Array.IndexOf(Environment.GetCommandLineArgs(),"-reel32")>=0;
   folder=Environment.GetEnvironmentVariable("M26_OUTPUT");
   if(string.IsNullOrEmpty(folder))throw new Exception("M26_OUTPUT");
   Directory.CreateDirectory(folder);quiet=Array.IndexOf(Environment.GetCommandLineArgs(),"-noRoadShots")>=0;
   Application.logMessageReceived+=CaptureError;
   CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
   File.WriteAllText(Path.Combine(folder,"Trial.csv"),TrialProbe.Check());
   File.WriteAllText(Path.Combine(folder,"Hunt.csv"),TrialProbe.Routes());
   Application.runInBackground=true;Application.targetFrameRate=60;
  }
  void CaptureError(string s,string trace,LogType type){
   if(type==LogType.Warning)warnings++;
   if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)errors++;
  }
  void Trace(string ev){
   if(armLab&&round33==4&&(ev=="hit"||ev=="crush")&&a.style>=12){
    int id=a.style/4;
    int bit=1<<(id-3);
    if((fieldHits33&bit)==0)Shot("Contact"+id);
    fieldHits33|=bit;
   }
   events26.AppendLine($"{run},{a.age},{ev},{a.pos.x:F3},{a.pos.z:F3},{a.hp},{a.weapon},{a.Level},{a.xp},{a.tickets},{a.held},{a.cache[0]},{a.cache[1]},{a.cool:F4},{a.kills},{a.damage}");
  }
  int shotFrame=-1;
  void Shot(string name){
   if(reel32&&!name.StartsWith("Seq",StringComparison.Ordinal))return;
   if(quiet||shotFrame==Time.frameCount||!pictures.Add(name))return;
   shotFrame=Time.frameCount;shots28.AppendLine($"{name},{run},{a.age},{shotFrame}");ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
  }
  void Finish(string result){
   if(closed)return;closed=true;
   bool ok=result=="PASS"&&errors==0&&warnings==0&&overflow==0&&Screen.width==1920&&Screen.height==1080;
   File.WriteAllText(Path.Combine(folder,"Hud32.csv"),$"ticks,shown,hidden,skipName,skipBar,skipDamage\n{hudTicks},{hudShown},{hudHidden},{skipName},{skipBar},{skipDamage}\n");
   var log31=new StringBuilder("clip,samples,plays\n");
   for(int i=0;i<17;i++)log31.AppendLine($"{i},{score[i].samples},{played[i]}");
   File.WriteAllText(Path.Combine(folder,"Sound31.csv"),log31.ToString());
   File.WriteAllText(Path.Combine(folder,"Rig34.csv"),joints34.ToString());
   File.WriteAllText(Path.Combine(folder,"Motion.csv"),motion.ToString());
   File.WriteAllText(Path.Combine(folder,"Shots28.csv"),shots28.ToString());
   File.WriteAllText(Path.Combine(folder,"Relay.csv"),relay.ToString());
   File.WriteAllText(Path.Combine(folder,"Annex.csv"),diag.ToString());
   File.WriteAllText(Path.Combine(folder,"Events.csv"),events26.ToString());
   File.WriteAllText(Path.Combine(folder,"Frames.csv"),frames26.ToString());
   File.WriteAllText(Path.Combine(folder,"Routes.csv"),totals.ToString());
   File.WriteAllText(Path.Combine(folder,"Result.txt"),$"{(ok?"PASS":"FAIL")} {result} errors={errors} warnings={warnings} overflow={overflow} size={Screen.width}x{Screen.height} shots={pictures.Count} gpu={SystemInfo.graphicsDeviceName}");
   Application.Quit(ok?0:1);
  }
  void Audit(){
   if(closed)return;
   if(armLab){Lab33();return;}
   if(reel32&&run==1&&a.age>=620){Finish("PASS");return;}
   if(run==0||a.won||a.lost){
    if(wait==3)Shot(run==0?"Title":run==3?"Defeat":"Exit"+run);
    if(++wait<40)return;
    if(run==6){Finish("PASS");return;}
    run++;seed=2600;ResetRoad();bot=new Pilot(run==4?2:run==2||run==6?1:0);wait=0;
    gen0=GC.CollectionCount(0);gen1=GC.CollectionCount(1);gen2=GC.CollectionCount(2);
    prev=Time.realtimeSinceStartupAsDouble;Trace("begin");return;
   }
   double before=Time.realtimeSinceStartupAsDouble;
   var o=run>=5?RelayDriver.Choose(a,bot):bot.Decide(a);if(run==3||run==6&&a.Has(2)&&a.hp==a.max&&a.relayHeal==0)o.roll=false;
   a.Step(o);Release31();double sim=Time.realtimeSinceStartupAsDouble;notice-=Road.Dt;Follow();live.Live(a,o.move.Len>.1f?Mathf.Sin(a.time*16):0);
   double now=Time.realtimeSinceStartupAsDouble;
   frames26.AppendLine($"{run},{a.age},{Time.frameCount},{(now-prev)*1000:F3},{Application.isFocused},{a.pos.x:F3},{a.pos.z:F3},{a.hp},{a.weapon},{a.style},{a.wind:F3},{a.roll:F3},{a.lockTime:F3},{a.threatMask}");
   int n0=GC.CollectionCount(0),n1=GC.CollectionCount(1),n2=GC.CollectionCount(2);
   diag.AppendLine($"{run},{a.age},{(sim-before)*1000:F4},{(now-sim)*1000:F4},{(before-prev)*1000:F4},{n0-gen0},{n1-gen1},{n2-gen2},{a.down},{a.hasSeal},{a.markLeft:F3},{a.recalls},{a.returnHits},{a.returnDamage}");
   gen0=n0;gen1=n1;gen2=n2;prev=now;
   if(reel32&&run==1&&(a.age>=31&&a.age<=98||a.age>=310&&a.age<=353||a.age>=544&&a.age<=591))Shot("Seq"+a.age.ToString("D4"));
   if(run==4){
    if(a.awakened&&a.down==0)Shot("Bridge");
    if(a.signals>0&&a.down==0)Shot("Pair");
    if(a.hasSeal)Shot("Seal");
    if(a.markLeft>0&&a.roll>0)Shot("Anchor");
    if(a.CanRecall)Shot("Ready");
    if(a.returnHits>0)Shot("ReturnHit");
   }
   if(a.age==10)Shot("Start");
   if(a.pending>0)Shot("Cross");
   if(a.flash>0)Shot("Sever");
   if(a.roll>0)Shot("Roll");
   if(a.hit&&a.lockTime>0)Shot("Weapon"+a.style);
   if(a.route!=0&&run<3)Shot("Lane"+run);
   if(a.cache[0]+a.cache[1]>0&&run<3)Shot("Gift"+run);
   if(a.king.wind>0)Shot("King");
   Record34();var pose=live.rendered;
   motion.AppendLine($"{run},{a.age},{pose.style},{a.weapon},{pose.yaw:F3},{pose.drive:F3},{pose.tuck:F3},{pose.draw:F3},{pose.turn:F3},{live.dancerVertices},{a.hit},{a.stop:F4}");
   if(pose.style>=0&&pose.style%4==3&&!a.hit&&a.wind<.12f)Shot("Lead"+a.style);
   if(pose.style==3&&pose.draw>.88f)Shot("Sheathe");
   if(pose.style==7&&pose.turn>145&&pose.turn<300)Shot("Spin");
   if(pose.style==11&&pose.drive>.94f&&a.hit)Shot("Lance");
   if(pose.tuck>.92f)Shot("Tuck");
   relay.AppendLine($"{run},{a.age},{a.oldWeapon},{a.paid},{a.used},{a.faded},{a.relayMask},{a.relayHitMask},{a.relayHits},{a.relayDamage},{a.relayHeal},{a.extended},{a.stage.x:F3},{a.stage.z:F3},{a.relayLife:F3}");
   if(run>=5){
    if(a.OnStage)Shot("Stand"+a.oldWeapon);
    foreach(var fx in a.fx)if(fx.kind>=9&&fx.kind<=11)Shot("Relay"+(fx.kind-9));
    if(a.extended>0)Shot("Paper");
    if(a.relayHeal>0)Shot("Cup");
   }
   if(a.won||a.lost){
    totals.AppendLine($"{run},{(a.won?"won":"lost")},{a.age},{a.route},{a.kills},{a.received},{a.hp},{a.Level},{a.swaps},{a.executed},{a.echoes},{a.attackMask},{a.threatMask},{a.cache[0]},{a.cache[1]}");
    if(run==4&&(!a.won||!a.hasSeal||a.returnHits<1||a.signals<2))Finish("annex incomplete");
    else if(run<3&&Pilot.Check(a)!="OK")Finish("route "+Pilot.Check(a));
    else if(run==3&&!a.lost)Finish("no dodge control survived");
   }else if(a.age>6000)Finish("timeout route "+run);
  }
 }
}
