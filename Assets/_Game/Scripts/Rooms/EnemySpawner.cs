using UnityEngine;
using System.Collections.Generic;
namespace Ember
{
    public sealed class EnemySpawner:MonoBehaviour
    {
        public EnemyBrain[] prefabs;
        public EmberBolt bolt;
        public Material ink;
        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<GameObject> markers=new List<GameObject>();
        Wave wave;
        public int Pending=>positions.Count;
        public Vector3 Point(int index)=>positions[index];
        bool Valid(Vector3 p,Vector3 player){
            if(EnemyMotor.Flat(p-player).sqrMagnitude<16 || Mathf.Abs(p.x)>14 || Mathf.Abs(p.z)>14)return false;
            if(Physics.CheckSphere(EnemyMotor.Chest(p),.65f,1,QueryTriggerInteraction.Ignore))return false;
            foreach(Vector3 q in positions)if((q-p).sqrMagnitude<2.25f)return false;
            return true;
        }
        Vector3 Pick(Vector3 p,Vector3 player){
            if(Valid(p,player))return p;
            foreach(Vector3 q in new[]{new Vector3(8,0,5),new Vector3(-8,0,5),new Vector3(8,0,-5),new Vector3(-8,0,-5),Vector3.right*6,Vector3.left*6,Vector3.forward*8,Vector3.back*8})
                if(Valid(q,player))return q;
            for(int x=-13;x<=13;x+=2)for(int z=-13;z<=13;z+=2){
                var q=new Vector3(x,0,z);if(Valid(q,player))return q;
            }
            throw new System.InvalidOperationException("No valid spawn position");
        }
        public void Prepare(Wave next,Vector3 player){
            Clear();wave=next;
            foreach(var slot in next.slots){
                var pos=Pick(slot.Position,player);
                positions.Add(pos);
                var g=new GameObject("Arrival");g.transform.SetParent(transform);
                var l=g.AddComponent<LineRenderer>();
                l.sharedMaterial=ink;l.loop=true;l.positionCount=32;l.widthMultiplier=.085f;
                l.startColor=l.endColor=new Color(1,.68f,.17f);
                for(int i=0;i<32;i++)l.SetPosition(i,pos+Vector3.up*.07f+Quaternion.Euler(0,i*11.25f,0)*Vector3.forward*.72f);
                markers.Add(g);
            }
        }
        public bool SpawnWave(RoomController room){
            foreach(Vector3 p in positions)
                if(EnemyMotor.Flat(p-room.player.transform.position).sqrMagnitude<4){Prepare(wave,room.player.transform.position);return false;}
            for(int i=0;i<positions.Count;i++){
                var e=Instantiate(prefabs[(int)wave.slots[i].kind],positions[i],Quaternion.identity);
                room.Register(e);
            }
            Clear();Physics.SyncTransforms();return true;
        }
        public void Clear(){
            foreach(var g in markers){g.SetActive(false);Destroy(g);}
            markers.Clear();positions.Clear();
        }
    }
}
