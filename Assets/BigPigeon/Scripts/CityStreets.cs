using System.Collections.Generic;
using UnityEngine;

namespace BigPigeon
{
    public sealed partial class CitySet
    {
        static readonly string[] Plaster = { "PlasterOchre", "PlasterRose", "PlasterCream", "PlasterGrey", "PlasterGreen", "Brick" };
        int shops;

        // ------------------------------------------------------------------ the Wall

        // It stays low: third-person cameras fly above it when a pigeon is at its nest.
        void Wall()
        {
            var m = new Mason();
            const float gateLow = 6.6f, gateHigh = 11.4f;
            for (float x = -78; x < 78; x += 1.2f)
            {
                if (x + 1.2f > gateLow && x < gateHigh) continue;
                m.Box("Concrete", x + .6f, 1.65f, WallLine, 1.17f, 3.3f, .2f);
                m.Box("Concrete", x + .6f, .12f, WallLine - .5f, 1.17f, .24f, 1.2f);
            }
            foreach (float[] run in new[] { new[] { -78f, gateLow - .3f }, new[] { gateHigh + .3f, 78f } })
            {
                m.Push(new Vector3(run[0], 3.35f, WallLine), new Vector3(0, 0, -90), Vector3.one);
                m.Tube("Concrete", Vector3.zero, .24f, .24f, run[1] - run[0], 12);
                m.Pop();
            }
            // Paint and posters on the city side. Local x runs west here.
            m.Push(new Vector3(0, 0, WallLine + .115f), 180);
            float[] tags = { 16, 4.6f, -14.5f, 25, -33, 41, -45 };
            for (int i = 0; i < tags.Length; i++)
            {
                float x = tags[i], u = i % 3 / 3f;
                m.Quad("Graffiti", new Vector3(x - 1.7f, .5f, 0), new Vector3(x - 1.7f, 2.9f, 0), new Vector3(x + 1.7f, 2.9f, 0), new Vector3(x + 1.7f, .5f, 0), new Vector2(u, 0), new Vector2(u + .333f, 1));
            }
            for (int i = 0; i < 8; i++)
                Print(m, Poster(i % 4), new Vector3(8.6f + i % 4 * 1.15f + (i > 3 ? -33 : 0), 1.7f + i % 2 * .12f, -.005f), .95f);
            m.Pop();

            // Checkpoint, across from the cafe terrace.
            foreach (float x in new[] { gateLow, gateHigh })
            {
                m.Box("ConcreteDark", x, 1.9f, WallLine, .6f, 3.8f, .8f);
                m.Box("Lamp", x, 3.95f, WallLine, .3f, .22f, .3f);
                m.Tube("White", new Vector3(x, 0, WallLine + 1.4f), .09f, .09f, 1.1f, 8);
            }
            foreach (int yaw in new[] { 0, 180 })
            {
                m.Push(new Vector3(9, 0, WallLine + 1.4f), yaw);
                Print(m, Boom, new Vector3(0, 1.05f, -.03f), 4.8f);
                m.Pop();
            }
            m.Box("White", 9, 1.22f, WallLine + 1.4f, 4.8f, .02f, .06f);
            m.Push(new Vector3(13.4f, 0, -21.9f), 180);
            m.Box("White", 0, 1.3f, 0, 2.2f, 2.5f, 1.7f);
            m.Box("Red", 0, .95f, 0, 2.24f, .14f, 1.74f);
            m.Box("Lit", 0, 1.75f, -.86f, 1.6f, .85f, .04f);
            foreach (int s in new[] { -1, 0, 1 }) m.Box("White", s * .8f, 1.75f, -.89f, .07f, .9f, .04f);
            m.Hip("Iron", new Vector3(0, 2.55f, 0), 2.7f, 2.2f, .25f, .4f);
            for (int i = 0; i < 9; i++)
                m.Ball("Sand", new Vector3(-2.6f + i % 3 * .62f + i / 3 * .2f, .16f + i / 3 * .27f, -.2f), new Vector3(.36f, .17f, .24f), 7);
            m.Pop();
            m.Push(new Vector3(4.2f, 0, -21.6f), 180);
            foreach (int s in new[] { -1, 1 }) m.Box("WoodDark", s * 1.15f, 1.5f, .06f, .12f, 3, .12f);
            m.Box("WoodDark", 0, 2.1f, .03f, 2.7f, 1.8f, .05f);
            Print(m, LeavingSign, new Vector3(0, 2.1f, -.005f), 2.6f);
            m.Pop();
            m.Push(new Vector3(-7, 0, -22.2f), 180);
            m.Tube("Iron", Vector3.zero, .04f, .04f, 2.3f, 6);
            Print(m, ZoneSign, new Vector3(0, 2.1f, -.05f), 1.9f);
            m.Pop();

            // Cleared strip, obstacles, fence, second wall.
            Slab(m, "Sand", -80, 80, -42, WallLine - .2f, -.02f, .1f);
            Slab(m, "Concrete", -80, 80, -34.6f, -31.6f, .02f, .1f);
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(-72 + i * 5.8f + Range(-.8f, .8f), .75f, -27 + i % 2 * 1.4f);
                if (p.x > 5 && p.x < 13) continue;
                var turn = Quaternion.Euler(0, Range(0, 360), 0);
                foreach (var way in new[] { new Vector3(1, .8f, 0), new Vector3(-.6f, .8f, .9f), new Vector3(-.5f, .8f, -.9f) })
                {
                    var d = turn * way.normalized * 1.15f;
                    m.Bar("Rust", p - d, p + d, .085f);
                }
            }
            for (float x = -76; x < 78; x += 4)
            {
                m.Box("Iron", x, 1.3f, -37.5f, .1f, 2.6f, .1f);
                if (x < 73) for (int k = 0; k < 5; k++) m.Box("Iron", x + 2, .45f + k * .5f, -37.5f, 4, .025f, .025f);
            }
            for (float x = -78; x < 78; x += 2.4f) m.Box("ConcreteDark", x + 1.2f, 1.7f, -42, 2.35f, 3.4f, .25f);
            for (float x = -70; x < 75; x += 14)
            {
                m.Tube("Metal", new Vector3(x, 0, -30.4f), .1f, .07f, 6.4f, 8);
                m.Box("Metal", x, 6.4f, -30.1f, .7f, .1f, .5f);
                m.Box("Lamp", x, 6.33f, -30, .5f, .05f, .34f);
            }
            foreach (float x in new[] { -15f, 21, -52, 56 }) Tower(m, new Vector3(x, 0, -35.6f));
            m.Finish("The Wall", set);

