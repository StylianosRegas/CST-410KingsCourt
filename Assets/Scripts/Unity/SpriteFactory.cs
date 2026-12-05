using System;
using System.Collections.Generic;
using KingsCourt.Core;
using UnityEngine;

namespace KingsCourt.UnityLayer
{
    /// <summary>
    /// Generates every sprite in code (no imported art needed) so the table works out of the box.
    /// Swap these for real art later; the rest of the view only asks for sprites by role.
    /// </summary>
    public static class SpriteFactory
    {
        private const int Size = 160;
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        private delegate bool Shape(float x, float y);

        private struct Layer
        {
            public Color Color;
            public Shape Shape;
            public Layer(Color c, Shape s) { Color = c; Shape = s; }
        }

        // ------------------------------------------------------------ public sprites

        public static Sprite White { get { return Get("white", () => Draw(4, new[] { new Layer(Color.white, (x, y) => true) }, 4)); } }
        public static Sprite Circle { get { return Get("circle", () => Draw(Size, new[] { new Layer(Color.white, Disc(.5f, .5f, .5f)) }, Size)); } }
        public static Sprite Ring { get { return Get("ring", () => Draw(Size, new[] { new Layer(Color.white, Annulus(.5f, .5f, .5f, .4f)) }, Size)); } }

        public static Sprite Pawn
        {
            get
            {
                return Get("pawn", () => Draw(Size, new[]
                {
                    new Layer(Color.white, Disc(.5f, .72f, .17f)),
                    new Layer(Color.white, Poly(.30f, .12f, .70f, .12f, .60f, .5f, .40f, .5f)),
                    new Layer(Color.white, Rect(.24f, .08f, .76f, .16f)),
                }, Size));
            }
        }

        public static Sprite CardBack
        {
            get
            {
                return Get("cardback", () => Draw(Size, new[]
                {
                    new Layer(UiKit.Paper, Rect(.12f, .05f, .88f, .95f)),
                    new Layer(UiKit.Dominant, Rect(.2f, .13f, .80f, .87f)),
                    new Layer(UiKit.Paper, Poly(.5f, .3f, .64f, .5f, .5f, .7f, .36f, .5f)),
                }, Size));
            }
        }

        public static Sprite Icon(Role role)
        {
            return Get("icon_" + role, () => Draw(Size, IconLayers(role), Size));
        }

        // ------------------------------------------------------------ role pieces

