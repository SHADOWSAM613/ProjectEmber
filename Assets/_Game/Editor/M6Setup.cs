using UnityEngine;
using UnityEditor;
namespace Ember.EditorTools
{
    public static class M6Setup
    {
        public static void Build(){
            foreach(var key in ImpactRig.Assets){
                var path="Assets/_Game/Resources/EmberSound/"+key+".wav";
                var a=AssetImporter.GetAtPath(path) as AudioImporter;
                if(!a)throw new System.InvalidOperationException(path);
                var spec=a.defaultSampleSettings;
                if(spec.loadType!=AudioClipLoadType.DecompressOnLoad||spec.compressionFormat!=AudioCompressionFormat.PCM||
                   spec.sampleRateSetting!=AudioSampleRateSetting.PreserveSampleRate||a.loadInBackground){
                    spec.loadType=AudioClipLoadType.DecompressOnLoad;
                    spec.compressionFormat=AudioCompressionFormat.PCM;
                    spec.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                    a.defaultSampleSettings=spec;a.loadInBackground=false;a.SaveAndReimport();
                }
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if(!clip||clip.channels!=1||clip.frequency!=48000||clip.length<.09f)
                    throw new System.InvalidOperationException("Invalid audio: "+key);
            }
            ZhSetup.Build();
            Debug.Log("[M6Setup] PASS clips="+ImpactRig.Assets.Length);
        }
    }
}
