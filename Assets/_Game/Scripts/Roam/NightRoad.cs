using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using P=UnityEngine.Vector3;
namespace Ember.Roam {
 public sealed partial class NightRoad:MonoBehaviour {
  Road a;
  Ink fixedView,live;
  Material ink;
  Camera eye;
  Font font;
  AudioSource sound;
  readonly Dictionary<string,AudioClip> bank=new Dictionary<string,AudioClip>();
  bool title=true,pause,mute,auto;
  int seed=2600;
  float accumulator,lightBuf,heavyBuf,dodgeBuf,notice;
  string message="";
  Order input;
  float phase;
  Texture2D opera;
  readonly AudioClip[] score=new AudioClip[17];
  readonly int[] played=new int[17];
  readonly int[] turns=new int[128];
  float lastEnemy=-1;
  void Play31(int index){
   if(mute)return;
   sound.PlayOneShot(score[index],index>=9?.32f:.54f);played[index]++;
  }
  void Release31(){
   foreach(var f in a.mobs){
    if(f.turn==turns[f.id])continue;
    turns[f.id]=f.turn;
    if((f.p-a.pos).Len<12&&a.time-lastEnemy>.065f){Play31(9+f.type);lastEnemy=a.time;}
   }
  }
  void Awake(){
   Application.targetFrameRate=120;QualitySettings.vSyncCount=0;
   auto=Array.IndexOf(Environment.GetCommandLineArgs(),"-roadAudit")>=0;
   if(auto)BeginAudit();
   var shader=Resources.Load<Shader>("M26Ink");
   if(!shader||!shader.isSupported)throw new Exception("M26 shader");
   ink=new Material(shader);
   var floor32=Resources.Load<Texture2D>("Slate32");
   var head32=Resources.Load<Texture2D>("Mask32");
   if(!floor32||!head32||head32.width<512||floor32.width<512||!ink.HasProperty("_Mask32")||!ink.HasProperty("_Slate32"))throw new Exception("M32B art");
   head32.wrapMode=TextureWrapMode.Clamp;floor32.wrapMode=TextureWrapMode.Mirror;
   ink.SetTexture("_Slate32",floor32);ink.SetTexture("_Mask32",head32);
   if(auto)File.WriteAllText(Path.Combine(folder,"Art32.txt"),$"M32B art mask={head32.width} slate={floor32.width} shader={shader.name}");
   fixedView=new Ink(transform,ink,"Night market");
   live=new Ink(transform,ink,"Actors");
   eye=new GameObject("Road camera").AddComponent<Camera>();eye.transform.SetParent(transform,false);
   eye.tag="MainCamera";eye.orthographic=true;eye.nearClipPlane=.1f;eye.farClipPlane=75;
   eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.046f,.044f,.095f);
   eye.transform.rotation=Quaternion.Euler(57,0,0);
   eye.gameObject.AddComponent<AudioListener>();sound=gameObject.AddComponent<AudioSource>();
   foreach(string k in new[]{"choice","draw","cut0","cut1","cut2","crush0","hurt","light00","sweep","proc","won","lost"}){
    var clip=Resources.Load<AudioClip>("EmberSound/"+k);
    if(!clip)throw new Exception("Missing sound "+k);bank[k]=clip;
   }
   opera=Resources.Load<Texture2D>("Opera31");
   if(!opera||opera.width<1024||opera.height<640)throw new Exception("Opera31 texture");
   for(int j=0;j<score.Length;j++){
    score[j]=Resources.Load<AudioClip>("Score31/s"+j);
    if(!score[j]||score[j].samples<6000)throw new Exception("Score31 "+j);
   }
   for(int n=0;n<9;n++){
    timbre33[n]=Resources.Load<AudioClip>("Arm33/c"+n);
    if(!timbre33[n]||timbre33[n].samples<6000)throw new Exception("M33 audio "+n);
   }
   font=Resources.Load<Font>("EmberZh");
   if(!font||!font.HasCharacter('影'))throw new Exception("EmberZh");
   ResetRoad();title=true;
  }
  void OnDestroy(){
   if(live!=null)Destroy(live.mesh);if(fixedView!=null)Destroy(fixedView.mesh);if(ink)Destroy(ink);
   if(auto)Application.logMessageReceived-=CaptureError;
  }
  void Clear(){input=default;accumulator=lightBuf=heavyBuf=dodgeBuf=0;}
  bool trialMode;
  void ResetRoad(){
   box33=-1;choice33=0;a=new Road(seed){hunt=trialMode};a.log=Signal;Array.Clear(turns,0,turns.Length);lastEnemy=-1;Clear();title=pause=false;notice=0;
   fixedView.Street(a);Follow();live.Live(a,0);
  }
  void Say(string text){notice=1.55f;message=text;}
  void Signal(string ev){
   if(auto)Trace(ev);
   string key=null;
   if(ev.StartsWith("chest",StringComparison.Ordinal)){Say("入手  "+Names[a.weapon]+"   武阶 "+a.Level);key="choice";}
   if(ev=="reload33")key="draw";
   if(ev=="annex"){Say("双卫出击    击败两人得回身印");key="draw";}
   if(ev=="seal"){Say("回身印   翻滚后按 E 回身斩");key="choice";}
   if(ev=="recall")key="sweep";
   if(ev=="returnHit")key="crush0";
   if(ev=="gift1"){Say("留影纸   轻击后旧位再斩   攻击 +12%");key="choice";}
   if(ev=="gift2"){Say("汲血杯   生命 +30   击败敌人回 4");key="choice";}
   if(ev=="level"){Say("武阶 "+a.Level+"   攻击 +20%");key="proc";}
   if(ev.StartsWith("swap",StringComparison.Ordinal)){key="draw";Say(Names[a.weapon]+"   武阶 "+a.Level+"   戏票 "+(a.tickets+a.held));}
   if(ev.StartsWith("swing",StringComparison.Ordinal))Voice33(a.style/4,(a.style%4==3?1:0));
   if(ev=="hit")Voice33(a.style/4,2);
   if(ev=="sever"||ev=="crush")Voice33(ev=="sever"?0:a.weapon,2);
   if(ev=="hurt"||ev=="won"||ev=="lost")key=ev;
   if(ev=="kill7")Say("首领已倒下    右行通关 →");
   if(ev.StartsWith("place",StringComparison.Ordinal)){Say(Names[a.oldWeapon]+"   旧位留影   轻击同攻");key="choice";}
   if(ev=="fade")Say("旧武留影已退");
   if(ev.StartsWith("deal",StringComparison.Ordinal)){
    Say(ev=="deal0"?"旧武留影   空斩":"旧武留影   伤害 "+ev.Substring(4));
    if(ev!="deal0")key="proc";
   }
   if(key!=null&&!mute)sound.PlayOneShot(bank[key],.57f);
  }
  void OnApplicationFocus(bool focus){
   if(!focus&&!auto&&a!=null&&!title&&!a.won&&!a.lost){box33=-1;pause=true;Clear();}
  }
  void Follow(){
   eye.orthographicSize=Mathf.Max(7.55f,11.7f/eye.aspect);
   eye.transform.position=Ink.At(a.pos)+P.right*(1.34f+Mathf.Sin(a.age*3.7f)*a.shake)-eye.transform.forward*30;
  }
  void Update(){
   if(auto){try{Audit();}catch(Exception e){Finish("FAIL "+e);}return;}
   var k=Keyboard.current;var m=Mouse.current;if(k==null||m==null)return;
   if(k.mKey.wasPressedThisFrame)mute=!mute;
   if(title||pause||a.won||a.lost){
    if(k.qKey.wasPressedThisFrame)Application.Quit();
    if(title&&k.enterKey.wasPressedThisFrame){trialMode=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed;ResetRoad();}
    else if(!title&&k.rKey.wasPressedThisFrame){seed++;ResetRoad();}
    else if(!title&&k.tKey.wasPressedThisFrame)ResetRoad();
    else if(pause&&k.escapeKey.wasPressedThisFrame){Clear();pause=false;}
    return;
   }
   if(box33>=0){
    if(k.escapeKey.wasPressedThisFrame){box33=-1;Clear();return;}
    float spin=m.scroll.ReadValue().y;
    if(spin!=0||k.aKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame)choice33=(choice33+(spin>0||k.aKey.wasPressedThisFrame?2:1))%3;
    int to=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:k.digit3Key.wasPressedThisFrame?2:-1;
    if(to>=0)Claim33(to);
    return;
   }
   if(k.gKey.wasPressedThisFrame&&Open33())return;
   if(k.escapeKey.wasPressedThisFrame){pause=true;Clear();return;}
   input.move=new V((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
   var ray=eye.ScreenPointToRay(m.position.ReadValue());
   P world=ray.GetPoint(-ray.origin.y/ray.direction.y);
   input.aim=new V(world.x,world.z)-a.pos;
   int slot=k.digit1Key.wasPressedThisFrame?1:k.digit2Key.wasPressedThisFrame?2:k.digit3Key.wasPressedThisFrame?3:0;
   float wheel=m.scroll.ReadValue().y;
   if(wheel!=0)slot=Wheel31.Select(a.Slot,input.equip,wheel);
   if(slot>0){input.equip=slot;input.place=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed;}
   if(k.eKey.wasPressedThisFrame)input.recall=true;
   if(k.fKey.wasPressedThisFrame)input.pledge=true;
   if(k.spaceKey.wasPressedThisFrame)dodgeBuf=.14f;
   if(m.leftButton.isPressed)lightBuf=.14f;
   if(m.rightButton.wasPressedThisFrame)heavyBuf=.16f;
   accumulator+=Mathf.Min(.1f,Time.unscaledDeltaTime);
   bool changed=false;
   while(accumulator>=Road.Dt&&!a.lost&&!a.won){
    accumulator-=Road.Dt;changed=true;
    input.hold33=m.rightButton.isPressed;input.light=lightBuf>0;input.heavy=heavyBuf>0;input.roll=dodgeBuf>0;
    float old=a.lockTime,roll=a.roll;
    if(a.stop<=0){
     a.Step(input);Release31();input.pledge=false;input.recall=false;
     if(a.slotProcessed){
      if(input.place&&!a.slotAccepted)Say(a.OnStage?"旧武已留影":a.tickets<=0?"戏票 0/1":"同武   1 / 2 / 3");
      input.equip=0;input.place=false;
     }
     if(a.lockTime>old)lightBuf=heavyBuf=0;
     if(a.roll>roll)dodgeBuf=0;
     lightBuf-=Road.Dt;heavyBuf-=Road.Dt;dodgeBuf-=Road.Dt;
    }else a.Step(default);
    notice-=Road.Dt;
   }
   if(changed){Follow();phase=input.move.Len>.1f?Mathf.Sin(a.time*16):Mathf.MoveTowards(phase,0,.25f);live.Live(a,phase);}
  }
 }
}