        // Silhouettes are Paper so they read on every team disc; Ink only cuts detail inside them.
        private static Layer[] IconLayers(Role role)
        {
            Color paper = UiKit.Paper, ink = UiKit.Ink, soft = UiKit.Fade(UiKit.Paper, .6f);
            switch (role)
            {
                case Role.King: // crown
                    return new[]
                    {
                        new Layer(paper, Poly(.16f, .28f, .16f, .74f, .34f, .54f, .5f, .8f, .66f, .54f, .84f, .74f, .84f, .28f)),
                        new Layer(paper, Rect(.16f, .2f, .84f, .34f)),
                        new Layer(ink, Rect(.16f, .33f, .84f, .36f)),
                        new Layer(ink, Disc(.5f, .27f, .045f)),
                        new Layer(ink, Disc(.3f, .27f, .035f)),
                        new Layer(ink, Disc(.7f, .27f, .035f)),
                        new Layer(paper, Disc(.16f, .77f, .05f)),
                        new Layer(paper, Disc(.5f, .83f, .05f)),
                        new Layer(paper, Disc(.84f, .77f, .05f)),
                    };
                case Role.Queen: // tiara with a gem
                    return new[]
                    {
                        new Layer(paper, Poly(.18f, .3f, .27f, .62f, .38f, .46f, .5f, .74f, .62f, .46f, .73f, .62f, .82f, .3f)),
                        new Layer(paper, Rect(.18f, .22f, .82f, .32f)),
                        new Layer(ink, Disc(.5f, .5f, .07f)),
                        new Layer(paper, Disc(.27f, .64f, .03f)),
                        new Layer(paper, Disc(.73f, .64f, .03f)),
                        new Layer(paper, Disc(.5f, .77f, .035f)),
                    };
                case Role.Knight: // sword
                    return new[]
                    {
                        new Layer(paper, Poly(.45f, .3f, .55f, .3f, .55f, .78f, .5f, .9f, .45f, .78f)),
                        new Layer(ink, Rect(.49f, .34f, .51f, .78f)),
                        new Layer(paper, Rect(.3f, .26f, .7f, .33f)),
                        new Layer(paper, Rect(.465f, .1f, .535f, .27f)),
                        new Layer(paper, Disc(.5f, .09f, .045f)),
                    };
                case Role.Elder: // hourglass
                    return new[]
                    {
                        new Layer(paper, Poly(.32f, .8f, .68f, .8f, .52f, .5f, .48f, .5f)),
                        new Layer(paper, Poly(.48f, .5f, .52f, .5f, .68f, .2f, .32f, .2f)),
                        new Layer(ink, Poly(.4f, .74f, .6f, .74f, .5f, .56f)),
                        new Layer(ink, Poly(.5f, .44f, .6f, .23f, .4f, .23f)),
                        new Layer(paper, Rect(.26f, .8f, .74f, .87f)),
                        new Layer(paper, Rect(.26f, .13f, .74f, .2f)),
                    };
                case Role.CourtWizard: // pointed hat with star
                    return new[]
                    {
                        new Layer(paper, Poly(.5f, .92f, .62f, .5f, .7f, .3f, .3f, .3f, .38f, .55f)),
                        new Layer(paper, Ellipse(.5f, .28f, .36f, .07f)),
                        new Layer(ink, Rect(.31f, .32f, .69f, .38f)),
                        new Layer(ink, Star(.5f, .56f, .09f, .036f, 5)),
                    };
                case Role.Prince: // signet ring with a gem
                    return new[]
                    {
                        new Layer(paper, Annulus(.5f, .36f, .27f, .17f)),
                        new Layer(paper, Rect(.4f, .58f, .6f, .66f)),
                        new Layer(paper, Poly(.5f, .9f, .62f, .76f, .5f, .6f, .38f, .76f)),
                        new Layer(ink, Poly(.5f, .84f, .55f, .77f, .5f, .7f, .45f, .77f)),
                    };
                case Role.Nobleman: // money bag
                    return new[]
                    {
                        new Layer(paper, Disc(.5f, .36f, .28f)),
                        new Layer(paper, Poly(.4f, .58f, .6f, .58f, .58f, .72f, .42f, .72f)),
                        new Layer(ink, Rect(.36f, .66f, .64f, .72f)),
                        new Layer(paper, Poly(.36f, .72f, .64f, .72f, .7f, .84f, .3f, .84f)),
                        new Layer(ink, Disc(.5f, .34f, .13f)),
                        new Layer(paper, Rect(.485f, .26f, .515f, .42f)),
                    };
                case Role.Jester: // three-pronged hat with bells
                    return new[]
                    {
                        new Layer(paper, Poly(.26f, .4f, .1f, .74f, .46f, .4f)),
                        new Layer(paper, Poly(.36f, .4f, .5f, .84f, .64f, .4f)),
                        new Layer(paper, Poly(.54f, .4f, .9f, .74f, .74f, .4f)),
                        new Layer(paper, Rect(.24f, .26f, .76f, .42f)),
                        new Layer(ink, Rect(.24f, .39f, .76f, .42f)),
                        new Layer(paper, Disc(.1f, .76f, .06f)),
                        new Layer(paper, Disc(.5f, .86f, .06f)),
                        new Layer(paper, Disc(.9f, .76f, .06f)),
                    };
                case Role.Prophet: // crystal ball on a stand
                    return new[]
                    {
                        new Layer(paper, Disc(.5f, .58f, .28f)),
                        new Layer(ink, Disc(.4f, .68f, .07f)),
                        new Layer(paper, Poly(.32f, .28f, .68f, .28f, .6f, .38f, .4f, .38f)),
                        new Layer(paper, Rect(.28f, .2f, .72f, .28f)),
                    };
                case Role.Beggar: // bowl with coins
                    return new[]
                    {
                        new Layer(paper, HalfDisc(.5f, .58f, .32f)),
                        new Layer(ink, Rect(.18f, .54f, .82f, .57f)),
                        new Layer(paper, Rect(.38f, .22f, .62f, .28f)),
                        new Layer(paper, Disc(.34f, .68f, .07f)),
                        new Layer(paper, Disc(.52f, .74f, .07f)),
                        new Layer(paper, Disc(.68f, .66f, .05f)),
                    };
                case Role.Reaper: // hooded skull with a scythe blade
                    return new[]
                    {
                        new Layer(paper, Disc(.5f, .58f, .22f)),
                        new Layer(ink, Disc(.41f, .6f, .055f)),
                        new Layer(ink, Disc(.59f, .6f, .055f)),
                        new Layer(ink, Poly(.44f, .46f, .56f, .46f, .5f, .4f)),
                        new Layer(soft, Poly(.5f, .9f, .66f, .5f, .5f, .58f, .34f, .5f)),
                        new Layer(paper, Poly(.62f, .7f, .86f, .78f, .8f, .9f, .6f, .82f)),
                        new Layer(paper, Rect(.6f, .18f, .66f, .74f)),
                    };
                case Role.Lovers: // two interlocking hearts
                    return new[]
                    {
                        new Layer(paper, Heart(.38f, .5f, .3f)),
                        new Layer(soft, Heart(.62f, .5f, .3f)),
                    };
                case Role.Medium: // a pale spirit, communing with the dead
                    return new[]
                    {
                        new Layer(paper, Disc(.5f, .62f, .22f)),
                        new Layer(paper, Rect(.28f, .32f, .72f, .62f)),
                        new Layer(paper, Poly(.28f, .38f, .36f, .22f, .44f, .38f, .5f, .2f, .56f, .38f, .64f, .22f, .72f, .38f)),
                        new Layer(ink, Disc(.41f, .6f, .035f)),
                        new Layer(ink, Disc(.59f, .6f, .035f)),
                    };
            }
            return new Layer[0];
        }

