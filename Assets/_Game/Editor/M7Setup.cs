using UnityEditor;
using UnityEngine;
namespace Ember.EditorTools
{
    public static class M7Setup
    {
        public static void Build(){
            M6Setup.Build();
            var s=Resources.Load<Shader>("EmberSweep");
            if(!s||s.name!="Ember/AshSweep"||ShaderUtil.ShaderHasError(s))
                throw new System.InvalidOperationException("Invalid EmberSweep shader");
            Debug.Log("[M7Setup] PASS "+s.name);
        }
    }
}
