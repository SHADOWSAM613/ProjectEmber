using System.Collections.Generic;
using UnityEngine;
namespace Ember
{
    // Each piece uses four shared swatches. Flat faces, no physics or rig dependencies.
    public static class ForgeMesh
    {
        sealed class Form
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<int>[] tris={new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            public int section, filter=-1;
            void Face(int c,Vector3 a,Vector3 b,Vector3 d){
                if(filter>=0 && filter!=section)return;
                int i=v.Count; v.Add(a);v.Add(b);v.Add(d);
                tris[c].Add(i);tris[c].Add(i+1);tris[c].Add(i+2);
            }
            // Parallel polygon caps, including off-axis and tapered pieces.
            public void Plate(int c,float x,float y,float z,float w,float h,float d,float taper=1,int sides=8,float lean=0){
                float step=2*Mathf.PI/sides;
                Vector3 bottom=new Vector3(x,y-h/2,z),top=bottom+new Vector3(0,h,lean);
                Vector3 Offset(int k){
                    float t=step*(k+.5f);
                    return new Vector3(Mathf.Sin(t)*w,0,Mathf.Cos(t)*d)*(.5f/Mathf.Cos(step*.5f));
                }
                for(int i=0;i<sides;i++){
                    var a=Offset(i);var b=Offset(i+1);
                    Face(c,top,top+a*taper,top+b*taper);Face(c,bottom,bottom+b,bottom+a);
                    Face(c,bottom+a,bottom+b,top+b*taper);Face(c,bottom+a,top+b*taper,top+a*taper);
                }
            }
            public void Bar(int c,Vector3 a,Vector3 b,float width,float end=1){
                var axis=(b-a).normalized;
                var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized*width*.5f;
                var y=Vector3.Cross(axis,x);
                Vector3[] q={x+y,y-x,-x-y,x-y};
                for(int i=0;i<4;i++){
                    var u=q[i];var t=q[(i+1)%4];
                    Face(c,a,a+t,a+u);Face(c,b,b+u*end,b+t*end);
                    Face(c,a+u,a+t,b+t*end);Face(c,a+u,b+t*end,b+u*end);
                }
            }
            public Mesh Bake(string label){
                var m=new Mesh{name="Forge_"+label};m.SetVertices(v);m.subMeshCount=4;
                for(int i=0;i<4;i++)m.SetTriangles(tris[i],i);
                m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        // Costume pieces are part of the same split meshes used by EmberMotion.
        static void Costume(Form f,int role){
            bool lead=role==4;
            foreach(int s in new[]{-1,1}){
                f.section=0;
                // Enamel brow and cheek on the face of each mask.
                f.Bar(0,V(s*.018f,1.568f,.279f),V(s*.205f,1.625f,.24f),.042f,.45f);
                f.Bar(2,V(s*.17f,1.49f,.226f),V(s*.04f,1.393f,.25f),.045f,.33f);
                if(lead){
                    // Twin pheasant plumes. Stepped ivory bands identify facing from above.
                    Vector3 prior=V(.14f*s,1.75f,-.02f);
                    for(int k=1;k<=9;k++){
                        float t=k/9f;
                        var next=V(s*(.14f+.39f*t+.08f*Mathf.Sin(t*Mathf.PI)),1.75f+.31f*Mathf.Sin(t*Mathf.PI)-.33f*t*t,-.02f-.98f*t);
                        f.Bar(k%3==0?2:k%3==1?0:3,prior,next,.055f,k==9?.15f:1);
                        prior=next;
                    }
                    f.Bar(1,V(s*.21f,1.68f,.03f),V(s*.46f,1.83f,-.19f),.12f,.14f);
                    f.Plate(3,s*.261f,1.723f,.065f,.116f,.116f,.116f,.65f,6);
                    f.section=s<0?1:2;
                    f.Bar(1,V(.33f*s,1.18f,-.045f),V(.57f*s,1.24f,-.41f),.18f,.18f);
                    f.Bar(2,V(.33f*s,1.265f,-.045f),V(.57f*s,1.26f,-.41f),.042f,.45f);
                    f.section=5;
                    f.Bar(1,V(s*.113f,1.12f,-.17f),V(s*.33f,.38f,-.65f),.167f,.25f);
                    f.Bar(2,V(s*.116f,1.14f,-.258f),V(s*.34f,.39f,-.68f),.032f,.28f);
                }else if(role==0){
                    f.Bar(0,V(.19f*s,1.67f,0),V(.29f*s,1.96f,-.12f),.146f,.04f);
                    f.Bar(2,V(.214f*s,1.72f,.02f),V(.26f*s,1.87f,-.06f),.047f,.2f);
                }else if(role==1){
                    for(int k=0;k<3;k++)
                        f.Bar(k==1?2:1,V(.16f*s,1.62f,-.05f),V((.31f+.07f*k)*s,1.99f-.115f*k,-.45f+.09f*k),.103f,.25f);
                }else if(role==2){
                    f.section=1;
                    f.Bar(2,V(0,1.31f,.657f),V(.35f*s,.93f,.657f),.067f);
                    f.Bar(2,V(.35f*s,.93f,.657f),V(0,.54f,.657f),.067f);
                    f.Bar(3,V(.18f*s,1.09f,.664f),V(.30f*s,1.12f,.664f),.061f,.2f);
                }else{
                    f.section=5;
                    f.Bar(2,V(.23f*s,.89f,-.15f),V(.70f*s,2.03f,-.47f),.057f);
                    f.Bar(1,V(.66f*s,1.90f,-.45f),V(.94f*s,1.31f,-.65f),.248f,.12f);
                    f.Bar(3,V(.62f*s,1.84f,-.58f),V(.88f*s,1.42f,-.68f),.046f,.2f);
                }
            }
            f.section=0;
            if(lead){
                f.Plate(1,0,1.824f,0,.277f,.12f,.3f,.68f,6);
                f.Plate(3,0,1.919f,.006f,.13f,.116f,.12f,.5f,6);
                f.Bar(2,V(0,1.58f,.28f),V(0,1.43f,.301f),.05f,.32f);
            }
        }
        // Flat articulated effigy, extruded in Y with separate shoulder pivots.
        public static Mesh Effigy(int part){
            var f=new Form();
            if(part==0){
                f.Plate(0,0,0,.40f,.44f,.055f,.44f,1,6);
                f.Plate(2,0,.034f,.40f,.347f,.033f,.327f,1,6);
                f.Plate(1,0,.065f,.60f,.48f,.042f,.118f,1,4);
                f.Plate(3,0,.086f,.648f,.113f,.038f,.132f,1,6);
                f.Plate(0,0,0,-.02f,.36f,.06f,.48f,1,6);
                f.Plate(1,0,.046f,-.015f,.292f,.04f,.42f,1,6);
                foreach(int s in new[]{-1,1}){
                    f.Bar(0,V(.04f*s,.059f,.4f),V(.14f*s,.059f,.46f),.042f,.48f);
                    f.Bar(2,V(.13f*s,.033f,.61f),V(.36f*s,.033f,.82f),.074f,.13f);
                    f.Bar(1,V(.06f*s,0,-.22f),V(.246f*s,0,-.53f),.158f,.46f);
                    f.Bar(0,V(.246f*s,0,-.53f),V(.33f*s,0,-.6f),.105f);
                    f.Bar(2,V(.13f*s,.086f,.13f),V(0,.086f,-.05f),.042f);
                }
            }else{
                float s=part==1?-1:1;
                f.Plate(3,0,.045f,0,.165f,.081f,.165f,1,8);
                f.Bar(1,V(0,0,0),V(.316f*s,0,-.077f),.153f,.72f);
                f.Bar(2,V(.316f*s,0,-.077f),V(.52f*s,0,.092f),.11f,.7f);
                f.Plate(0,.316f*s,.055f,-.077f,.106f,.035f,.106f,1,6);
                if(part==2){
                    f.Bar(0,V(.46f,0,.065f),V(.63f,0,.168f),.073f);
                    f.Bar(3,V(.61f,0,.15f),V(1.064f,0,.52f),.107f,.04f);
                }
            }
            return f.Bake("Effigy"+part);
        }
        public static Mesh Actor(int id,int part=-1){
            bool hero=id==4,bow=id==1,guard=id==2,king=id==3,large=guard||king;
            var f=new Form{filter=part};
            // 0 soot, 1 mantle, 2 trim, 3 hot core
            foreach(int s in new[]{-1,1}){
                f.section=s<0?3:4;
                f.Plate(0,s*.165f,.24f,s*.075f,.21f,.45f,.31f,.81f,6);
                f.Plate(2,s*.165f,.33f,s*.075f,.215f,.065f,.3f,.9f,6);
                f.section=5;
                f.Plate(1,s*.165f,.61f,-.22f,.31f,.88f,.19f,.71f,4,.14f);
                f.section=s<0?1:2;
                f.Plate(0,s*.35f,.94f,.17f,.21f,.45f,.25f,.97f,6,-.17f);
                f.Plate(2,s*.35f,.87f,.195f,.226f,.105f,.27f,1,6,-.04f);
                f.Plate(2,s*.35f,1.163f,0,.325f,.093f,.44f,.95f,6);
                f.Plate(large?2:1,s*.35f,1.27f,0,.32f,.16f,.43f,.54f,6);
                if(large)f.Bar(2,V(s*.36f,1.29f,0),V(s*.58f,1.56f,-.1f),.14f,.07f);
            }
            f.section=0;
            f.Plate(1,0,.61f,0,.69f,.46f,.55f,.64f);
            f.Plate(2,0,.811f,0,.51f,.095f,.41f);
            f.Plate(0,0,1.048f,0,.46f,.41f,.39f,1.48f);
            f.Plate(1,0,1.162f,.015f,.61f,.21f,.56f,1.07f);
            f.Plate(3,0,1.104f,.321f,.128f,.22f,.092f,.34f,4);
            f.Plate(2,0,1.316f,0,.57f,.114f,.56f,.97f);
            f.Plate(0,0,1.526f,0,.44f,.37f,.46f,1.08f);
            f.Plate(3,0,1.541f,.24f,.356f,.066f,.054f,1,4);
            f.Plate(hero||guard?2:1,0,1.724f,-.01f,.535f,.242f,.56f,bow?.12f:.61f,8,bow?-.21f:0);
            if(hero){
                f.Bar(3,V(0,1.796f,.22f),V(0,1.87f,-.34f),.099f,.67f);
                f.Bar(1,V(0,1.86f,-.32f),V(0,1.51f,-.65f),.105f,.16f);
                f.section=6;
                foreach(int s in new[]{-1,1})f.Bar(3,V(s*.19f,.07f,.6f),V(0,.07f,.86f),.058f,.65f);
            }else if(bow){
                f.section=2;
                for(int s=-1;s<=1;s+=2){
                    f.Bar(2,V(.32f,.96f,.51f),V(.32f+s*.49f,.96f,.35f),.069f);
                    f.Bar(2,V(.32f+s*.49f,.96f,.35f),V(.32f+s*.65f,.96f,.08f),.063f,.3f);
                }
                f.Bar(3,V(.32f,.96f,.14f),V(.32f,.96f,.86f),.064f,.4f);
            }else if(guard){
                f.section=1;
                f.Plate(2,0,.88f,.43f,1.18f,1.16f,.32f,.96f,6);
                f.Plate(1,0,.89f,.464f,1.06f,1.02f,.33f,.96f,6);
                f.Plate(3,0,.92f,.64f,.16f,.68f,.05f,1,4);
            }else if(king){
                for(int i=0;i<7;i++){
                    float a=i*2*Mathf.PI/7;
                    var dir=V(Mathf.Sin(a),0,Mathf.Cos(a));
                    f.Bar(2,V(0,1.68f,0)+dir*.237f,V(0,2.096f,0)+dir*.39f,.132f,.09f);
                }
                f.Plate(3,0,1.86f,0,.33f,.25f,.33f,.2f);
                for(int s=-1;s<=1;s+=2){f.section=s<0?1:2;f.Bar(3,V(s*.37f,.91f,.2f),V(s*.56f,.83f,1.18f),.165f,.11f);}
            }else{
                f.section=2;
                f.Bar(2,V(.35f,.93f,.13f),V(.59f,1.15f,.78f),.135f,.05f);
                f.section=5;
                f.Bar(1,V(0,1.71f,-.11f),V(0,1.26f,-.53f),.21f,.1f);
            }
            Costume(f,id);return f.Bake("Actor"+id+"_"+part);
        }
        public static Mesh Blade(){
            var f=new Form();
            f.Bar(0,V(0,0,-.12f),V(0,0,.31f),.079f);
            f.Bar(2,V(-.246f,0,.28f),V(.246f,0,.28f),.085f);
            f.Bar(1,V(0,0,.31f),V(0,0,.94f),.141f,.56f);
            f.Bar(3,V(0,0,.94f),V(0,0,1.08f),.08f,.09f);
            f.Bar(3,V(0,.075f,.31f),V(0,.042f,.94f),.024f,.65f);
            foreach(int s in new[]{-1,1}){
                f.Bar(2,V(s*.128f,0,.28f),V(s*.305f,0,.395f),.065f,.145f);
                f.Bar(3,V(s*.095f,0,.28f),V(s*.18f,0,.218f),.05f,.24f);
            }
            f.Bar(2,V(0,.034f,-.1f),V(-.104f,.017f,-.282f),.057f,.23f);
            return f.Bake("Blade");
        }
        public static Mesh Tower(){
            var f=new Form();
            f.Plate(0,0,1,0,2,2,2,1,4);
            f.Plate(2,0,.23f,0,2.024f,.11f,2.024f,1,4);
            f.Plate(1,0,1.88f,0,2.026f,.18f,2.026f,1,4);
            f.Plate(2,0,2.012f,0,1.53f,.024f,1.53f,1,4);
            f.Plate(0,0,2.029f,0,1.46f,.021f,1.46f,1,4);
            foreach(int s in new[]{-1,1}){
                f.Bar(2,V(s*.39f,2.05f,0),V(0,2.05f,.54f),.054f);
                f.Bar(2,V(s*.39f,2.05f,0),V(0,2.05f,-.54f),.054f);
            }
            f.Plate(3,0,2.069f,0,.145f,.04f,.29f,1,6);
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f;
                var d=V(Mathf.Cos(a),0,Mathf.Sin(a));
                f.Bar(2,d*.84f+Vector3.up*1.99f,d*1.18f+Vector3.up*2.21f,.081f,.27f);
                f.Plate(3,d.x*1.074f,1.85f,d.z*1.074f,.2f,.33f,.2f,.9f,6);
            }
            return f.Bake("Seal");
        }
    }
}