        // ------------------------------------------------------------ card art window (Build 6: one icon per CardCategory)

        /// <summary>Build 6's art window: a simple procedural icon per CardCategory, same drawing approach as
        /// the role icons above - no imported art, matching Assets/Downloads's Card Anatomy Workshop rule that
        /// every category distinction must also be a shape, not just a colour.</summary>
        public static Sprite CategoryIcon(CardCategory c)
        {
            return Get("cat_" + c, () => Draw(Size, CategoryIconLayers(c), Size));
        }

        private static Layer[] CategoryIconLayers(CardCategory c)
        {
            var ink = Color.white;
            switch (c)
            {
                case CardCategory.Execute: // X
                    return new[]
                    {
                        new Layer(ink, Bar(.24f, .76f, .76f, .24f, .07f)),
                        new Layer(ink, Bar(.24f, .24f, .76f, .76f, .07f)),
                    };
                case CardCategory.Reveal: // eye
                    // Two equal circles overlapping always make a lens taller than it is wide along the
                    // line joining their centers (the vesica piscis is tall, not wide) - offsetting the
                    // centers sideways (as this used to) draws a tall teardrop, not a wide eye. Offsetting
                    // them vertically instead makes the lens wide, which is what an eye actually looks like.
                    return new[]
                    {
                        new Layer(ink, (x, y) => Disc(.5f, .32f, .34f)(x, y) && Disc(.5f, .68f, .34f)(x, y) && !Disc(.5f, .5f, .1f)(x, y)),
                    };
                case CardCategory.Cards: // stack of two cards
                    return new[]
                    {
                        new Layer(new Color(1, 1, 1, .55f), Rect(.42f, .18f, .86f, .72f)),
                        new Layer(ink, Rect(.14f, .28f, .58f, .82f)),
                    };
                case CardCategory.NextRound: // clock
                    return new[]
                    {
                        new Layer(ink, Annulus(.5f, .5f, .36f, .27f)),
                        new Layer(ink, Bar(.5f, .5f, .5f, .74f, .045f)),
                        new Layer(ink, Bar(.5f, .5f, .67f, .5f, .045f)),
                    };
                default: // Seats: swap arrows
                    return new[]
                    {
                        new Layer(ink, Bar(.18f, .36f, .68f, .36f, .05f)),
                        new Layer(ink, Poly(.68f, .22f, .68f, .5f, .86f, .36f)),
                        new Layer(ink, Bar(.32f, .64f, .82f, .64f, .05f)),
                        new Layer(ink, Poly(.32f, .5f, .32f, .78f, .14f, .64f)),
                    };
            }
        }

        /// <summary>A straight bar from (x0,y0) to (x1,y1), half-width hw - the one primitive the shapes
        /// above needed that Poly/Rect/Disc didn't already give us (a rotated rectangle).</summary>
        private static Shape Bar(float x0, float y0, float x1, float y1, float hw)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            float nx = -dy / len * hw, ny = dx / len * hw;
            return Poly(x0 + nx, y0 + ny, x1 + nx, y1 + ny, x1 - nx, y1 - ny, x0 - nx, y0 - ny);
        }

        // ------------------------------------------------------------ shape helpers (unit square, y up)

