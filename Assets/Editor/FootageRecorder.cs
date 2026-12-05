using System;
using System.IO;
using System.Linq;
using KingsCourt.UnityLayer;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KingsCourt.EditorTools
{
    /// <summary>
    /// Records raw gameplay with Unity Recorder: the shipped scene, the real buttons, bots in the other seats and
    /// a script answering for the human. Needs a window (not -batchmode):
    /// Unity.exe -projectPath . -executeMethod KingsCourt.EditorTools.FootageRecorder.Record -footage C:/out/name
    /// </summary>
    public static class FootageRecorder
    {
        private const string Key = "kc_footage";
        private const float Think = 2.2f;
        private static float MaxSeconds { get { return SessionState.GetFloat(Key + "_max", 300f); } }
        private static RecorderController recorder;
        private static float loadedAt, started, next, overAt;
        private static bool refused;

        public static void Record()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-footage");
            SessionState.SetString(Key, i >= 0 ? args[i + 1] : Path.GetFullPath("Recordings/gameplay"));
            int m = Array.IndexOf(args, "-seconds");
            SessionState.SetFloat(Key + "_max", m >= 0 ? float.Parse(args[m + 1]) : 300f);
            EditorSceneManager.OpenScene("Assets/Scenes/KingsCourtTable.unity");
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            if (SessionState.GetString(Key, "") != "") EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            float now = Time.realtimeSinceStartup;
            // Unity reloads scripts once after Play starts here, which drops every button listener: start from a fresh scene.
            if (loadedAt == 0) { UnityEngine.SceneManagement.SceneManager.LoadScene("KingsCourtTable"); loadedAt = now; return; }
            if (now - loadedAt < 2f) return;
            if (recorder == null) { Begin(); started = now; next = now + 4f; return; }
            if (now - started > MaxSeconds || (overAt > 0 && now > overAt)) { End(); return; }
            if (now < next) return;
            next = now + Think;

            if (Find("GameOver") != null) { if (overAt == 0) overAt = now + 6f; return; }
            if (Press("Button START GAME") || Press("Button HOST GAME")) { next = now + 5f; return; }
            var panel = Find("DecisionPanel");
            if (panel != null) { Act(panel.transform); return; }
            var card = Hand().FirstOrDefault();
            if (!refused && card != null) { Click(card.gameObject); refused = true; }   // shows one refused move
        }

        private static void Begin()
        {
            Application.runInBackground = true;
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "gameplay";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings { Codec = CoreEncoderSettings.OutputCodec.MP4 };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.CaptureAudio = true;
            movie.OutputFile = SessionState.GetString(Key, "");
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = 30;
            settings.CapFrameRate = true;
            recorder = new RecorderController(settings);
            recorder.PrepareRecording();
            Debug.Log("FOOTAGE start " + recorder.StartRecording());
        }

        private static void End()
        {
            recorder.StopRecording();
            Debug.Log("FOOTAGE saved " + SessionState.GetString(Key, "") + " seconds=" + (Time.realtimeSinceStartup - started));
            SessionState.EraseString(Key);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        // Same clicks as the Play mode test: select, then confirm.
        private static void Act(Transform panel)
        {
            var confirm = panel.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == "Button CONFIRM");
            var body = panel.Find("Body");
            if (confirm != null)
            {
                if (confirm.interactable) { Click(confirm.gameObject); return; }
                var pick = body.GetComponentsInChildren<CardView>().FirstOrDefault() ?? Hand().FirstOrDefault();
                if (pick != null) Click(pick.gameObject);
                return;
            }
            var grid = body.Find("Grid");
            var yesNo = body.Find("YesNo");
            var button = grid != null ? grid.GetComponentsInChildren<Button>().FirstOrDefault()
                       : yesNo != null ? yesNo.GetComponentsInChildren<Button>().LastOrDefault() : null;
            if (button != null) Click(button.gameObject);
        }

        private static GameObject Find(string name) { return GameObject.Find(name); }

        private static CardView[] Hand()
        {
            var hand = Find("Hand");
            return hand == null ? new CardView[0] : hand.GetComponentsInChildren<CardView>();
        }

        private static bool Press(string name)
        {
            var go = Find(name);
            if (go != null) Click(go);
            return go != null;
        }

        private static void Click(GameObject go)
        {
            ExecuteEvents.Execute(go, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }
    }
}
