using UnityEngine;
namespace Ember
{
    // Shared unlit material. A fixed outline shows danger now, the inner stroke counts down.
    public sealed class EnemyTelegraph:MonoBehaviour
    {
        public bool Forge {get;set;}
        public Material ink;
        LineRenderer border,timer;
        Mesh mesh;
        Vector3[] points;
        Vector3 anchor;
        LineRenderer Line(string label,float width,Color color)
        {
            var g=new GameObject(label);
            g.transform.SetParent(transform,false);
            var l=g.AddComponent<LineRenderer>();
            l.sharedMaterial=ink;l.widthMultiplier=width;l.loop=true;
            l.startColor=l.endColor=color;l.useWorldSpace=true;
            return l;
        }
        public void Hide(){if(border)border.enabled=timer.enabled=false;if(mesh)mesh.Clear();}
        public void Show(Vector3 pos,Vector3 facing,Strike s,float length)
        {
            if(!border){
                border=Line("Boundary",.08f,new Color(1,.23f,.05f));
                timer=Line("Countdown",.06f,new Color(1,.8f,.17f));
                var fill=new GameObject("Danger");
                fill.transform.SetParent(transform,false);
                mesh=new Mesh{name="Danger polygon"};
                fill.AddComponent<MeshFilter>().sharedMesh=mesh;
                fill.AddComponent<MeshRenderer>().sharedMaterial=ink;
            }
            Hide();anchor=EnemyMotor.Flat(pos)+Vector3.up*.105f;
            var list=new System.Collections.Generic.List<Vector3>();
            if(s.type==MoveType.Charge || s.type==MoveType.Shot){
                Vector3 side=Vector3.Cross(Vector3.up,facing)*s.halfWidth;
                for(int j=0;j<=12;j++){
                    Vector3 w=Quaternion.AngleAxis(180f*j/12,Vector3.up)*side;
                    list.Add(anchor+w.normalized*EnemyMotor.Clear(pos,w.normalized,w.magnitude));
                }
                list.Reverse();
                for(int i=0;i<=16;i++){
                    Vector3 v=anchor+length*facing+Quaternion.AngleAxis(-180f*i/16,Vector3.up)*side;
                    Vector3 d=v-anchor;
                    list.Add(anchor+d.normalized*EnemyMotor.Clear(pos,d.normalized,d.magnitude));
                }
            }else{
                if(s.type==MoveType.Slash) list.Add(anchor);
                for(int i=0;i<=48;i++){
                    Vector3 d=Quaternion.AngleAxis(Mathf.Lerp(-s.halfWidth,s.halfWidth,i/48f),Vector3.up)*facing;
                    list.Add(anchor+d*EnemyMotor.Clear(pos,d,s.range));
                }
            }
            points=list.ToArray();
            int n=points.Length;
            border.positionCount=timer.positionCount=n;
            border.SetPositions(points);
            border.enabled=timer.enabled=true;
            var vtx=new Vector3[n+1];var colors=new Color[n+1];var ids=new int[3*n];
            vtx[n]=transform.InverseTransformPoint(anchor);
            for(int i=0;i<=n;i++){
                colors[i]=new Color(.95f,.06f,.015f,.23f);
                if(i==n)break;
                vtx[i]=transform.InverseTransformPoint(points[i]);
                ids[3*i]=n;ids[3*i+1]=i;ids[3*i+2]=(i+1)%n;
            }
            mesh.vertices=vtx;mesh.colors=colors;mesh.triangles=ids;SetProgress(0);
        }
        public void SetProgress(float f){
            if(Forge){
                float heat=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,f));
                border.startColor=border.endColor=Color.Lerp(new Color(1,.19f,.035f),new Color(1,.52f,.065f),heat);
                timer.startColor=timer.endColor=Color.Lerp(new Color(1,.66f,.11f),new Color(1,.98f,.72f),heat);
                timer.widthMultiplier=.071f+.038f*heat;
            }
            for(int i=0;i<points.Length;i++)timer.SetPosition(i,Vector3.Lerp(anchor,points[i],f)+Vector3.up*.01f);
        }
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }
}
