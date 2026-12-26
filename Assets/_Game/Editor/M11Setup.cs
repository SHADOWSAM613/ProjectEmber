using UnityEditor;
using UnityEngine;
namespace Ember.EditorTools
{
    public static class M11Setup
    {
        public static void Build(){
            M10Setup.Build();
            for(int i=1;i<=6;i++){
                string path="Assets/_Game/Resources/Court/Court"+i+".jpg";
                var t=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!t||t.textureShape!=TextureImporterShape.Texture2D)
                    throw new System.InvalidOperationException("M11 Texture2D "+path);
            }
            Debug.Log("[M11Setup] PASS");
        }
    }
}
