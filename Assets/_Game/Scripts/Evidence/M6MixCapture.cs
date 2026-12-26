#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;
using System.IO;
namespace Ember.Evidence
{
    // Output bus only. Record a bounded mono fold-down of the game's own mix, no device input.
    public sealed class M6MixCapture:MonoBehaviour
    {
        int rate;
        float[] buffer;
        volatile int filled;
        volatile bool capture;
        float peak;
        public void Arm(){
            rate=AudioSettings.outputSampleRate;
            if(rate<8000)return;
            buffer=new float[rate*14];capture=true;
        }
        void OnAudioFilterRead(float[] data,int channels){
            if(!capture||channels<1)return;
            int p=filled;
            for(int i=0;i+channels<=data.Length&&p<buffer.Length;i+=channels){
                float x=0;
                for(int j=0;j<channels;j++){
                    float a=data[i+j];x+=a;
                    if(a>peak)peak=a;
                    if(-a>peak)peak=-a;
                }
                buffer[p++]=x/channels;
            }
            filled=p;
            if(p==buffer.Length)capture=false;
        }
        public string Export(string dir){
            capture=false;
            int n=filled;
            if(n==0)return "REVIEW no audio samples";
            using(var w=new BinaryWriter(File.Create(Path.Combine(dir,"GameMix.wav")))){
                w.Write(0x46464952);w.Write(36+2*n);w.Write(0x45564157);w.Write(0x20746d66);
                w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);
                w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(2*n);
                for(int i=0;i<n;i++)w.Write((short)(Mathf.Clamp(buffer[i],-1,1)*32767));
            }
            return (peak>.98f||peak<.005f||n<rate*10?"REVIEW":"OK")+System.FormattableString.Invariant($" rate={rate} samples={n} peak={peak:F5}");
        }
    }
}
#endif
