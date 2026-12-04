using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Creates Assets/Greybox/Test_SeatNumbers.unity and a mid-turn capture. Greybox branch only.
public static class GreyboxSetup
{
    public static void Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.8f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.25f, 0.25f);
        var box = new GameObject("Greybox").AddComponent<SeatNumbersGreybox>();
        EditorSceneManager.SaveScene(scene, "Assets/Greybox/Test_SeatNumbers.unity");

        Random.InitState(7);
        box.Build();
        if (box.ObjectCount > 12) throw new System.Exception("Greybox over 12 objects: " + box.ObjectCount);
        box.Swap(); box.Roll(); box.Roll(); box.Roll();

        var rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        Directory.CreateDirectory("Docs/Greybox");
        File.WriteAllBytes("Docs/Greybox/test_seat_numbers_turn3.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Debug.Log("GREYBOX objects=" + box.ObjectCount);
    }
}
