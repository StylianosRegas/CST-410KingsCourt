using System.IO;
using KingsCourt.UnityLayer;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace KingsCourt.EditorTools
{
    /// <summary>
    /// Builds the style assets (palette, TMP fonts, card prefab, palette scene and its capture). Safe to run again:
    /// existing assets are updated in place so their GUIDs do not change.
    /// Unity.exe -batchmode -projectPath . -executeMethod KingsCourt.EditorTools.StyleSetup.Run
    /// </summary>
    public static class StyleSetup
    {
        private const int W = 1920, H = 1080;
        private const string FontDir = "Assets/Resources/" + UiKit.FontFolder;
        private const string ScenePath = "Assets/Scenes/Palette.unity";
        private const string ShotPath = "Docs/Style/palette_scene.png";

        [MenuItem("King's Court/Style Setup")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(FontDir);
            AssetDatabase.Refresh();

            MakePalette();
            var regular = MakeFont("AtkinsonHyperlegible-Regular", UiKit.RegularName);
            var bold = MakeFont("AtkinsonHyperlegible-Bold", UiKit.BoldName);
            regular.fontWeightTable[7].regularTypeface = bold;   // index 7 = weight 700
            EditorUtility.SetDirty(regular);
            AssetDatabase.SaveAssets();

            CreatePrefabs.CreateCardPrefab();
            MakeScene();
            AssetDatabase.SaveAssets();   // last: the font atlases gained glyphs while rendering
            Debug.Log("Style setup done. Capture: " + ShotPath);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void MakePalette()
        {
            const string path = "Assets/Resources/Palette.asset";
            var fresh = ScriptableObject.CreateInstance<Palette>();
            var asset = AssetDatabase.LoadAssetAtPath<Palette>(path);
            if (asset == null) { AssetDatabase.CreateAsset(fresh, path); return; }
            EditorUtility.CopySerialized(fresh, asset);
            asset.name = "Palette";
            EditorUtility.SetDirty(asset);
            Object.DestroyImmediate(fresh);
        }

        private static TMP_FontAsset MakeFont(string ttf, string name)
        {
            string path = FontDir + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset != null) return asset;

            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/" + ttf + ".ttf");
            if (font == null) throw new FileNotFoundException("Missing font " + ttf);
            // One atlas (no multi-atlas): extra atlases created later would not be saved as sub-assets.
            asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTexture.name = name + " Atlas";
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.orthographic = true;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiKit.Paper;

            var canvas = new GameObject("Canvas", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.matchWidthOrHeight = .5f;
            var root = canvas.transform;

            Line(root, "KING'S COURT PALETTE", UiKit.Title, 40, FontStyle.Bold);
            string[] roles = { "Paper", "Ink", "Dominant", "Secondary", "Accent" };
            Color[] colors = { UiKit.Paper, UiKit.Ink, UiKit.Dominant, UiKit.Secondary, UiKit.Accent };
            for (int i = 0; i < roles.Length; i++)
            {
                var swatch = UiKit.Box(root, "Swatch " + roles[i], colors[i]);
                UiKit.Place(swatch, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2((i - 2) * 360, -130), new Vector2(320, 320));
                swatch.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
                bool light = roles[i] == "Paper" || roles[i] == "Accent";
                var label = UiKit.Label(swatch, roles[i] + "\n#" + ColorUtility.ToHtmlStringRGB(colors[i]), UiKit.Body, light ? UiKit.Ink : UiKit.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Stretch((RectTransform)label.transform);
            }

            Line(root, "Font: Atkinson Hyperlegible (SIL Open Font License)", UiKit.Body, 490, FontStyle.Normal);
            float y = 560;
            string[] names = { "Small", "Body", "Title" };
            int[] sizes = { UiKit.Small, UiKit.Body, UiKit.Title };
            for (int i = 0; i < sizes.Length; i++)
                foreach (var style in new[] { FontStyle.Normal, FontStyle.Bold })
                {
                    string weight = style == FontStyle.Bold ? "Bold" : "Regular";
                    Line(root, names[i] + " " + sizes[i] + " " + weight + ": The thronebearer picks one card. Il1 O0", sizes[i], y, style);
                    y += sizes[i] + 34;
                }

            Capture(cam);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void Line(Transform root, string text, int size, float top, FontStyle style)
        {
            var t = UiKit.Label(root, text, size, UiKit.Ink, TextAnchor.MiddleCenter, style);
            UiKit.Place((RectTransform)t.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -top), new Vector2(1760, size + 16));
        }

        private static void Capture(Camera cam)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(ShotPath));
            File.WriteAllBytes(ShotPath, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
