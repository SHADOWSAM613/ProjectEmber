using UnityEngine;
namespace Ember.EditorTools
{
    public static class M8Setup
    {
        public static void Build(){
            M7Setup.Build();
            foreach(string path in new[]{"Visual/Body","Visual/SwordPivot","Visual/Facing"}){
                var demo=Object.FindFirstObjectByType<DemoShell>();
                if(!demo||!demo.run.room.player.transform.Find(path))
                    throw new System.InvalidOperationException("M8 binding "+path);
            }
            Debug.Log("[M8Setup] PASS");
        }
    }
}
