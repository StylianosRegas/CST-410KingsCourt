using UnityEngine;
using UnityEngine.InputSystem;

namespace KingsCourt.UnityLayer.FeelLab
{
    /// <summary>T toggles slow motion (Time.timeScale 0.1) for frame capture. The on-screen line lists the keys.</summary>
    public sealed class FeelLabDebugKeys : MonoBehaviour
    {
        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.tKey.wasPressedThisFrame) Time.timeScale = Time.timeScale < 1f ? 1f : .1f;
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(12, 8, 900, 24), "1 enact choice   2 reveal (one at a time)   4 reveal (all at once)   3 Jester win   T slow motion: " + (Time.timeScale < 1f ? "ON" : "off"));
        }

        private void OnDestroy() { Time.timeScale = 1f; }
    }
}
