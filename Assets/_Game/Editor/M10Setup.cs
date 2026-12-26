using UnityEditor;
using UnityEngine;
namespace Ember.EditorTools
{
    public static class M10Setup
    {
        public static void Build(){
            for(int i=1;i<=6;i++){
                string path="Assets/_Game/Resources/Court/Court"+i+".jpg";
                var t=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!t)throw new System.InvalidOperationException(path);
                if(t.textureShape!=TextureImporterShape.Texture2D||!t.mipmapEnabled||t.isReadable||!t.sRGBTexture||t.wrapMode!=TextureWrapMode.Clamp||
                   t.maxTextureSize!=2048||t.filterMode!=FilterMode.Trilinear||t.anisoLevel!=4||t.textureCompression!=TextureImporterCompression.CompressedHQ){
                    t.textureShape=TextureImporterShape.Texture2D;t.mipmapEnabled=true;t.isReadable=false;t.sRGBTexture=true;
                    t.wrapMode=TextureWrapMode.Clamp;t.maxTextureSize=2048;
                    t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.textureCompression=TextureImporterCompression.CompressedHQ;
                    t.SaveAndReimport();
                }
                var image=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(!image||image.width!=2048||image.height!=2048)throw new System.InvalidOperationException("M10 size "+i);
            }
            M9Setup.Build();
            var owner=Object.FindFirstObjectByType<DemoShell>().run;
            if(owner.room.GetComponent<RunDirector>()!=owner||!GameObject.Find("Floor"))throw new System.InvalidOperationException("M10 scene");
            Debug.Log("[M10Setup] PASS");
        }
    }
}
