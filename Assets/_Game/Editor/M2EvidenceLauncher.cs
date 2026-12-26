#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ember.EditorTools
{
    /// <summary>
    /// Runs two consecutive Editor Play Mode sessions of CombatLab in one graphics session:
    /// session 1 captures B09 screenshots, the scripted Combat.csv trace and an R2 run;
    /// session 2 runs R2 without media capture.
    /// Launch: Unity.exe -projectPath E:/ProjectEmber -executeMethod Ember.EditorTools.M2EvidenceLauncher.Run
    /// </summary>
    [InitializeOnLoad]
    public static class M2EvidenceLauncher
    {
        public static string Root => Ember.RunPaths.Root + "/G0";
        private static string Logs { get { return Root + "/logs"; } }

        private const string KRun = "Ember.M2.Run";
        private const string KSession = "Ember.M2.Session";
        private const string KPlay = "Ember.M2.PlayCount";
        private const string KExiting = "Ember.M2.Exiting";
        private const string KNext = "Ember.M2.Next";

        static M2EvidenceLauncher()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnState;
        }

        public static void Run()
        {
            Directory.CreateDirectory(Logs);
            Directory.CreateDirectory(Root + "/screens");
            SessionState.SetInt(KRun, 1);
            SessionState.SetInt(KSession, 1);
            SessionState.SetInt(KPlay, 0);
            SessionState.SetInt(KExiting, 0);
            SessionState.SetFloat(KNext, 0f);
            File.WriteAllText(Logs + "/R2_Reentry.csv", "event,session,playCount,realtime,message\n");
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/CombatLab.unity", OpenSceneMode.Single);
            StartSession();
        }

        private static void StartSession()
        {
            int s = SessionState.GetInt(KSession, 1);
            File.WriteAllText(Logs + "/session.txt", s.ToString());
            string done = Logs + "/evidence.done";
            if (File.Exists(done))
            {
                File.Delete(done);
            }
            EditorApplication.delayCall += () =>
            {
                MaximizeGameView();
                EditorApplication.EnterPlaymode();
            };
        }

        private static void OnState(PlayModeStateChange st)
        {
            if (SessionState.GetInt(KRun, 0) == 0)
            {
                return;
            }
            if (st == PlayModeStateChange.EnteredPlayMode)
            {
                int p = SessionState.GetInt(KPlay, 0) + 1;
                SessionState.SetInt(KPlay, p);
                Append("enteredPlayMode", SessionState.GetInt(KSession, 1), p, "isPlaying=" + EditorApplication.isPlaying);
            }
            else if (st == PlayModeStateChange.EnteredEditMode)
            {
                Append("exitedPlayMode", SessionState.GetInt(KSession, 1), SessionState.GetInt(KPlay, 0), "isPlaying=" + EditorApplication.isPlaying);
            }
        }

        private static void Append(string ev, int session, int playCount, string msg)
        {
            try
            {
                File.AppendAllText(Logs + "/R2_Reentry.csv", ev + "," + session + "," + playCount + "," +
                                    DateTime.Now.ToString("HH:mm:ss.fff") + "," + msg + "\n");
            }
            catch (Exception)
            {
                // evidence logging must not break the run
            }
        }

        private static void Tick()
        {
            if (SessionState.GetInt(KRun, 0) == 0)
            {
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (Application.isPlaying)
            {
                if (SessionState.GetInt(KExiting, 0) == 0 && File.Exists(Logs + "/evidence.done"))
                {
                    SessionState.SetInt(KExiting, 1);
                    Append("doneDetected", SessionState.GetInt(KSession, 1), SessionState.GetInt(KPlay, 0), "requesting ExitPlaymode");
                    EditorApplication.ExitPlaymode();
                }
                return;
            }
            if (SessionState.GetInt(KExiting, 0) == 1 && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetInt(KExiting, 0);
                if (!File.Exists(Logs + "/evidence.done"))
                {
                    Append("exitWithoutDone", SessionState.GetInt(KSession, 1), SessionState.GetInt(KPlay, 0), "aborting");
                    SessionState.SetInt(KRun, 0);
                    EditorApplication.Exit(1);
                    return;
                }
                int s = SessionState.GetInt(KSession, 1);
                if (s < 2 && Environment.GetEnvironmentVariable("EMBER_F3_ONLY")!="1")
                {
                    SessionState.SetInt(KSession, s + 1);
                    SessionState.SetFloat(KNext, now + 1.5f);
                }
                else
                {
                    SessionState.SetInt(KRun, 0);
                    Append("allSessionsComplete", s, SessionState.GetInt(KPlay, 0), "exiting editor");
                    EditorApplication.Exit(0);
                }
                return;
            }
            float next = SessionState.GetFloat(KNext, 0f);
            if (next > 0f && now >= next)
            {
                SessionState.SetFloat(KNext, 0f);
                StartSession();
            }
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
                Debug.LogWarning("[M2EvidenceLauncher] MaximizeGameView failed: " + e.Message);
            }
        }
    }
}
#endif
