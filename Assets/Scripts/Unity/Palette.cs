using UnityEngine;

namespace KingsCourt
{
    /// <summary>The five colours of the game. Read them through UiKit, never from here directly.</summary>
    public sealed class Palette : ScriptableObject
    {
        public Color32 Paper = new Color32(0xF2, 0xEB, 0xDA, 0xFF);
        public Color32 Ink = new Color32(0x1F, 0x1B, 0x2D, 0xFF);
        public Color32 Dominant = new Color32(0x5B, 0x2A, 0x86, 0xFF);   // royal purple
        public Color32 Secondary = new Color32(0x1F, 0x6F, 0x5C, 0xFF);  // court green
        public Color32 Accent = new Color32(0xE0, 0xA5, 0x26, 0xFF);     // gold: attention only, small areas
    }
}