            foreach (float x in new[] { -15f, 21 }) beams.Add(Beam(new Vector3(x, 9.3f, -35.6f)));
            var lamp = new GameObject("Checkpoint light").AddComponent<Light>();
            lamp.transform.SetParent(set, false);
            lamp.transform.localPosition = new Vector3(9, 4.6f, WallLine + 2.4f);
            lamp.type = LightType.Point;
            lamp.color = PigeonWorld.Hex("FFE2B0");
            lamp.range = 11;
            lamp.intensity = 12;
        }

        static void Tower(Mason m, Vector3 p)
        {
            m.Push(p);
            m.Tube("Concrete", Vector3.zero, .95f, .95f, 6.6f, 8);
            m.Tube("Concrete", new Vector3(0, 6.4f, 0), 1, 1.75f, .5f, 8);
            m.Tube("Concrete", new Vector3(0, 6.9f, 0), 1.75f, 1.75f, .8f, 8);
            m.Tube("GlassDark", new Vector3(0, 7.7f, 0), 1.62f, 1.62f, .9f, 8, false);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                m.Box("Iron", Mathf.Cos(a) * 1.64f, 8.15f, Mathf.Sin(a) * 1.64f, .1f, .95f, .1f);
            }
            m.Tube("ConcreteDark", new Vector3(0, 8.6f, 0), 2, 1.9f, .22f, 8);
            m.Tube("Iron", new Vector3(.7f, 8.8f, 0), .03f, .015f, 2.4f, 5);
            m.Tube("Metal", new Vector3(0, 8.8f, 0), .2f, .2f, .35f, 8);
            m.Ball("Lamp", new Vector3(0, 9.3f, 0), .26f, 8);
            m.Pop();
        }

        Transform Beam(Vector3 p)
        {
            var m = new Mason();
            m.Push(Vector3.zero, new Vector3(90, 0, 0), Vector3.one);
            m.Tube("Beam", Vector3.zero, .2f, 1.9f, 18, 20, false);
            m.Pop();
            var beam = m.Finish("Searchlight", set, p).transform;
            beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return beam;
        }

        // ------------------------------------------------------------------ buildings

        /// Fills a street front. Houses face local -z and stand side by side along local +x.
        void Row(string name, Vector3 corner, float yaw, float length, int low, int high, bool detailed = true, float depth = 9.5f)
        {
            var m = new Mason();
            m.Push(corner, yaw);
            float x = 0;
            while (x < length - .1f)
            {
                float left = length - x, width = left < 13 ? (left > 10.5f ? left * .5f : left) : Range(6.4f, 9);
                House(m, x + width * .5f, width, random.Next(low, high + 1), depth + Range(-.5f, .5f), detailed);
                x += width;
            }
            m.Pop();
            m.Finish(name, set);
        }

        void House(Mason m, float x, float width, int floors, float depth, bool detailed, string wall = null)
        {
            const float Ground = 3.7f, Storey = 3.1f;
            int index = shops++;
            float height = Ground + floors * Storey;
            wall = wall ?? Plaster[index % Plaster.Length];
            string trim = wall == "PlasterCream" ? "PlasterGrey" : "Stone";
            m.Push(new Vector3(x, 0, 0));
            m.Box(wall, 0, height * .5f, depth * .5f, width - .04f, height, depth);
            m.Box("Stone", 0, .3f, -.04f, width - .04f, .6f, .1f);
            m.Box(trim, 0, Ground - .1f, -.08f, width, .24f, .22f);
            m.Box(trim, 0, height - .1f, -.14f, width, .36f, .4f);
            m.Box(trim, 0, height - .42f, -.06f, width, .12f, .2f);

            int columns = Mathf.Max(2, Mathf.RoundToInt(width / 2));
            float step = (width - .9f) / columns;
            for (int row = 0; row < floors; row++)
                for (int c = 0; c < columns; c++)
                    Window(m, (c - (columns - 1) * .5f) * step, Ground + row * Storey + 1.55f, trim, row, index, detailed);
            if (detailed)
            {
                if (index % 3 == 1) Doorway(m, width, trim); else Shop(m, width, index);
                float pipe = width * .5f - .14f;
                m.Bar("Iron", new Vector3(pipe, .1f, -.1f), new Vector3(pipe, height - .4f, -.1f), .05f, .05f, 6);
            }
            else m.Box("GlassDark", 0, 1.7f, -.03f, width - 1.4f, 2.3f, .08f);
            if (detailed && index % 2 == 1)
                foreach (int s in new[] { -1, 1 })
                {
                    // Painted advert on the gable wall.
                    m.Push(new Vector3(0, 0, depth * .45f), -s * 90);
                    Print(m, Poster(index / 2), new Vector3(0, height * .62f, -width * .5f), 3.6f);
                    m.Pop();
                }
            Roof(m, width, depth, height, index, detailed);
            m.Pop();
        }

        void Window(Mason m, float x, float y, string trim, int row, int house, bool detailed)
        {
            bool lit = Chance(.34f);
            m.Box(trim, x, y, -.04f, 1.24f, 1.94f, .1f);
            m.Box(lit ? (Chance(.75f) ? "Lit" : "LitDim") : "GlassDark", x, y, -.075f, .98f, 1.68f, .06f);
            m.Box(trim, x, y - 1, -.12f, 1.4f, .1f, .26f);
            if (!detailed) return;
            m.Box("White", x, y, -.1f, .06f, 1.68f, .05f);
            m.Box("White", x, y + .34f, -.1f, .98f, .05f, .05f);
            m.Box(trim, x, y + 1.06f, -.11f, 1.44f, .14f, .24f);
            if (lit && Chance(.4f)) m.Box("Cream", x - .34f, y, -.108f, .26f, 1.66f, .01f);
            // Someone is always watching.
            if (lit && Chance(.22f))
            {
                m.Box("Black", x + .2f, y - .45f, -.108f, .34f, .7f, .01f);
                m.Ball("Black", new Vector3(x + .2f, y + .02f, -.108f), new Vector3(.12f, .15f, .02f), 8);
            }
            if (house % 4 == 2)
                foreach (int s in new[] { -1, 1 })
                {
                    m.Box("Green", x + s * .9f, y, -.06f, .5f, 1.72f, .07f);
                    for (int k = 0; k < 5; k++) m.Box("Green", x + s * .9f, y - .6f + k * .3f, -.1f, .4f, .04f, .04f);
                }
            else if (house % 4 == 0 && row % 2 == 0)
            {
                m.Box("Stone", x, y - 1.02f, -.42f, 1.6f, .12f, .86f);
                m.Box("Iron", x, y - .2f, -.82f, 1.6f, .05f, .05f);
                for (int k = 0; k < 9; k++) m.Box("Iron", x - .76f + k * .19f, y - .58f, -.82f, .025f, .76f, .025f);
                foreach (int s in new[] { -1, 1 }) m.Box("Iron", x + s * .78f, y - .2f, -.42f, .04f, .05f, .8f);
                if (Chance(.5f))
                {
                    m.Box("Rust", x + .3f, y - .85f, -.66f, .7f, .2f, .2f);
                    m.Ball("LeafOlive", new Vector3(x + .3f, y - .68f, -.66f), new Vector3(.4f, .16f, .16f), 7);
                }
            }
        }

        void Doorway(Mason m, float width, string trim)
        {
            m.Box(trim, 0, 1.5f, -.08f, 1.9f, 3, .2f);
            m.Box("WoodDark", 0, 1.3f, -.16f, 1.4f, 2.5f, .08f);
            m.Box("Iron", 0, 1.3f, -.21f, .03f, 2.5f, .02f);
            m.Box("Lit", 0, 2.72f, -.17f, 1.4f, .26f, .08f);
            m.Box("Stone", 0, .1f, -.35f, 2.1f, .2f, .7f);
            m.Ball("Brass", new Vector3(.15f, 1.2f, -.24f), .05f, 6);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (width * .25f + .5f);
                m.Box(trim, x, 1.95f, -.04f, 1.4f, 1.8f, .1f);
                m.Box(Chance(.5f) ? "LitDim" : "GlassDark", x, 1.95f, -.075f, 1.14f, 1.54f, .06f);
                for (int k = 0; k < 5; k++) m.Box("Iron", x - .44f + k * .22f, 1.95f, -.14f, .03f, 1.54f, .03f);
            }
            m.Box("Brass", 1.16f, 1.4f, -.02f, .2f, .36f, .06f);
        }

        void Shop(Mason m, float width, int index)
        {
            float w = width - .8f;
            string frame = Pick("Teal", "WoodDark", "Green", "Red");
            m.Box(frame, 0, 1.7f, -.07f, w, 3.3f, .16f);
            m.Box(Chance(.7f) ? "LitDim" : "GlassDark", -w * .1f, 1.62f, -.15f, w * .72f, 1.8f, .06f);
            for (int k = 0; k < 4; k++) m.Box(frame, -w * .46f + k * w * .24f, 1.62f, -.18f, .09f, 1.9f, .06f);
            m.Box(frame, w * .39f, 1.4f, -.15f, w * .17f, 2.5f, .05f);
            m.Box("GlassPale", w * .39f, 1.7f, -.18f, w * .11f, 1.5f, .02f);
            Print(m, ShopSign(index), new Vector3(0, 3.06f, -.165f), Mathf.Min(w, 4.6f));
            if (index % 2 == 0)
            {
                // Striped awning.
                int strips = Mathf.RoundToInt(w / .6f);
                float each = w / strips;
                for (int k = 0; k < strips; k++)
                {
                    float x = -w * .5f + k * each;
                    string cloth = k % 2 == 1 ? "Cream" : index % 4 == 0 ? "Red" : "Green";
                    Vector3 a = new Vector3(x, 2.3f, -1.35f), b = new Vector3(x, 2.78f, -.16f), right = Vector3.right * each, hem = Vector3.down * .2f;
                    m.Quad(cloth, a, b, b + right, a + right);
                    m.Quad(cloth, a + right, b + right, b, a);
                    m.Quad(cloth, a + hem, a, a + right, a + right + hem);
                }
            }
            for (int k = 0; k < 3; k++)
                if (Chance(.6f)) m.Box(Pick("WoodLight", "Rust", "Cream"), -w * .34f + k * w * .24f, .9f, -.2f, .5f, .3f, .1f);
        }

        void Roof(Mason m, float width, float depth, float height, int index, bool detailed)
        {
            if (index % 5 == 3)
            {
                // Flat roof with a listening post.
                m.Box("Stone", 0, height + .35f, .1f, width - .04f, .7f, .25f);
                m.Box("Tar", 0, height + .06f, depth * .5f, width - .1f, .12f, depth - .1f);
                m.Box("ConcreteDark", -width * .2f, height + 1.1f, depth * .55f, 2.4f, 2.1f, 2.4f);
                m.Push(new Vector3(width * .24f, height, depth * .35f));
                m.Tube("Metal", Vector3.zero, .1f, .07f, 2.2f, 6);
                m.Push(new Vector3(0, 2.2f, 0), new Vector3(-55, Range(-40, 40), 0), Vector3.one);
                m.Tube("White", Vector3.zero, .12f, 1.1f, .38f, 18, false);
                m.Ring("White", new Vector3(0, .36f, 0), 1.12f, 1.04f, .04f, 18);
                m.Disc("Metal", new Vector3(0, .2f, 0), .66f, 16);
                m.Tube("Iron", Vector3.zero, .03f, .03f, .9f, 5);
                m.Pop();
                m.Pop();
            }
            else
            {
                string tiles = index % 3 == 0 ? "TilesRed" : "Tiles";
                bool mansard = index % 2 == 0;
                m.Hip(tiles, new Vector3(0, height + .08f, depth * .5f), width, depth + .3f, mansard ? 2.5f : 3.4f, Mathf.Min(mansard ? 1.1f : depth * .46f, width * .42f), "Tar");
                if (detailed && mansard)
                {
                    int count = width > 8 ? 3 : 2;
                    for (int k = 0; k < count; k++)
                    {
                        float x = (k - (count - 1) * .5f) * 2.3f;
                        m.Box("Stone", x, height + 1.05f, .75f, 1.1f, 1.5f, 1.2f);
                        m.Box(Chance(.4f) ? "Lit" : "GlassDark", x, height + 1.05f, .14f, .74f, 1, .04f);
                        m.Hip(tiles, new Vector3(x, height + 1.8f, .75f), 1.36f, 1.5f, .4f, .62f);
                    }
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * width * .34f, z = depth * Range(.4f, .6f);
                m.Box("Brick", x, height + 2.3f, z, .9f, 3, .6f);
                m.Box("Stone", x, height + 3.85f, z, 1.06f, .14f, .76f);
                foreach (int s in new[] { -1, 1 }) m.Tube("Rust", new Vector3(x + s * .22f, height + 3.9f, z), .12f, .1f, .45f, 7);
            }
            if (index % 2 == 1 || index % 5 == 3)
            {
                // Rooftop aerial.
                var p = new Vector3(Range(-.15f, .15f) * width, height + 1.6f, depth * .5f);
                m.Tube("Iron", p, .04f, .025f, 4, 5);
                for (int k = 0; k < 4; k++) m.Box("Iron", p.x, p.y + 2.6f + k * .36f, p.z, 1.5f - k * .28f, .035f, .035f);
            }
        }

        void Streets()
        {
            float n = North + Road + 2, w = West - Road - 2, e = East + Road + 2;
            Row("North side, west", new Vector3(West + 1.9f, 0, n), 0, 7.6f, 3, 3);
            var m = new Mason();
            Cinema(m, new Vector3(3.5f, 0, n));
            Hotel(m, new Vector3(14.3f, 0, n));
            m.Finish("North side, east", set);
            Row("North side, far west", new Vector3(w - 36, 0, n), 0, 36, 2, 4);
            Row("North side, far east", new Vector3(e, 0, n), 0, 36, 2, 4);
            Row("West side, south", new Vector3(w, 0, South - Road), -90, 13, 3, 4);
            Row("West side, north", new Vector3(w, 0, 3), -90, North - 3, 2, 4);
            Row("East side, south", new Vector3(e, 0, -7), 90, 13, 3, 4);
            Row("East side, north", new Vector3(e, 0, North), 90, North - 3, 2, 4);
            // Side streets and the avenue.
            Row("Avenue, west", new Vector3(-9.5f, 0, n + 10), -90, 13, 2, 4, false, 7);
            Row("Avenue, east", new Vector3(3.5f, 0, n + 23), 90, 13, 2, 4, false, 7);
            Row("West street, north", new Vector3(w - 34, 0, 3), 0, 23, 2, 3, false);
            Row("East street, north", new Vector3(e + 11, 0, 3), 0, 23, 2, 3, false);
            Row("West street, south", new Vector3(w - 11, 0, -7), 180, 23, 2, 3, false);
            Row("East street, south", new Vector3(e + 34, 0, -7), 180, 23, 2, 3, false);

            m = new Mason();
            foreach (float x in new[] { -17.5f, -11, 5.2f, 12.6f, 19.4f }) Tree(m, x, North + Road + .9f, 5.2f, false);
            foreach (float z in new[] { -17f, -9, 8, 14 }) { Tree(m, w + 1.1f, z, 5, false); Tree(m, e - 1.1f, z, 5, false); }
            foreach (float x in new[] { -14f, 8.6f, 16 }) LampPost(m, new Vector3(x, 0, North + Road + .5f), -1);
            foreach (float z in new[] { -12f, 4, 11 }) { LampPost(m, new Vector3(w + 1.4f, 0, z), 1); LampPost(m, new Vector3(e - 1.4f, 0, z), -1); }
            m.Push(new Vector3(-7.9f, 0, North + Road + .4f));
            m.Tube("Iron", Vector3.zero, .04f, .04f, 2.9f, 6);
            Print(m, StreetSign, new Vector3(0, 2.7f, -.05f), 1.5f);
            m.Pop();
            // Tram wires and their poles.
            for (float x = -70; x <= 70; x += 14)
            {
                m.Tube("Iron", new Vector3(x, 0, North + Road + .3f), .09f, .06f, 6.6f, 7);
                m.Bar("Iron", new Vector3(x, 6.4f, North + Road + .3f), new Vector3(x, 6.3f, North + 2.4f), .03f);
            }
            m.Box("Iron", 0, 6.15f, 20, 150, .03f, .03f);

            string[] paints = { "CarBlue", "CarBeige", "CarGreen", "CarGrey", "Red" };
            foreach (float z in new[] { -10.4f, 5.6f, 10.2f }) Car(m, new Vector3(w + 2.95f, 0, z), 0, Pick(paints));
            foreach (float z in new[] { -11.5f, 12.6f }) Car(m, new Vector3(e - 2.95f, 0, z), 180, Pick(paints));
            Car(m, new Vector3(-13.6f, 0, North + Road - 1), 90, "CarGreen");
            Car(m, new Vector3(6.6f, 0, North + Road - 1), 90, "CarBeige");
            Van(m, new Vector3(e - 3, 0, 6.2f), 180);
            m.Finish("Street furniture", set);
        }

        void Cinema(Mason m, Vector3 p)
        {
            const float width = 10.6f, height = 11;
            shops++;
            m.Push(p + Vector3.right * width * .5f);
            m.Box("PlasterRose", 0, height * .5f, 5, width, height, 10);
            m.Box("Stone", 0, height + .4f, .2f, width + .2f, .8f, .6f);
            m.Box("Stone", 0, height + 1.2f, .3f, 5, 1, .6f);
            foreach (float x in new[] { -4.4f, -2.2f, 2.2f, 4.4f }) m.Box("PlasterCream", x, 7.6f, -.12f, .5f, 6, .3f);
            foreach (float x in new[] { -3.3f, 3.3f })
            {
                m.Box("GlassDark", x, 7.6f, -.04f, 1.2f, 4.6f, .12f);
                for (int k = 0; k < 5; k++) m.Box("Brass", x, 5.8f + k * .9f, -.12f, 1.2f, .05f, .05f);
            }
            m.Box("Brass", 0, 7.7f, -.08f, 3.2f, 4.7f, .1f);
            Print(m, Poster(0), new Vector3(0, 7.7f, -.15f), 3);
            // Foyer and canopy.
            m.Box("LitDim", 0, 1.6f, -.05f, 7, 2.7f, .12f);
            for (int k = 0; k < 8; k++) m.Box("Brass", -3.5f + k, 1.6f, -.13f, .09f, 2.7f, .07f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("Black", s * 4.4f, 1.8f, -.03f, 1.3f, 2, .1f);
                Print(m, Poster(s + 2), new Vector3(s * 4.4f, 1.8f, -.1f), 1.15f);
            }
            m.Box("Red", 0, 3.6f, -1.1f, 9.4f, 1.5f, 2);
            Print(m, CinemaSign, new Vector3(0, 3.6f, -2.13f), 7.2f, "SignsLit");
            m.Box("Cream", 0, 4.42f, -1.1f, 9.6f, .12f, 2.2f);
            m.Box("Cream", 0, 2.8f, -1.1f, 9.6f, .1f, 2.2f);
            for (int k = 0; k < 20; k++)
                foreach (float y in new[] { 2.8f, 4.42f }) m.Ball("Lamp", new Vector3(-4.5f + k * .474f, y, -2.22f), .065f, 6);
            m.Pop();
        }

        void Hotel(Mason m, Vector3 p)
        {
            m.Push(p);
            shops = 12;
            House(m, 3.3f, 6.5f, 5, 10, true, "PlasterCream");
            m.Box("Iron", .9f, 11.2f, -.7f, .2f, 5.6f, 1.45f);
            foreach (int yaw in new[] { -90, 90 })
            {
                m.Push(new Vector3(.9f, 11.2f, -.7f), yaw);
                Print(m, HotelSign, new Vector3(0, 0, -.12f), 1.35f, "SignsLit");
                m.Pop();
            }
            m.Pop();
        }

        // ------------------------------------------------------------------ vehicles

        static void Wheel(Mason m, Vector3 p, int side, float radius)
        {
            m.Push(p, new Vector3(0, 0, -90 * side), Vector3.one);
            m.Tube("Black", new Vector3(0, -.1f, 0), radius, radius, .2f, 14);
            m.Disc("Metal", new Vector3(0, .105f, 0), radius * .55f, 10);
            m.Pop();
        }

        static void Car(Mason m, Vector3 p, float yaw, string paint)
        {
            m.Push(p, yaw);
            m.Box(paint, 0, .56f, 0, 1.46f, .5f, 3.4f);
            m.Hip(paint, new Vector3(0, .8f, -.15f), 1.4f, 2, .56f, .24f);
            m.Hip("GlassDark", new Vector3(0, .84f, -.15f), 1.42f, 2.04f, .42f, .19f);
            m.Box(paint, 0, 1.33f, -.15f, 1.02f, .06f, 1.6f);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -1.05f, 1.1f }) Wheel(m, new Vector3(s * .7f, .28f, z), s, .29f);
                m.Ball("Lamp", new Vector3(s * .5f, .62f, 1.7f), new Vector3(.12f, .12f, .05f), 8);
                m.Box("Red", s * .58f, .6f, -1.71f, .16f, .12f, .03f);
                m.Box("Metal", 0, .38f, s * 1.74f, 1.42f, .1f, .08f);
            }
            m.Pop();
        }

        static void Van(Mason m, Vector3 p, float yaw)
        {
            // The plumber has not moved for three weeks.
            m.Push(p, yaw);
            m.Box("Cream", 0, 1.35f, -.3f, 1.9f, 1.9f, 3.5f);
            m.Box("Cream", 0, .85f, 1.85f, 1.86f, .9f, .9f);
            m.Hip("GlassDark", new Vector3(0, 1.3f, 1.55f), 1.8f, 1.1f, .75f, .22f);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -1.3f, 1.5f }) Wheel(m, new Vector3(s * .9f, .36f, z), s, .37f);
                m.Push(Vector3.zero, s * 90);
                Print(m, VanSign, new Vector3(s * .3f, 1.5f, -.96f), 2.6f);
                m.Pop();
                m.Ball("Lamp", new Vector3(s * .66f, .85f, 2.31f), new Vector3(.14f, .14f, .05f), 8);
            }
            m.Tube("Iron", new Vector3(.5f, 2.3f, -1.4f), .03f, .015f, 1.8f, 5);
            m.Tube("Metal", new Vector3(-.2f, 2.3f, -.6f), .05f, .05f, .5f, 6);
            m.Push(new Vector3(-.2f, 2.8f, -.6f), new Vector3(55, 200, 0), Vector3.one);
            m.Tube("White", Vector3.zero, .06f, .5f, .2f, 14, false);
            m.Disc("Metal", new Vector3(0, .1f, 0), .3f, 12);
            m.Pop();
            m.Pop();
        }

        // ------------------------------------------------------------------ skyline

        /// A panel block with a printed facade, for anything behind the first street.
        void Block(Mason m, float x, float z, float width, float depth, float height, string skin = null)
        {
            skin = skin ?? Pick("Panel", "PanelOchre", "PanelGreen");
            // Whole storeys and bays only.
            height = Mathf.Round(height / 3) * 3;
            m.Push(new Vector3(x, 2.6f, z));
            m.Box("ConcreteDark", 0, -1.3f, 0, width - .1f, 2.6f, depth - .1f);
            foreach (int yaw in new[] { 0, 90, 180, 270 })
            {
                float w = yaw % 180 == 0 ? width : depth, d = (yaw % 180 == 0 ? depth : width) * -.5f;
                float bays = Mathf.Max(1, Mathf.Round(w / 2.667f)) / 6, shift = random.Next(6) / 6f, lift = random.Next(4) / 4f;
                m.Push(Vector3.zero, yaw);
                m.Quad(skin, new Vector3(-w * .5f, 0, d), new Vector3(-w * .5f, height, d), new Vector3(w * .5f, height, d), new Vector3(w * .5f, 0, d),
                    new Vector2(shift, lift), new Vector2(shift + bays, lift + height / 12));
                m.Pop();
            }
            m.Box("ConcreteDark", 0, height + .3f, 0, width + .2f, .6f, depth + .2f);
            m.Box("ConcreteDark", Range(-.25f, .25f) * width, height + 1.6f, 0, 3, 2.2f, 3);
            if (Chance(.6f))
            {
                float a = Range(-.35f, .35f) * width;
                m.Tube("Iron", new Vector3(a, height, 1), .06f, .03f, Range(4, 7), 5);
                for (int k = 0; k < 3; k++) m.Box("Iron", a, height + 2.6f + k * .5f, 1, 1.6f - k * .3f, .05f, .05f);
            }
            m.Pop();
        }

        void Skyline()
        {
            var m = new Mason();
            foreach (var b in new[]
            {
                new Vector4(-14.6f, 57, 8, 14), new Vector4(15, 42, 8, 12), new Vector4(12.5f, 58, 13, 12),
                new Vector4(-36, 43, 14, 12), new Vector4(-54, 45, 16, 13), new Vector4(-38, 60, 16, 12),
                new Vector4(38, 43, 14, 12), new Vector4(56, 45, 16, 13), new Vector4(40, 60, 16, 12),
                new Vector4(-22.6f, 71, 34, 9), new Vector4(24.6f, 71, 34, 9)
            }) Block(m, b.x, b.y, b.z, b.w, Range(15, 25));
            Far(m.Finish("Skyline, north", set));

            m = new Mason();
            foreach (int s in new[] { -1, 1 })
            {
                Block(m, s * 47, -19.4f, 13, 4, 15);
                Block(m, s * 47, 15, 13, 4, 15);
                Block(m, s * 70, -14, 9, 10, 21);
                Block(m, s * 70, 11, 9, 10, 18);
                Block(m, s * 71, -2, 8, 14, 24);
                // These close the long roads, so that no view ends in fog alone.
                foreach (float z in new[] { 20f, -17 })
                {
                    Block(m, s * 85, z, 10, 16, 18);
                    m.Box("Black", s * 79.97f, 2.8f, z, .12f, 5.6f, 6);
                    m.Box("Stone", s * 79.95f, 5.9f, z, .4f, .6f, 7.4f);
                }
            }
            Far(m.Finish("Skyline, east and west", set));

            // The other side: tall grey blocks in a line, chimneys, and the broadcast tower.
            m = new Mason();
            for (int i = 0; i < 9; i++)
            {
                Block(m, -76 + i * 19 + Range(-1, 1), -52, 14.5f, 10, i % 3 == 1 ? 27 : Range(15, 22), "Panel");
                Block(m, -84 + i * 20, -71, 15, 10, Range(27, 36), i % 2 == 0 ? "Panel" : "PanelGreen");
            }
            foreach (float x in new[] { -39f, -33.5f })
            {
                m.Tube("Brick", new Vector3(x, 0, -60), 1.7f, 1, 34, 14);
                m.Tube("White", new Vector3(x, 29, -60), 1.22f, 1.12f, 2.2f, 14, false);
            }
            m.Push(new Vector3(24, 0, -62));
            m.Tube("Concrete", Vector3.zero, 2.6f, 1.1f, 40, 14);
            m.Ball("Metal", new Vector3(0, 42, 0), 4.2f, 18);
            m.Tube("LitDim", new Vector3(0, 41.6f, 0), 4.26f, 4.26f, .6f, 24, false);
            m.Tube("White", new Vector3(0, 46, 0), .8f, .5f, 6, 10);
            m.Tube("Red", new Vector3(0, 52, 0), .5f, .3f, 5, 10);
            m.Tube("White", new Vector3(0, 57, 0), .3f, .1f, 6, 8);
            m.Ball("Neon", new Vector3(0, 63, 0), .4f, 8);
            m.Pop();
            Far(m.Finish("Skyline, south", set));

            // A closed ring of rooftops, almost lost in the haze, inside the far plane of every camera.
            m = new Mason();
            const int sides = 48;
            for (int i = 0; i < sides; i++)
            {
                float height = Range(15, 27);
                m.Push(Vector3.zero, i * 360f / sides);
                m.Box("ConcreteDark", 0, height * .5f, 116, 15.6f, height, 6);
                if (i % 3 == 0) m.Box("ConcreteDark", Range(-5, 5), height + 2, 116, 4, 4, 4);
                m.Pop();
            }
            Far(m.Finish("Horizon", set));

            m = new Mason();
            Ministry(m, new Vector3(-3, 0, 52));
            m.Finish("Ministry of Crumbs", set);
        }

        /// Too far away for its shadow to be drawn.
        static void Far(GameObject part) { part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        void Ministry(Mason m, Vector3 p)
        {
            m.Push(p);
            m.Box("Stone", 0, .5f, -1.6f, 12, 1, 3.4f);
            m.Box("ConcreteDark", 0, 7, 6, 11, 14, 12);
            foreach (int s in new[] { -1, 1 }) m.Box("Concrete", s * 4.9f, 8, -.4f, 1.6f, 16, 2);
            for (int k = 0; k < 6; k++)
            {
                float x = -4 + k * 1.6f;
                m.Box("Concrete", x, 7, -.3f, .4f, 12, .8f);
                if (k < 5) for (int r = 0; r < 3; r++) m.Box(Chance(.6f) ? "Lit" : "GlassDark", x + .8f, 4.6f + r * 3.3f, -.04f, 1, 2.5f, .12f);
            }
            m.Box("WoodDark", 0, 2, -.12f, 2, 2.8f, .3f);
            m.Box("Concrete", 0, 14.4f, -.2f, 12, 1.6f, 2.4f);
            Print(m, MinistrySign, new Vector3(0, 14.4f, -1.42f), 10.4f);
            m.Box("ConcreteDark", 0, 19, 5, 5.4f, 9, 5.4f);
            Print(m, ClockFace, new Vector3(0, 20.6f, 2.26f), 3, "SignsLit");
            m.Hip("Copper", new Vector3(0, 23.5f, 5), 6, 6, 4, 2.7f);
            m.Tube("Iron", new Vector3(0, 27.5f, 5), .2f, .04f, 9, 6);
            m.Ball("Neon", new Vector3(0, 36.5f, 5), .22f, 8);
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube("Metal", new Vector3(s * 4, 0, -3.4f), .08f, .05f, 8, 6);
                m.Box("Red", s * 4 + .75f, 7.2f, -3.4f, 1.4f, 1.2f, .04f);
            }
            m.Pop();
        }

        // ------------------------------------------------------------------ movement

        readonly List<Transform> beams = new List<Transform>(), ducks = new List<Transform>(), cars = new List<Transform>();
        Transform tram;
        float clock;

        void Traffic()
        {
            var m = new Mason();
            for (int part = 0; part < 2; part++)
            {
                m.Push(new Vector3(0, 0, part * -8.4f));
                m.Box("Cream", 0, 1.1f, 0, 2.2f, 1.3f, 8);
                m.Box("Red", 0, .72f, 0, 2.24f, .5f, 8.04f);
                m.Box("Cream", 0, 2.9f, 0, 2.2f, .3f, 8);
                m.Hip("Iron", new Vector3(0, 3.05f, 0), 2.2f, 8, .25f, .4f);
                m.Box("LitDim", 0, 2.25f, 0, 2.1f, 1.05f, 7.9f);
                for (int k = 0; k < 8; k++)
                    foreach (int s in new[] { -1, 1 }) m.Box("Cream", s * 1.06f, 2.25f, -3.9f + k * 1.114f, .1f, 1.1f, .16f);
                for (int k = 0; k < 4; k++) m.Box("Black", (k % 2 * 2 - 1) * .7f, .25f, k < 2 ? -2.4f : 2.4f, .2f, .5f, 1.6f);
                m.Pop();
            }
            foreach (int s in new[] { -1, 1 })
            {
                m.Ball("Lamp", new Vector3(s * .6f, .95f, 4.03f), new Vector3(.15f, .15f, .05f), 8);
                m.Push(Vector3.zero, s * 90);
                Print(m, TramSign, new Vector3(0, 2.92f, -1.13f), 1.9f, "SignsLit");
                m.Pop();
            }
            m.Push(Vector3.zero, 180);
            Print(m, TramSign, new Vector3(0, 2.92f, -4.06f), 1.7f, "SignsLit");
            m.Pop();
            m.Bar("Iron", new Vector3(0, 3.2f, -1), new Vector3(0, 4.6f, .4f), .03f);
            m.Bar("Iron", new Vector3(0, 4.6f, .4f), new Vector3(0, 6.1f, -.8f), .03f);
            tram = m.Finish("Tram 7", set).transform;
            tram.localRotation = Quaternion.Euler(0, 90, 0);

            foreach (string paint in new[] { "CarBlue", "CarGrey", "Black" })
            {
                m = new Mason();
                Car(m, Vector3.zero, 0, paint);
                cars.Add(m.Finish("Passing car", set).transform);
            }
            Move(clock);
        }

        void Update()
        {
            if (!Application.isPlaying || set == null || PigeonOptions.Current.reduceMotion) return;
            var game = PigeonGame.Instance;
            if (game != null && game.running && game.paused) return;
            clock += Time.deltaTime;
            Move(clock);
        }

        void Move(float time)
        {
            tram.localPosition = new Vector3(Mathf.Repeat(time * 5.5f + 84, 230) - 92, 0, 20);
            for (int i = 0; i < cars.Count; i++)
            {
                bool east = i % 2 == 0;
                float x = Mathf.Repeat(time * (6.5f + i) + i * 70 + 40, 200) - 92;
                cars[i].localPosition = new Vector3(east ? x : -x, 0, east ? -18.4f : -15.7f);
                cars[i].localRotation = Quaternion.Euler(0, east ? 90 : -90, 0);
            }
            for (int i = 0; i < beams.Count; i++)
                beams[i].localRotation = Quaternion.Euler(11, Mathf.Sin(time * .22f + i * 2.1f) * 62 + 180 * (i % 2), 0);
            for (int i = 0; i < ducks.Count; i++)
            {
                float a = time * .12f + i * 1.257f;
                ducks[i].localPosition = new Vector3(-5 + Mathf.Cos(a) * 2.2f, .3f + Mathf.Sin(time * 1.6f + i) * .012f, 7 + Mathf.Sin(a) * 1.85f);
                ducks[i].localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
        }
    }
}
