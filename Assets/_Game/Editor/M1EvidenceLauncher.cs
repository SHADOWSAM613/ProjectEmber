#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ember.EditorTools
{
    /// <summary>
    /// Launches an Editor Play Mode session that captures M1 visual evidence and FPS measurements.
    /// Usage: Unity.exe -projectPath E:/ProjectEmber -executeMethod Ember.EditorTools.M1EvidenceLauncher.RunVisualEvidence
    /// </summary>
    public static class M1EvidenceLauncher
    {
        private static string Logs => RunPaths.Root + "/M1/logs";

        public static void RunVisualEvidence()
        {
            Directory.CreateDirectory(Logs);
            foreach (string name in new[] { "evidence.done", "evidence.request" })
            {
                string path = Path.Combine(Logs, name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/CombatTest.unity", OpenSceneMode.Single);
            File.WriteAllText(Path.Combine(Logs, "evidence.request"), "run");
            EditorApplication.delayCall += () =>
            {
                MaximizeGameView();
                EditorApplication.EnterPlaymode();
            };
        }

        private static void MaximizeGameView()
        {
            try
            {
                Type t = Type.GetType("UnityEditor.GameView,UnityEditor");
                if (t == null)
                {
                    return;
                }
                EditorWindow w = EditorWindow.GetWindow(t);
                if (w != null)
                {
                    w.maximized = true;
                    w.Focus();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[M1EvidenceLauncher] MaximizeGameView failed: " + e.Message);
            }
        }
    }
}
#endif