        private static Shape Disc(float cx, float cy, float r) { return (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r; }
        private static Shape Annulus(float cx, float cy, float ro, float ri) { return (x, y) => { float d = (x - cx) * (x - cx) + (y - cy) * (y - cy); return d <= ro * ro && d >= ri * ri; }; }
        private static Shape Rect(float x0, float y0, float x1, float y1) { return (x, y) => x >= x0 && x <= x1 && y >= y0 && y <= y1; }
        private static Shape Ellipse(float cx, float cy, float rx, float ry) { return (x, y) => { float a = (x - cx) / rx, b = (y - cy) / ry; return a * a + b * b <= 1f; }; }
        private static Shape HalfDisc(float cx, float cy, float r) { return (x, y) => y <= cy && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r; }

        private static Shape Heart(float cx, float cy, float size)
        {
            float r = size * 0.28f;
            var lobeL = Disc(cx - r, cy + r * 0.15f, r);
            var lobeR = Disc(cx + r, cy + r * 0.15f, r);
            var point = Poly(cx - r * 1.9f, cy + r * 0.15f, cx + r * 1.9f, cy + r * 0.15f, cx, cy - size * 0.9f);
            return (x, y) => lobeL(x, y) || lobeR(x, y) || point(x, y);
        }

        private static Shape Poly(params float[] xy)
        {
            return (x, y) =>
            {
                bool inside = false;
                int n = xy.Length / 2;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    float xi = xy[i * 2], yi = xy[i * 2 + 1], xj = xy[j * 2], yj = xy[j * 2 + 1];
                    if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
                }
                return inside;
            };
        }

        private static Shape Star(float cx, float cy, float outer, float inner, int points)
        {
            var pts = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / points;
                float r = i % 2 == 0 ? outer : inner;
                pts[i * 2] = cx + Mathf.Cos(a) * r;
                pts[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            return Poly(pts);
        }

        /// <summary>A scannable QR code for the given text (e.g. the join link). Cached by text so the
        /// lobby doesn't regenerate it every refresh. Point-filtered (no blur) with the spec's 4-module
        /// quiet zone, since real phone cameras need both to read it reliably.</summary>
        public static Sprite QrCode(string text)
        {
            return Get("qr:" + text, () =>
            {
                bool[,] modules = QrEncoder.Encode(text);
                int size = modules.GetLength(0);
                const int quiet = 4;
                const int pxPerModule = 6;
                int px = (size + quiet * 2) * pxPerModule;
                var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[px * px];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = UiKit.Paper;
                for (int r = 0; r < size; r++)
                {
                    for (int c = 0; c < size; c++)
                    {
                        if (!modules[r, c]) continue;
                        int px0 = (c + quiet) * pxPerModule;
                        int py0 = (size - 1 - r + quiet) * pxPerModule; // texture row 0 is the bottom
                        for (int dy = 0; dy < pxPerModule; dy++)
                            for (int dx = 0; dx < pxPerModule; dx++)
                                pixels[(py0 + dy) * px + (px0 + dx)] = UiKit.Ink;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(.5f, .5f), px);
            });
        }

        // ------------------------------------------------------------ rasteriser

        private static Sprite Draw(int px, Layer[] layers, float pixelsPerUnit)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[px * px];
            const int ss = 3; // 3x3 supersampling for smooth edges
            for (int j = 0; j < px; j++)
            {
                for (int i = 0; i < px; i++)
                {
                    Color result = new Color(0, 0, 0, 0);
                    foreach (var layer in layers)
                    {
                        int hit = 0;
                        for (int sy = 0; sy < ss; sy++)
                            for (int sx = 0; sx < ss; sx++)
                                if (layer.Shape((i + (sx + .5f) / ss) / px, (j + (sy + .5f) / ss) / px)) hit++;
                        if (hit == 0) continue;
                        float a = layer.Color.a * hit / (ss * ss);
                        float outA = a + result.a * (1 - a);
                        Color rgb = outA <= 0 ? Color.clear : (new Color(layer.Color.r, layer.Color.g, layer.Color.b) * a + new Color(result.r, result.g, result.b) * result.a * (1 - a)) / outA;
                        result = new Color(rgb.r, rgb.g, rgb.b, outA);
                    }
                    pixels[j * px + i] = result;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(.5f, .5f), pixelsPerUnit);
        }

        private static Sprite Get(string key, Func<Sprite> make)
        {
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null && s.texture != null) return s;
            s = make();
            cache[key] = s;
            return s;
        }
    }
}
