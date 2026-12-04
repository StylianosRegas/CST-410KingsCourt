using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Throwaway greybox (branch test/seat-numbers only). Question: "When a die roll names a seat, can every player
// point to that seat without asking, every time in six turns?"  At most 12 objects: table, die, 5-10 seats.
// Space = roll the die (one roll per turn), S = swap two players, +/- = player count, R = restart.
public sealed class SeatNumbersGreybox : MonoBehaviour
{
    public int Players = 8;
    private readonly List<GameObject> made = new List<GameObject>();
    private readonly List<TextMesh> seatLabels = new List<TextMesh>();
    private int[] who;
    private TextMesh dieLabel;
    private int turn;

    public int ObjectCount { get { return made.Count; } }

    private void Start() { Build(); }

    public void Build()
    {
        foreach (var o in made) DestroyImmediate(o);
        made.Clear();
        seatLabels.Clear();
        turn = 0;
        who = new int[Players];
        for (int i = 0; i < Players; i++) who[i] = i + 1;

        Block("Table", Vector3.zero, new Vector3(9f, 4f, 1f), 0.45f);
        for (int i = 0; i < Players; i++)
        {
            // Seat 1 is the throne (top), the rest run clockwise.
            float a = Mathf.PI / 2f - i * 2f * Mathf.PI / Players;
            var seat = Block("Seat " + (i + 1), new Vector3(Mathf.Cos(a) * 6.2f, Mathf.Sin(a) * 3.6f, -1f),
                new Vector3(i == 0 ? 2.1f : 1.7f, 1.3f, 1f), 0.65f);
            seatLabels.Add(Label(seat, 0.11f));
        }
        var die = Block("Die", new Vector3(0f, 0f, -1f), new Vector3(2.6f, 2f, 1f), 0.8f);
        dieLabel = Label(die, 0.14f);
        dieLabel.text = "Space\nto roll";
        Refresh();
    }

    public void Roll()
    {
        turn++;
        dieLabel.text = "Turn " + turn + "\nSeat " + Random.Range(1, Players + 1);
    }

    public void Swap()
    {
        int a = Random.Range(0, Players), b = (a + Random.Range(1, Players)) % Players;
        (who[a], who[b]) = (who[b], who[a]);
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < Players; i++)
            seatLabels[i].text = (i + 1) + (i == 0 ? " THRONE" : "") + "\nPlayer " + (char)('A' + who[i] - 1);
    }

    private void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.spaceKey.wasPressedThisFrame) Roll();
        if (k.sKey.wasPressedThisFrame) Swap();
        if (k.rKey.wasPressedThisFrame) Build();
        int d = (k.equalsKey.wasPressedThisFrame ? 1 : 0) - (k.minusKey.wasPressedThisFrame ? 1 : 0);
        if (d != 0) { Players = Mathf.Clamp(Players + d, 5, 10); Build(); }
    }

    private GameObject Block(string name, Vector3 at, Vector3 size, float grey)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        go.transform.localScale = size;
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.color = new Color(grey, grey, grey);
        go.GetComponent<Renderer>().sharedMaterial = m;
        made.Add(go);
        return go;
    }

    // Text belongs to its block, so it does not count as another object.
    private static TextMesh Label(GameObject parent, float size)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        var s = parent.transform.localScale;
        go.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
        var t = go.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.fontSize = 48;
        t.characterSize = size;
        t.color = Color.black;
        return t;
    }
}
