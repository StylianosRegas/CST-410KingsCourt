using KingsCourt.UnityLayer;
using KingsCourt.UnityLayer.FeelLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KingsCourt.EditorTools
{
    /// <summary>Builds Assets/Scenes/Feel_Lab.unity: a camera framed like the main play screen and one object per moment.</summary>
    public static class FeelLabSetup
    {
        private const string ScenePath = "Assets/Scenes/Feel_Lab.unity";

        [MenuItem("King's Court/Rebuild Feel_Lab Scene (overwrites tuned values)")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.09f, .22f, .17f);
            cam.transform.position = new Vector3(0, 0, -10);

            var canvasGo = new GameObject("FeelCanvas", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CardView.prefab");

            // Moment 1: the decisive choice (about once a round).
            var choice = Moment<EnactChoiceMoment>(canvas.transform, "The moment the King confirms the card to enact",
                "feel_enact_thud", Key.Digit1, .10f, .25f, .20f, .15f);
            var chosen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, choice.Stage);
            chosen.name = "ChosenCard";
            var rejected = (GameObject)PrefabUtility.InstantiatePrefab(prefab, choice.Stage);
            rejected.name = "RejectedCard";
            var so = new SerializedObject(choice);
            so.FindProperty("chosen").objectReferenceValue = chosen.GetComponent<CardView>();
            so.FindProperty("rejected").objectReferenceValue = rejected.GetComponent<CardView>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // Moment 2: the reveal.
            Moment<RoleRevealMoment>(canvas.transform, "The moment the executed player's loyalty card flips face up",
                "feel_reveal_snap", Key.Digit2, .20f, .60f, .12f, .45f);

            // Moment 3: the win (once per game, so it may take its time).
            Moment<JesterWinMoment>(canvas.transform, "The moment the Jester's execution ends the game",
                "feel_win_hit", Key.Digit3, .20f, .60f, .20f, .90f);

            new GameObject("DebugKeys", typeof(FeelLabDebugKeys));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("FEELLAB scene saved " + ScenePath);
        }

        private static T Moment<T>(Transform canvas, string header, string clip, Key key,
            float before, float anticipation, float impact, float settle) where T : FeelMoment
        {
            var root = new GameObject(header, typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            UiKit.Stretch((RectTransform)root.transform);
            var stage = UiKit.Rect(root.transform, "Stage");
            UiKit.Stretch(stage);

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/FeelLab/" + clip + ".wav");
            if (audio.clip == null) Debug.LogError("FEELLAB missing clip " + clip);

            var moment = root.AddComponent<T>();
            var so = new SerializedObject(moment);
            so.FindProperty("beforeSeconds").floatValue = before;
            so.FindProperty("anticipationSeconds").floatValue = anticipation;
            so.FindProperty("impactSeconds").floatValue = impact;
            so.FindProperty("settleSeconds").floatValue = settle;
            so.FindProperty("triggerKey").intValue = (int)key;
            so.FindProperty("impactSound").objectReferenceValue = audio;
            so.FindProperty("stage").objectReferenceValue = stage;
            so.ApplyModifiedPropertiesWithoutUndo();
            stage.gameObject.SetActive(false);
            return moment;
        }
    }
}
