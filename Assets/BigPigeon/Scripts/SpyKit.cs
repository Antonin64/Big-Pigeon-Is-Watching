using System;
using UnityEngine;

namespace BigPigeon
{
    // Materials of the bunker: painted metal for equipment, typed paper for documents.
    // Screens keep using the same colour names; Use() decides what they are printed on.
    public partial class BunkerTerminal
    {
        sealed class Finish
        {
            public bool sheet;
            public Color bg, panel, surface, line, ink, muted, mint, gold, red, orange, paper, stamp;
        }

        static readonly Finish Steel = new Finish
        {
            bg = PigeonWorld.Hex("10140F"), panel = PigeonWorld.Hex("252C24"), surface = PigeonWorld.Hex("384136"),
            line = PigeonWorld.Hex("5C6752"), ink = PigeonWorld.Hex("EFE8D0"), muted = PigeonWorld.Hex("B3B89D"),
            mint = PigeonWorld.Hex("93E58B"), gold = PigeonWorld.Hex("F2B544"), red = PigeonWorld.Hex("FF7759"),
            orange = PigeonWorld.Hex("F2B544"), paper = PigeonWorld.Hex("F5EED8"), stamp = PigeonWorld.Hex("D8432B")
        };
        static readonly Finish Sheet = new Finish
        {
            sheet = true,
            bg = PigeonWorld.Hex("DACCA6"), panel = PigeonWorld.Hex("EBE2C9"), surface = PigeonWorld.Hex("E1D5B4"),
            line = PigeonWorld.Hex("94866A"), ink = PigeonWorld.Hex("241F18"), muted = PigeonWorld.Hex("5A4F3B"),
            mint = PigeonWorld.Hex("1D5738"), gold = PigeonWorld.Hex("744704"), red = PigeonWorld.Hex("A02418"),
            orange = PigeonWorld.Hex("A02418"), paper = PigeonWorld.Hex("241F18"), stamp = PigeonWorld.Hex("A02418")
        };
        static readonly Color enamel = PigeonWorld.Hex("B5301D"), cream = PigeonWorld.Hex("F8F1DC");
        static readonly Color manila = PigeonWorld.Hex("C9A86A"), highlighter = PigeonWorld.Hex("F4D65A");

        Finish finish;
        Color bg, panel, surface, line, ink, muted, mint, gold, red, orange, paper, stamp;
        Texture2D grain, shadow, vignette, snow;
        GUIStyle shadowStyle;

        Finish Use(Finish next)
        {
            Finish previous = finish;
            finish = next;
            bg = next.bg; panel = next.panel; surface = next.surface; line = next.line;
            ink = next.ink; muted = next.muted; mint = next.mint; gold = next.gold;
            red = next.red; orange = next.orange; paper = next.paper; stamp = next.stamp;
            return previous;
        }

