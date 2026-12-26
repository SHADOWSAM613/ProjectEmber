namespace Ember.Roam {
 public static class Wheel31 {
  public static int Select(int current,int pending,float scroll){
   if(scroll==0)return pending;
   int slot=pending>0?pending-1:current;
   return 1+(slot+(scroll<0?1:2))%3;
  }
 }
}
