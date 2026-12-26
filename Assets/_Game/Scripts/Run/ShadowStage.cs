using UnityEngine;
namespace Ember {
    // Three tickets, one reservation and one fixed print. No timers use wall time.
    public sealed class ShadowStage {
        public int Tickets {get;private set;}
        public int Pledged {get;private set;}
        public Vector3 Spot,Anchor,Start,End,Target;
        public float Delay,Life;
        public bool Cut,FromRoll;
        public bool Waiting=>Delay>0;
        int last=int.MinValue;
        bool parry;
        public void ClearBoard(){Delay=Life=0;Cut=FromRoll=parry=false;}
        public void Reset(){ClearBoard();last=int.MinValue;Tickets=Pledged=0;}
        public bool Contact(int id){
            if(last==id)return false;
            last=id;Tickets=Mathf.Min(3,Tickets+1);return true;
        }
        public void Roll(Vector3 p){Anchor=p;Life=4;parry=true;}
        public bool Parry(){
            if(!parry || Life<=0)return false;
            parry=false;Tickets=Mathf.Min(3,Tickets+1);return true;
        }
        public bool Pledge(){
            if(Pledged!=0 || Tickets==0)return false;
            Pledged=Tickets;Tickets=0;return true;
        }
        public int Spend(){int n=Pledged;Pledged=0;return n;}
        public bool SetPrint(Vector3 p){
            if(Waiting)return false;
            Spot=p;Delay=.5f;return true;
        }
        public void Thread(Vector3 source,Vector3 target){
            FromRoll=Life>0 && Vector3.Distance(Anchor,target)<=10;
            Start=FromRoll?Anchor:source;
            Target=target;End=target+(target-Start).normalized*1.6f;
            Cut=true;Life=0;
        }
        public bool Advance(float dt){
            Life=Mathf.Max(0,Life-dt);
            if(!Waiting)return false;
            Delay-=dt;if(Delay>.00001f)return false;
            Delay=0;return true;
        }
    }
}
