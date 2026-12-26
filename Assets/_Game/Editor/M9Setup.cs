using UnityEngine;
namespace Ember.EditorTools
{
    public static class M9Setup
    {
        public static void Build(){
            M8Setup.Build();
            var run=Object.FindFirstObjectByType<DemoShell>().run;
            if(!run.GetComponent<RunPanel>()||!run.room.spawner.ink||run.library.Length!=12)
                throw new System.InvalidOperationException("Missing M9 bindings");
            for(int i=0;i<12;i++)if((int)run.library[i].id!=i)throw new System.InvalidOperationException("Relic index "+i);
            Debug.Log("[M9Setup] PASS");
        }
    }
}
