#if UNITY_EDITOR
using UnityEngine;
using System.IO;
using System.Text;
using System.Collections;
namespace Ember
{
    // JPG and real timestamps. Never changes game time or synthesizes missing frames.
    public sealed class FrameSequence : MonoBehaviour
    {
        public void Record(string dir,float seconds) => StartCoroutine(Write(dir,seconds));
        IEnumerator Write(string dir,float seconds)
        {
            Directory.CreateDirectory(dir);
            var log=new StringBuilder("frame,time,unityFrame\n");
            var end=new WaitForEndOfFrame();
            double start=Time.realtimeSinceStartupAsDouble,next=0;
            int i=0;
            Texture2D frame=null;
            try {
                while(true) {
                    yield return end;
                    double t=Time.realtimeSinceStartupAsDouble-start;
                    if(t<next) continue;
                    if(t>seconds) break;
                    if(frame==null) frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(dir,$"{i:D5}.jpg"),frame.EncodeToJPG(75));
                    log.AppendLine(System.FormattableString.Invariant($"{i},{t:F6},{Time.frameCount}"));
                    i++;
                    next=System.Math.Max(next+1d/32,t);
                }
            } finally {
                if(frame!=null) Destroy(frame);
                File.WriteAllText(Path.Combine(dir,"times.csv"),log.ToString());
            }
        }
    }
}
#endif
