#if UNITY_EDITOR
using System.Collections;
using System.IO;
using KingsCourt.UnityLayer.FeelLab;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KingsCourt.Tests
{
    /// <summary>
    /// Runs each Feel_Lab moment in Play mode at timeScale 0.1 and saves the camera image part-way through
    /// each of the four phases. Set the KC_FEEL_SHOTS environment variable to an output folder.
    /// </summary>
    public class FeelLabCaptureTests
    {
        private const int W = 1920, H = 1080;

        [TearDown]
        public void TearDown() { Time.timeScale = 1f; }

        [UnityTest]
        public IEnumerator CaptureTwelveFrames()
        {
            var dir = System.Environment.GetEnvironmentVariable("KC_FEEL_SHOTS");
            if (string.IsNullOrEmpty(dir)) dir = "Docs/FeelStrips";
            Directory.CreateDirectory(dir);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Feel_Lab.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var cam = Camera.main;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            yield return Strip<EnactChoiceMoment>(cam, rt, dir, "1_choice");
            yield return Strip<RoleRevealMoment>(cam, rt, dir, "2_reveal");
            yield return Strip<JesterWinMoment>(cam, rt, dir, "3_win");

            // Bag test, second version: everything at once. Captured on the first frames after the trigger.
            var reveal = Object.FindAnyObjectByType<RoleRevealMoment>(FindObjectsInactive.Include);
            Time.timeScale = .1f;
            reveal.PlayAllAtOnce();
            yield return null;
            yield return null;
            Save(cam, rt, Path.Combine(dir, "2_reveal_ALT_ALL_AT_ONCE.png"));

            cam.targetTexture = null;
            Object.Destroy(rt);
        }

        private IEnumerator Strip<T>(Camera cam, RenderTexture rt, string dir, string name) where T : FeelMoment
        {
            var moment = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(moment, "moment missing: " + name);
            Time.timeScale = .1f;
            moment.Play();
            for (int i = 0; i < 4; i++)
            {
                var phase = (FeelPhase)i;
                float deadline = Time.realtimeSinceStartup + 60f;
                // 70% through a phase shows what the phase does; the flip is caught after the face swaps.
                while (!(moment.Phase == phase && moment.Progress >= .7f))
                {
                    Assert.Less(Time.realtimeSinceStartup, deadline, "never reached " + phase + " in " + name);
                    Assert.IsTrue((int)moment.Phase <= i, "skipped past " + phase + " in " + name);
                    yield return null;
                }
                Save(cam, rt, Path.Combine(dir, name + "_" + (i + 1) + "_" + phase.ToString().ToUpperInvariant() + ".png"));
                Debug.Log("FEELSHOT " + name + " " + phase + " " + moment.DurationOf(phase).ToString("0.00"));
            }
            while (moment.Playing) yield return null;
            Debug.Log("FEELTOTAL " + name + " " + moment.TotalSeconds.ToString("0.00"));
        }

        private static void Save(Camera cam, RenderTexture rt, string path)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.Destroy(tex);
        }
    }
}
#endif
