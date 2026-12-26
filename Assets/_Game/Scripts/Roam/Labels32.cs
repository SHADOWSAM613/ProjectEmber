namespace Ember.Roam {
 // Logical coordinates at 1280 x 720. No heap allocations during HUD layout.
 public sealed class Labels32 {
  struct Block {public float x,y,w,h;}
  readonly Block[] used=new Block[128];int count;
  public int placed,skipped;
  public void Begin(){count=0;placed=skipped=0;}
  public void Reserve(float x,float y,float w,float h){
   if(count<used.Length)used[count++]=new Block{x=x,y=y,w=w,h=h};
  }
  public bool Put(float x,float y,float w,float h,out float left,out float top){
   left=top=0;
   for(int j=0;j<16;j++){
    float l=x-w*.5f+((j%3==0)?0:j%3==1?-w*.85f:w*.85f);
    float t=y-h-(j/3)*(h+4);
    // After the original nine attempts, stay close to the actor.
    if(j>=9){
     float side=(j%2==1?-1:1);
     float dx=w*.5f+27;
     if(j<13){l=x-w*.5f+side*dx;t=y+(j<11?0:14);}
     else if(j==13){l=x-w*.5f;t=y-h-3*(h+4);}
     else {l=x-w*.5f+side*dx;t=y-h*.5f;}
    }
    if(l<6||l+w>1274||t<5||t+h>643)continue;
    bool fits=count<used.Length;
    for(int k=0;fits&&k<count;k++){
     Block r=used[k];fits=l+w+2<=r.x||t+h+2<=r.y||l>=r.x+r.w+2||t>=r.y+r.h+2;
    }
    if(!fits)continue;
    left=l;top=t;Reserve(l,t,w,h);placed++;return true;
   }
   skipped++;return false;
  }
 }
}