        void BuildTextures()
        {
            if (grain != null) return;
            var rng = new System.Random(1962);
            grain = Paint("UI grain", 256, TextureWrapMode.Repeat, (x, y) =>
            {
                float fibre = Mathf.PerlinNoise(x * .31f, y * .045f) * .5f + Mathf.PerlinNoise(x * .05f, y * .27f) * .5f;
                float value = (float)rng.NextDouble() * .6f + fibre * .4f;
                return value > .5f ? new Color(1, 1, 1, (value - .5f) * .3f) : new Color(0, 0, 0, (.5f - value) * .34f);
            });
            snow = Paint("UI static", 128, TextureWrapMode.Repeat, (x, y) =>
            {
                float v = (float)rng.NextDouble();
                v = v * v * .75f;
                return new Color(v * .8f, v, v * .78f, 1);
            });
            shadow = Paint("UI shadow", 64, TextureWrapMode.Clamp, (x, y) =>
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - 31.5f) - 8), dy = Mathf.Max(0, Mathf.Abs(y - 31.5f) - 8);
                float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) / 23);
                return new Color(0, 0, 0, a * a);
            });
            vignette = Paint("UI vignette", 128, TextureWrapMode.Clamp, (x, y) =>
            {
                float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                return new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (dx * dx + dy * dy - .55f) / 1.3f));
            });
            shadowStyle = new GUIStyle { border = new RectOffset(30, 30, 30, 30) };
            shadowStyle.normal.background = shadow;
        }

        static Texture2D Paint(string name, int size, TextureWrapMode wrap, Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = wrap, filterMode = FilterMode.Bilinear };
            var data = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) data[y * size + x] = pixel(x, y);
            texture.SetPixels(data);
            texture.Apply();
            return texture;
        }

        void DisposeKit()
        {
            foreach (var texture in new[] { grain, shadow, vignette, snow }) if (texture != null) Destroy(texture);
        }

        // ----- Drawing -----

        static bool Painting => Event.current.type == EventType.Repaint;

        void Round(Rect r, Color color, float radius) { Outline(r, color, 0, radius); }
        void Outline(Rect r, Color color, float width, float radius)
        {
            if (Painting) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, width, radius);
        }

        void Tint(Rect r, Texture texture, Color color)
        {
            if (!Painting) return;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, texture);
            GUI.color = old;
        }

        void Grain(Rect r, float strength)
        {
            if (!Painting) return;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, strength);
            GUI.DrawTextureWithTexCoords(r, grain, new Rect(r.x / 256, r.y / 256, r.width / 256, r.height / 256));
            GUI.color = old;
        }

        void Cast(Rect r, float spread, float strength)
        {
            if (!Painting) return;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, strength);
            shadowStyle.Draw(new Rect(r.x - spread, r.y - spread * .6f, r.width + spread * 2, r.height + spread * 2.2f), false, false, false, false);
            GUI.color = old;
        }

        void Static(Rect r)
        {
            if (!Painting) return;
            float jump = PigeonOptions.Current.reduceMotion ? 0 : Mathf.Floor(Time.unscaledTime * 14) * .37f;
            GUI.DrawTextureWithTexCoords(r, snow, new Rect(jump, jump * 1.7f, r.width / 256, r.height / 256));
        }

        void Cropped(Rect r, Texture picture)
        {
            if (!Painting) return;
            float source = picture.width / (float)picture.height, wanted = r.width / r.height;
            var uv = wanted < source ? new Rect((1 - wanted / source) / 2, 0, wanted / source, 1) : new Rect(0, (1 - source / wanted) / 2, 1, source / wanted);
            GUI.DrawTextureWithTexCoords(r, picture, uv, false);
        }

        static bool Blink(float rate) => PigeonOptions.Current.reduceMotion || Mathf.Repeat(Time.unscaledTime * rate, 1) < .6f;

        void Turned(Rect r, float degrees, Action draw)
        {
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(r.center, Quaternion.Euler(0, 0, degrees), Vector3.one) * Matrix4x4.Translate(-r.center);
            draw();
            GUI.matrix = old;
        }

        // ----- Paper -----

        void PaperSheet(Rect r, Color? color = null)
        {
            Cast(r, 16, .55f);
            Box(r, color ?? Sheet.panel);
            Grain(r, 1);
            Box(new Rect(r.x, r.y, r.width, 1), new Color(1, 1, 1, .45f));
            Box(new Rect(r.x, r.yMax - 2, r.width, 2), new Color(.25f, .17f, .06f, .22f));
        }

        void Folder(Rect r)
        {
            var back = new Rect(r.x - 16, r.y - 12, r.width + 32, r.height + 26);
            Cast(back, 26, .9f);
            Round(new Rect(back.x + 34, back.y - 22, 300, 40), manila, 8);
            Round(back, manila, 7);
            Grain(back, 1);
        }

        // A document lying in its folder, with the room dimmed behind it.
        void Cabinet(Rect r)
        {
            Shade();
            Use(Sheet);
            Folder(r);
            PaperSheet(r);
        }

        void RubberStamp(Rect r, string words, Color color, float degrees)
        {
            color.a = .82f;
            Turned(r, degrees, () =>
            {
                Outline(r, color, 4, 7);
                Outline(new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14), color, 1.5f, 4);
                Text(r.x + 14, r.y + 8, r.width - 28, r.height - 16, words, Mathf.RoundToInt(r.height * .5f), color, false, title, TextAnchor.MiddleCenter);
            });
        }

        void Print(Rect r, Texture picture, float degrees)
        {
            Turned(r, degrees, () =>
            {
                Cast(r, 10, .6f);
                Box(r, PigeonWorld.Hex("F7F3E6"));
                float edge = Mathf.Max(4, r.width * .035f);
                var inner = new Rect(r.x + edge, r.y + edge, r.width - edge * 2, r.height - edge * 2);
                if (picture == null) Static(inner); else Cropped(inner, picture);
                Tint(inner, vignette, new Color(1, 1, 1, .5f));
            });
        }

        void PaperClip(float x, float y)
        {
            Outline(new Rect(x, y, 15, 44), PigeonWorld.Hex("6F7468"), 2.5f, 7);
            Outline(new Rect(x + 3.5f, y + 9, 8, 29), PigeonWorld.Hex("9BA092"), 2, 4);
        }

        // ----- Equipment -----

        void Metal(Rect r, bool screws = true)
        {
            Cast(r, 12, .5f);
            Round(r, Steel.panel, 8);
            Grain(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), .75f);
            Outline(r, new Color(0, 0, 0, .55f), 2, 8);
            Outline(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(1, 1, .9f, .09f), 1, 7);
            if (!screws) return;
            for (int i = 0; i < 4; i++)
                Screw(i % 2 == 0 ? r.x + 13 : r.xMax - 13, i < 2 ? r.y + 13 : r.yMax - 13, 35 + i * 47);
        }

        // Dim bunker wall behind full-screen documents and machines.
        void Backdrop()
        {
            BeginInterfaceLayer();
            Metal(new Rect(CanvasBounds.x - 10, -10, CanvasBounds.width + 20, 1020), false);
            Tint(CanvasBounds, vignette, Color.white);
        }

        // Rack for screens which operate machines rather than documents.
        void Rack(Rect r)
        {
            Shade();
            Use(Steel);
            Metal(r);
        }

        void Screw(float x, float y, float angle)
        {
            Disc(new Rect(x - 6, y - 5, 12, 12), new Color(0, 0, 0, .5f));
            Disc(new Rect(x - 5.5f, y - 5.5f, 11, 11), PigeonWorld.Hex("7C8170"));
            float a = angle * Mathf.Deg2Rad;
            Vector2 ray = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4;
            Segment(new Vector2(x, y) - ray, new Vector2(x, y) + ray, 1.6f, PigeonWorld.Hex("2A2F27"));
        }

        // Recessed window, used for every live number on the console.
        void Well(Rect r)
        {
            Round(r, Steel.bg, 5);
            Outline(r, new Color(0, 0, 0, .7f), 2, 5);
            Box(new Rect(r.x + 4, r.yMax - 1, r.width - 8, 1), new Color(1, 1, .9f, .16f));
        }

        void Readout(Rect r, string caption, string value, Color color)
        {
            Well(r);
            Text(r.x + 12, r.y + 4, r.width - 20, 21, caption, 15, Steel.muted);
            Text(r.x + 12, r.y + 24, r.width - 20, 32, value, 25, color, true, mono);
        }

        void Bulb(float x, float y, float size, Color color, bool lit)
        {
            if (lit) Disc(new Rect(x - size * .6f, y - size * .6f, size * 2.2f, size * 2.2f), new Color(color.r, color.g, color.b, .16f));
            Disc(new Rect(x - 1.5f, y - 1.5f, size + 3, size + 3), Color.black);
            Disc(new Rect(x, y, size, size), lit ? color : Color.Lerp(color, Color.black, .72f));
            Disc(new Rect(x + size * .22f, y + size * .16f, size * .3f, size * .3f), new Color(1, 1, 1, lit ? .7f : .2f));
        }

        // Needle meter for the network threat.
        void Meter(Rect r, float value)
        {
            if (!Painting) return;
            Round(r, PigeonWorld.Hex("E9DFC0"), 6);
            Vector2 pivot = new Vector2(r.center.x, r.yMax + 8);
            float radius = r.height - 2;
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                Vector2 ray = Needle(t);
                bool major = i % 4 == 0;
                Segment(pivot + ray * (radius - (major ? 13 : 8)), pivot + ray * radius, major ? 3 : 2,
                    t > .62f ? Sheet.red : t > .38f ? Sheet.gold : Sheet.ink);
            }
            float tremble = PigeonOptions.Current.reduceMotion ? 0 : Mathf.Sin(Time.unscaledTime * 9) * value * .008f;
            Vector2 tip = Needle(Mathf.Clamp01(value) + tremble);
            Segment(pivot + tip * 12, pivot + tip * (radius - 3), 2.5f, enamel);
            Outline(r, PigeonWorld.Hex("14180F"), 3, 6);
        }
        static Vector2 Needle(float t)
        {
            float a = Mathf.Lerp(-146, -34, t) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        // Rounded tube edge drawn over a square camera picture.
        void TubeBezel(Rect view)
        {
            Tint(view, vignette, new Color(1, 1, 1, .42f));
            var outer = new Rect(view.x - 14, view.y - 14, view.width + 28, view.height + 28);
            Outline(outer, PigeonWorld.Hex("1A1F18"), 15, 32);
            Outline(outer, PigeonWorld.Hex("4A5342"), 2, 32);
            Outline(new Rect(view.x - 1, view.y - 1, view.width + 2, view.height + 2), Color.black, 2, 18);
        }
    }
}
