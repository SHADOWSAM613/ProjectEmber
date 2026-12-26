using UnityEngine;
namespace Ember
{
    public sealed class ArenaHUD:MonoBehaviour
    {
        public RoomController room;
        GUIStyle small,title;
        void OnGUI(){
            if(!room||room.RunId==0)return;
            if(small==null){
                small=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold};
                title=new GUIStyle(small){fontSize=32,alignment=TextAnchor.MiddleCenter};
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float width=Screen.width/scale,height=Screen.height/scale;
            GUI.Box(new Rect(16,16,300,78),"");
            ZhUI.Draw(new Rect(30,22,270,26),$"生命    {room.HP.Current} / {room.HP.Max}",small);
            GUI.color=new Color(.95f,.36f,.16f);GUI.DrawTexture(new Rect(30,50,266f*room.HP.Current/room.HP.Max,5),Texture2D.whiteTexture);
            GUI.color=Color.white;
            float cd=room.player.Combat.HeavyRemaining;
            ZhUI.Draw(new Rect(30,59,280,25),cd>0?$"重击冷却   {cd:F1} 秒":"重击就绪",small);
            GUI.Box(new Rect(width-288,18,270,46),"");
            ZhUI.Draw(new Rect(width-271,28,250,24),$"波次  {room.WaveIndex} / {room.definition.waves.Length}     敌人  {room.AliveCount}",small);
            ZhUI.Draw(new Rect(25,height-41,650,28),"WASD 移动      左键轻击      右键重击      空格翻滚      R 重开",small);
            if(!room.Ended)ZhUI.Enemies(room,width,height);
            if(room.Ended){
                GUI.Box(new Rect(width/2-242,height/2-65,484,130),"");
                ZhUI.Draw(new Rect(0,height/2-60,width,120),room.State==ArenaState.Cleared?"竞技场通关\n按 R 再来一局":"挑战失败\n按 R 重试",title);
            }
            GUI.matrix=old;
        }
    }
}
