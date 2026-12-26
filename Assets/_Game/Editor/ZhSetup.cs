using UnityEngine;
using UnityEditor;
namespace Ember.EditorTools
{
    public static class ZhSetup
    {
        public static void Build(){
            const string file="Assets/_Game/Resources/EmberZh.ttf";
            var importer=(TrueTypeFontImporter)AssetImporter.GetAtPath(file);
            if(importer.fontTextureCase!=FontTextureCase.Dynamic||!importer.includeFontData){
                importer.fontTextureCase=FontTextureCase.Dynamic;
                importer.includeFontData=true;importer.SaveAndReimport();
            }
            ZhUI.Warm();
            for(int i=0;i<12;i++){
                var key=(Relic)i;
                var d=AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/_Game/Settings/Run/"+key+".asset");
                if(!d||d.id!=key)throw new System.InvalidOperationException("Invalid relic "+key);
                string a=d.title,b=d.description;
                d.Configure(key);
                if(a!=d.title||b!=d.description)EditorUtility.SetDirty(d);
                Debug.Log("[ZH_RELIC] "+key+" "+d.title+" "+d.description);
            }
            AssetDatabase.SaveAssets();
            M5BSetup.Build();
            var run=Object.FindFirstObjectByType<RunDirector>();
            for(int i=0;i<12;i++){
                var d=run.library[i];
                if((int)d.id!=i||d.title[0]<0x4e00)throw new System.InvalidOperationException("Untranslated library "+i);
            }
            Debug.Log("[ZHSetup] PASS");
        }
    }
}
