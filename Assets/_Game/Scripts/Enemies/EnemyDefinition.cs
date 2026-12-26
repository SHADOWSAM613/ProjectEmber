using UnityEngine;
namespace Ember
{
    public enum Species { Acolyte, Archer, Guardian, Regent }
    public enum MoveType { Slash, Shot, Charge, Slam, Eruption }
    public enum BrainState { Pursue, Reposition, Windup, Active, Recovery, Dead, Stopped }
    [System.Serializable]
    public struct Strike
    {
        public MoveType type;
        public int damage;
        public float windup,active,recovery,range,halfWidth,velocity,cooldown;
        public Strike(MoveType kind,int dmg,float w,float a,float r,float distance,float width,float speed=0,float cd=0)
        { type=kind;damage=dmg;windup=w;active=a;recovery=r;range=distance;halfWidth=width;velocity=speed;cooldown=cd; }
    }
    public sealed class EnemyDefinition:ScriptableObject
    {
        public Species kind;
        public int hp;
        public float radius,speed;
        public Strike primary,secondary;
        public void Defaults(Species k)
        {
            kind=k;
            switch(k){
                case Species.Acolyte: hp=60;radius=.35f;speed=3.2f;primary=new Strike(MoveType.Slash,10,.55f,.12f,.85f,2,45);break;
                case Species.Archer: hp=40;radius=.32f;speed=2.7f;primary=new Strike(MoveType.Shot,8,.75f,0,1.35f,20,.18f,8);break;
                case Species.Regent:
                    hp=900;radius=.62f;speed=2.65f;
                    primary=new Strike(MoveType.Charge,16,.90f,.60f,1.05f,6,1.05f,10,4);
                    secondary=new Strike(MoveType.Slash,14,.72f,.12f,.92f,3.45f,90);break;
                default: hp=180;radius=.55f;speed=2.1f;primary=new Strike(MoveType.Charge,18,1,.6f,1.3f,6,.9f,10,5);
                    secondary=new Strike(MoveType.Slam,16,.9f,.15f,1.4f,3.2f,180);break;
            }
        }
        public void Validate()
        {
            if(hp<=0||radius<=0||speed<=0||primary.windup<=0||primary.damage<=0||
                (kind==Species.Guardian&&secondary.windup<=0)) throw new System.InvalidOperationException(name+" invalid enemy configuration");
        }
    }
}
