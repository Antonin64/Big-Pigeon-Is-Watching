using System.Collections.Generic;
using UnityEngine;

namespace BigPigeon
{
    /// The divided city around the park. Everything is generated from code when the scene loads,
    /// so the scene file only stores this component.
    /// The park itself spans x -19..21 and z -14..17. A ring road, then streets, hide its edges.
    [ExecuteAlways]
    public sealed partial class CitySet : MonoBehaviour
    {
        // Gameplay runs inside these limits: nothing solid may be added on its routes.
        const float West = -19, East = 21, South = -14, North = 17, Road = 6;
        const float WallLine = -23.4f;

        Transform set;
        System.Random random;

        void OnEnable() { Rebuild(); }
        void OnDisable() { Clear(); }

        void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) { child.SetActive(false); Destroy(child); }
                else DestroyImmediate(child);
            }
            set = null;
            beams.Clear();
            ducks.Clear();
            cars.Clear();
            shops = 0;
        }

        public void Rebuild()
        {
            Clear();
            random = new System.Random(1961);
            set = PigeonWorld.Group("City", transform, Vector3.zero).transform;
            Ground();
            Park();
            Wall();
            Streets();
            Skyline();
            Traffic();
            foreach (var part in set.GetComponentsInChildren<Transform>(true))
                part.gameObject.hideFlags = HideFlags.DontSave;
        }

        float Range(float low, float high) { return low + (float)random.NextDouble() * (high - low); }
        bool Chance(float odds) { return random.NextDouble() < odds; }
        T Pick<T>(params T[] items) { return items[random.Next(items.Length)]; }

        // ------------------------------------------------------------------ signs

        // Pixel rectangles in the 2048 px sign sheet.
        static readonly Rect
            LeavingSign = new Rect(0, 0, 768, 512), CinemaSign = new Rect(768, 0, 1280, 256),
            MinistrySign = new Rect(768, 256, 1280, 128), VanSign = new Rect(768, 384, 512, 128),
            TramSign = new Rect(1280, 384, 768, 128), HotelSign = new Rect(0, 896, 256, 1024),
            ClockFace = new Rect(1792, 896, 256, 256), StreetSign = new Rect(256, 1472, 768, 128),
            ZoneSign = new Rect(1024, 1472, 768, 128), Boom = new Rect(256, 1600, 1024, 64);
        static Rect ShopSign(int i) { return new Rect(i % 2 * 1024, 512 + i / 2 % 3 * 128, 1024, 128); }
        static Rect Poster(int i) { return new Rect(256 + i % 4 * 384, 896, 384, 576); }

        /// A printed panel that faces local -z.
        static void Print(Mason m, Rect r, Vector3 centre, float width, string material = "Signs")
        {
            float height = width * r.height / r.width;
            var low = new Vector2(r.x / 2048, 1 - r.yMax / 2048);
            var high = new Vector2(r.xMax / 2048, 1 - r.y / 2048);
            Vector3 x = Vector3.right * width * .5f, y = Vector3.up * height * .5f;
            m.Quad(material, centre - x - y, centre - x + y, centre + x + y, centre + x - y, low, high);
        }

        // ------------------------------------------------------------------ ground

        static void Slab(Mason m, string material, float x0, float x1, float z0, float z1, float top, float thick = .3f)
        {
            m.Box(material, (x0 + x1) * .5f, top - thick * .5f, (z0 + z1) * .5f, x1 - x0, thick, z1 - z0);
        }

        void Ground()
        {
            var m = new Mason();
            // Reaches past the far plane of every camera in all directions.
            Slab(m, "Asphalt", -260, 260, -260, 260, -.16f, .2f);
            Slab(m, "Cobble", -80, 80, North, North + Road, -.05f, .2f);
            Slab(m, "Cobble", West - Road, West, South - Road, 64, -.04f, .2f);
            Slab(m, "Cobble", East, East + Road, South - Road, 64, -.04f, .2f);
            Slab(m, "Asphalt", -80, 80, South - Road, South, -.03f, .2f);
            Slab(m, "Cobble", -7.5f, 1.5f, North + Road, 50, -.05f, .2f);
            Slab(m, "Cobble", -60, West - Road, -5, 1, -.05f, .2f);
            Slab(m, "Cobble", East + Road, 62, -5, 1, -.05f, .2f);

            // Park platform with a stone kerb.
            Slab(m, "Stone", West, East, South, North, .02f);
            Slab(m, "Paving", West + .3f, East - .3f, South + .3f, North - .3f, .045f, .1f);

            // Outer pavements.
            float n = North + Road, w = West - Road, e = East + Road, s = South - Road;
            Walk(m, w - 40, w, n, n + 2); Walk(m, West, -7.5f, n, n + 2); Walk(m, 1.5f, East, n, n + 2); Walk(m, e, e + 40, n, n + 2);
            Walk(m, w - 2, w, s, -5); Walk(m, w - 2, w, 1, North);
            Walk(m, e, e + 2, s, -5); Walk(m, e, e + 2, 1, North);
            Walk(m, West, West + 2, n + 2, 60); Walk(m, East - 2, East, n + 2, 60);
            Walk(m, w - 2, w, n + 2, 60); Walk(m, e, e + 2, n + 2, 60);
            Walk(m, -9.5f, -7.5f, n + 2, 48); Walk(m, 1.5f, 3.5f, n + 2, 48);
            Walk(m, w - 50, w - 2, -7, -5); Walk(m, w - 50, w - 2, 1, 3);
            Walk(m, e + 2, e + 50, -7, -5); Walk(m, e + 2, e + 50, 1, 3);
            Slab(m, "Concrete", -80, 80, s - 2.6f, s, .06f);

            // Tram rails, in the north road.
            foreach (float z in new[] { 19.3f, 20.7f })
            {
                Slab(m, "Iron", -80, 80, z - .05f, z + .05f, -.035f, .05f);
                Slab(m, "Asphalt", -80, 80, z + .05f, z + .12f, -.043f, .05f);
            }

            // Road paint: crossings at the park gates, and a dashed line by the Wall.
            Crossing(m, -3, North + 3, 0); Crossing(m, 9, South - 3, 0);
            Crossing(m, West - 3, -2, 90); Crossing(m, East + 3, -2, 90);
            for (float x = -76; x < 78; x += 4) Slab(m, "White", x, x + 2, South - 3.08f, South - 2.92f, -.015f, .02f);
            foreach (float z in new[] { -12f, -8f, 4f, 8f, 12f })
            {
                Slab(m, "White", West - 3.06f, West - 2.94f, z, z + 1.8f, -.02f, .03f);
                Slab(m, "White", East + 2.94f, East + 3.06f, z, z + 1.8f, -.02f, .03f);
            }
            for (int i = 0; i < 14; i++)
            {
                // Manholes and tar patches.
                bool north = i % 2 == 0;
                var p = new Vector3(Range(-26, 28), north ? -.04f : -.02f, north ? Range(21.5f, 22.4f) : Range(-19, -15));
                m.Disc("Iron", p, .38f, 14);
            }
            Far(m.Finish("Ground", set));
        }

        static void Walk(Mason m, float x0, float x1, float z0, float z1)
        {
            Slab(m, "Stone", x0, x1, z0, z1, .05f);
            float inset = .22f;
            Slab(m, "Paving", x0 + inset, x1 - inset, z0 + inset, z1 - inset, .065f, .1f);
        }

        static void Crossing(Mason m, float x, float z, float yaw)
        {
            m.Push(new Vector3(x, 0, z), yaw);
            for (int i = -3; i <= 3; i++) Slab(m, "White", i * .8f - .22f, i * .8f + .22f, -2.3f, 2.3f, -.018f, .03f);
            m.Pop();
        }

        // ------------------------------------------------------------------ park

        void Park()
        {
            var m = new Mason();
            // Same surface heights as before: lawns at .045 and paths at .115.
            Lawn(m, West + 2, -6, South + 2, -5.5f); Lawn(m, 0, East - 2, South + 2, -5.5f);
            Lawn(m, West + 2, -6, 1.5f, North - 2); Lawn(m, 0, 3, 1.5f, North - 2);
            Lawn(m, 3, East - 2, 7, North - 2); Lawn(m, 15, East - 2, 1.5f, 7);
            Slab(m, "Paving", West + .6f, East - .6f, -5.5f, 1.5f, .115f, .1f);
            Slab(m, "Paving", -6, 0, South + .6f, North - .6f, .117f, .1f);
            Slab(m, "Cobble", 3, 15, -5, 7, .14f, .12f);
            foreach (float z in new[] { -5.5f, 1.5f }) Slab(m, "Stone", West + .6f, East - .6f, z - .09f, z + .09f, .125f, .1f);

            Pool(m, new Vector3(-5, 0, 7));
            Statue(m, new Vector3(-11.8f, 0, 10.4f));
            Kiosk(m, new Vector3(12, 0, 9));
            Posters(m, new Vector3(4.4f, 0, 9.2f));
            PhoneBox(m, new Vector3(-17.7f, 0, 5.6f), 90);

            foreach (var p in new[] { new Vector3(-10, 0, 4), new Vector3(0, 0, 7), new Vector3(3, 0, -7) })
                Bench(m, p, p.x == -10 && p.z > 0 ? 180 : p.x == 0 ? 90 : 0);
            Table(m, 6, 1, true); Table(m, 11, 2, false); Table(m, 8, -3, true); Table(m, 13, -4, false);

            // Full crowns stand behind the action. The south side, where the cameras fly, has bare trees.
            // Trees keep clear of the gates and of the building plots (CitySystem.Positions).
            Tree(m, -14.2f, 8.2f, 4.6f, true); Tree(m, 1.2f, 11.6f, 4.4f, true); Tree(m, 9.6f, 14.2f, 5, true);
            Tree(m, -11.6f, 15.4f, 5, true); Tree(m, 18.6f, 8.3f, 4.6f, true);
            Tree(m, -7.6f, -11.4f, 4.6f, false); Tree(m, 18.3f, -7.4f, 5, false);
            Tree(m, 10.6f, -12.6f, 4.4f, false); Tree(m, 18.6f, -12.2f, 4.4f, false); Tree(m, -13.9f, -12.8f, 4.2f, false);

            // Low hedges along the edge of the park, open at every gate.
            Hedge(m, West + 1, West + 1, South + 2.4f, -6.4f); Hedge(m, West + 1, West + 1, 2.6f, 4); Hedge(m, West + 1, West + 1, 7.2f, North - 2.4f);
            Hedge(m, East - 1, East - 1, South + 2.4f, -6.4f); Hedge(m, East - 1, East - 1, 3.4f, North - 2.4f);
            Hedge(m, West + 2, -6.8f, North - .9f, North - .9f); Hedge(m, .8f, 1, North - .9f, North - .9f); Hedge(m, 4, East - 2, North - .9f, North - .9f);
            m.Finish("Park", set);

            Lamp(new Vector3(-15.4f, 0, -6.4f), 1);
            foreach (float x in new[] { -5f, 3.4f, 11.2f }) Lamp(new Vector3(x, 0, -6.6f), x < 0 ? 1 : -1);
            Lamp(new Vector3(-6.4f, 0, 12.6f), 1); Lamp(new Vector3(6, 0, 10.4f), -1);

            for (int i = 0; i < 3; i++) Bin(i == 0 ? "BIN_07" : "Public bin", new Vector3(i == 0 ? -11 : 2 + i * 5, 0, i == 0 ? -.5f : i == 1 ? 8.6f : 12));
            for (int i = 0; i < 5; i++)
            {
                var duck = PigeonWorld.Bird(set, "Duck " + i, i % 2 == 0 ? "8C7458" : "A89168", true).transform;
                duck.localPosition = new Vector3(-7 + i, .46f, 7 + Mathf.Sin(i) * 1.3f);
                duck.localScale = Vector3.one * .75f;
                duck.localRotation = Quaternion.Euler(0, i * 61, 0);
                ducks.Add(duck);
            }

            var sign = PigeonWorld.Group("Sign", set, new Vector3(12, 2.62f, 7.02f));
            var text = sign.AddComponent<TextMesh>();
            text.text = "FRITES";
            text.fontSize = 48;
            text.characterSize = .1f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = PigeonWorld.Hex("F8EACA");
        }

        void Lawn(Mason m, float x0, float x1, float z0, float z1)
        {
            Slab(m, "Stone", x0, x1, z0, z1, .06f, .1f);
            Slab(m, "Grass", x0 + .12f, x1 - .12f, z0 + .12f, z1 - .12f, .075f, .1f);
            float area = (x1 - x0) * (z1 - z0);
            for (int i = 0; i < area * .5f; i++)
            {
                // Fallen leaves and tufts.
                var p = new Vector3(Range(x0 + .4f, x1 - .4f), .08f, Range(z0 + .4f, z1 - .4f));
                if (Chance(.35f))
                    for (int k = 0; k < 3; k++)
                        m.Bar("Hedge", p, p + new Vector3(Range(-.12f, .12f), Range(.12f, .26f), Range(-.12f, .12f)), .025f, 0, 3);
                else
                {
                    m.Push(p, Range(0, 360)).Box(Pick("LeafAmber", "LeafRust", "LeafOlive"), 0, .006f, 0, .16f, .012f, .11f);
                    m.Pop();
                }
            }
        }

        void Hedge(Mason m, float x0, float x1, float z0, float z1)
        {
            var size = new Vector3(Mathf.Max(.7f, x1 - x0), .62f, Mathf.Max(.7f, z1 - z0));
            m.Box("Hedge", new Vector3((x0 + x1) * .5f, .36f, (z0 + z1) * .5f), size);
            float length = Mathf.Max(size.x, size.z);
            bool along = size.x > size.z;
            for (float t = .4f; t < length; t += .55f)
                m.Ball("Hedge", new Vector3(along ? x0 + t : x0, .62f, along ? z0 : z0 + t), new Vector3(Range(.34f, .46f), Range(.12f, .24f), Range(.34f, .46f)), 7);
        }

        void Tree(Mason m, float x, float z, float height, bool leaves)
        {
            m.Push(new Vector3(x, 0, z), Range(0, 360));
            m.Ring("Iron", new Vector3(0, .04f, 0), .75f, .62f, .1f, 14);
            m.Disc("Soil", new Vector3(0, .085f, 0), .64f, 14);
            float fork = leaves ? height * .5f : height * .42f;
            m.Tube("Bark", Vector3.zero, .21f, .13f, fork, 8, false);
            m.Tube("Bark", Vector3.zero, .3f, .2f, .25f, 8, false);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72 + Range(-20, 20);
                var way = Quaternion.Euler(0, angle, 0) * new Vector3(0, 1, Range(.45f, .8f));
                Branch(m, new Vector3(0, fork - .1f, 0), way.normalized, height * .26f, .085f, leaves ? 1 : 3);
            }
            if (leaves)
            {
                string main = Pick("LeafAmber", "LeafRust", "LeafOlive"), other = Pick("LeafAmber", "LeafOlive");
                for (int i = 0; i < 13; i++)
                {
                    float angle = i * 2.4f, reach = i == 0 ? 0 : Mathf.Lerp(.5f, 1.35f, i / 13f);
                    var p = new Vector3(Mathf.Cos(angle) * reach, height * .86f + Range(-.75f, .75f) * (1.5f - reach * .6f), Mathf.Sin(angle) * reach);
                    float size = Range(.5f, .85f);
                    m.Ball(i % 4 == 3 ? other : main, p, new Vector3(size, size * .78f, size), 7);
                }
            }
            m.Pop();
        }

        void Branch(Mason m, Vector3 from, Vector3 way, float length, float thick, int more)
        {
            var to = from + way * length;
            m.Bar("Bark", from, to, thick, thick * .55f, 4);
            if (more == 0) return;
            for (int i = 0; i < (more == 3 ? 3 : 2); i++)
            {
                var turn = Quaternion.Euler(Range(-42, 42), Range(0, 360), Range(-42, 42)) * way;
                Branch(m, Vector3.Lerp(from, to, Range(.6f, 1)), (turn + Vector3.up * .35f).normalized, length * Range(.6f, .8f), thick * .55f, more - 1);
            }
        }

        static void Pool(Mason m, Vector3 p)
        {
            m.Push(p, Vector3.zero, new Vector3(1, 1, .857f));
            m.Ring("Stone", Vector3.zero, 3.5f, 3.08f, .52f, 40);
            m.Ring("Stone", new Vector3(0, .5f, 0), 3.62f, 2.98f, .12f, 40);
            m.Disc("Water", new Vector3(0, .5f, 0), 3.1f, 40);
            m.Pop();
            m.Push(p);
            m.Tube("Stone", Vector3.zero, .55f, .3f, .9f, 12, false);
            m.Tube("Stone", new Vector3(0, .9f, 0), .2f, .2f, .75f, 12, false);
            m.Tube("Stone", new Vector3(0, 1.6f, 0), .25f, 1.05f, .25f, 20, false);
            m.Ring("Stone", new Vector3(0, 1.84f, 0), 1.08f, .92f, .07f, 20);
            m.Disc("Water", new Vector3(0, 1.86f, 0), .95f, 20);
            m.Tube("Copper", new Vector3(0, 1.8f, 0), .14f, .05f, .5f, 8);
            for (int i = 0; i < 8; i++)
            {
                // Water arcs from the basin to the pool.
                float angle = i * Mathf.PI / 4;
                var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 last = way * 1.02f + Vector3.up * 1.92f;
                for (int k = 1; k <= 5; k++)
                {
                    float t = k / 5f;
                    var next = way * (1.02f + t * .75f) + Vector3.up * (1.92f + .18f * t - 1.58f * t * t);
                    m.Bar("Foam", last, next, .028f, .028f, 4);
                    last = next;
                }
            }
            m.Pop();
        }

        static void Statue(Mason m, Vector3 p)
        {
            // The founder: a bronze pigeon with binoculars.
            m.Push(p, -25);
            m.Box("Stone", 0, .18f, 0, 2.1f, .36f, 2.1f);
            m.Box("Stone", 0, .95f, 0, 1.45f, 1.2f, 1.45f);
            m.Box("Stone", 0, 1.6f, 0, 1.7f, .16f, 1.7f);
            m.Box("Brass", 0, 1, -.735f, .9f, .4f, .03f);
            m.Push(new Vector3(0, 1.68f, 0));
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube("Copper", new Vector3(s * .17f, 0, 0), .07f, .07f, .5f, 8);
                m.Box("Copper", s * .17f, .04f, -.1f, .16f, .08f, .36f);
                m.Ball("Copper", new Vector3(s * .42f, .98f, .12f), new Vector3(.13f, .5f, .4f), 12);
                m.Push(new Vector3(s * .13f, 1.88f, -.42f), new Vector3(-90, 0, 0), Vector3.one).Tube("Iron", Vector3.zero, .12f, .085f, .34f, 10);
                m.Pop();
            }
            m.Ball("Copper", new Vector3(0, .95f, 0), new Vector3(.46f, .58f, .5f), 14);
            m.Ball("Copper", new Vector3(0, 1.5f, -.06f), new Vector3(.25f, .42f, .25f), 12);
            m.Ball("Copper", new Vector3(0, 1.88f, -.1f), new Vector3(.27f, .26f, .29f), 12);
            m.Push(new Vector3(0, .62f, .5f), new Vector3(38, 0, 0), Vector3.one).Box("Copper", 0, 0, .2f, .42f, .1f, .7f);
            m.Pop(); m.Pop(); m.Pop();
        }

        static void Kiosk(Mason m, Vector3 p)
        {
            m.Push(p);
            m.Box("Teal", 0, .55f, 0, 4, 1.1f, 2.8f);
            m.Box("Teal", 0, 1.8f, 1.3f, 4, 1.6f, .2f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("Teal", s * 1.9f, 1.8f, 0, .2f, 1.6f, 2.8f);
                m.Box("Cream", s * 2.01f, .85f, 0, .03f, .12f, 2.8f);
            }
            m.Box("Lit", 0, 1.75f, 1.18f, 3.5f, 1.2f, .05f);
            m.Box("Cream", 0, .85f, -1.41f, 4, .12f, .03f);
            m.Box("WoodLight", 0, 1.16f, -1.5f, 4.4f, .1f, 1);
            m.Box("Metal", -1, 1.45f, 0, 1.1f, .5f, .7f);
            m.Box("Metal", .6f, 1.4f, .1f, .8f, .4f, .6f);
            for (int i = 0; i < 4; i++)
            {
                // Paper cones of fries on the counter.
                m.Tube("Red", new Vector3(1 + i * .28f, 1.21f, -1.65f), .04f, .1f, .2f, 8, false);
                for (int k = 0; k < 5; k++) m.Bar("Fries", new Vector3(1 + i * .28f, 1.3f, -1.65f), new Vector3(1 + i * .28f + Mathf.Sin(k * 1.3f) * .1f, 1.54f, -1.65f + Mathf.Cos(k * 1.3f) * .07f), .016f);
            }
            m.Box("Red", 0, 2.62f, -1.75f, 4.4f, .5f, .1f);
            m.Box("Cream", 0, 2.9f, -1.75f, 4.5f, .07f, .14f);
            m.Hip("Red", new Vector3(0, 2.65f, 0), 4.7f, 3.5f, .7f, 1.3f);
            for (int i = 0; i < 10; i++) m.Box(i % 2 == 0 ? "Cream" : "Red", -2.02f + i * .45f, 2.3f, -1.95f, .45f, .22f, .05f);
            m.Tube("Iron", new Vector3(1.2f, 3.1f, .5f), .12f, .12f, .9f, 8);
            Print(m, Poster(2), new Vector3(0, 0, 0) + new Vector3(-1.3f, .55f, -1.43f), .62f);
            m.Pop();
        }

        static void Posters(Mason m, Vector3 p)
        {
            m.Push(p);
            m.Tube("Stone", Vector3.zero, .72f, .68f, .3f, 20);
            m.Tube("Green", new Vector3(0, .3f, 0), .58f, .58f, 2.3f, 20);
            m.Tube("Green", new Vector3(0, 2.6f, 0), .78f, .72f, .16f, 20);
            m.Tube("Copper", new Vector3(0, 2.76f, 0), .66f, .1f, .5f, 20);
            m.Ball("Brass", new Vector3(0, 3.32f, 0), .1f, 8);
            for (int i = 0; i < 4; i++)
            {
                m.Push(Vector3.zero, i * 90 + 8);
                Print(m, Poster(i), new Vector3(0, 1.45f, -.6f), .84f);
                m.Pop();
            }
            m.Pop();
        }

        static void PhoneBox(Mason m, Vector3 p, float yaw)
        {
            m.Push(p, yaw);
            m.Box("Stone", 0, .08f, 0, 1.1f, .16f, 1.1f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) m.Box("Yellow", x * .44f, 1.3f, z * .44f, .1f, 2.3f, .1f);
            foreach (int x in new[] { -1, 1 }) { m.Box("GlassPale", x * .44f, 1.45f, 0, .02f, 1.8f, .8f); m.Box("Yellow", x * .44f, .4f, 0, .05f, .5f, .8f); }
            m.Box("Yellow", 0, 1.3f, .45f, .9f, 2.3f, .06f);
            m.Box("Yellow", 0, 2.5f, 0, 1.06f, .2f, 1.06f);
            m.Box("Lamp", 0, 2.37f, 0, .6f, .06f, .6f);
            m.Box("Black", 0, 1.45f, .36f, .34f, .5f, .14f);
            m.Bar("Black", new Vector3(-.12f, 1.56f, .24f), new Vector3(.12f, 1.56f, .24f), .035f, .035f, 6);
            m.Pop();
        }

        static void Bench(Mason m, Vector3 p, float yaw)
        {
            m.Push(p, yaw);
            for (int i = 0; i < 4; i++) m.Box("WoodLight", 0, .56f, -.24f + i * .16f, 2.3f, .06f, .12f);
            for (int i = 0; i < 3; i++) m.Box("WoodLight", 0, .78f + i * .18f, -.36f - i * .03f, 2.3f, .13f, .05f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("Iron", s * .95f, .28f, 0, .07f, .56f, .5f);
                m.Box("Iron", s * .95f, .85f, -.4f, .07f, .7f, .06f);
                m.Box("Iron", s * .95f, .78f, .02f, .07f, .05f, .6f);
            }
            m.Pop();
        }

        static void Table(Mason m, float x, float z, bool parasol)
        {
            m.Push(new Vector3(x, .12f, z));
            m.Tube("Stone", new Vector3(0, .86f, 0), .78f, .8f, .06f, 24);
            m.Tube("Iron", Vector3.zero, .35f, .06f, .12f, 12, false);
            m.Tube("Iron", Vector3.zero, .045f, .045f, .88f, 8, false);
            foreach (int s in new[] { -1, 1 })
            {
                m.Push(new Vector3(s * 1.35f, 0, 0), s * 90);
                m.Tube("WoodLight", new Vector3(0, .5f, 0), .3f, .3f, .05f, 14);
                foreach (int a in new[] { -1, 1 })
                {
                    foreach (int b in new[] { -1, 1 }) m.Bar("Iron", new Vector3(a * .2f, .5f, b * .2f), new Vector3(a * .28f, 0, b * .28f), .022f);
                    m.Bar("Iron", new Vector3(a * .22f, .5f, .22f), new Vector3(a * .2f, 1, .32f), .022f);
                }
                m.Box("WoodLight", 0, .98f, .32f, .48f, .16f, .04f);
                m.Pop();
            }
            m.Tube("White", new Vector3(.22f, .92f, 0), .2f, .25f, .025f, 16);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 1.7f;
                m.Bar("Fries", new Vector3(.22f + Mathf.Sin(a) * .13f, .96f + i * .008f, Mathf.Cos(a) * .12f), new Vector3(.22f - Mathf.Sin(a + .5f) * .12f, .97f + i * .01f, -Mathf.Cos(a + .5f) * .12f), .025f);
            }
            m.Tube("White", new Vector3(-.3f, .92f, .2f), .06f, .08f, .12f, 10);
            m.Box("Cream", -.28f, .925f, -.28f, .42f, .012f, .3f);
            if (parasol)
            {
                m.Tube("WoodLight", Vector3.zero, .035f, .035f, 3.4f, 8);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4, b = (i + 1) * Mathf.PI / 4;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 1.75f, 2.75f, Mathf.Sin(a) * 1.75f), q = new Vector3(Mathf.Cos(b) * 1.75f, 2.75f, Mathf.Sin(b) * 1.75f), top = new Vector3(0, 3.35f, 0);
                    string cloth = i % 2 == 0 ? "Red" : "Cream";
                    m.Quad(cloth, p, top, top, q);
                    m.Quad(cloth, q, top, top, p);
                    m.Quad(cloth, p + Vector3.down * .18f, p, q, q + Vector3.down * .18f);
                    m.Quad(cloth, q + Vector3.down * .18f, q, p, p + Vector3.down * .18f);
                }
            }
            m.Pop();
        }

        void Lamp(Vector3 p, int side, bool lit = true)
        {
            var m = new Mason();
            LampPost(m, Vector3.zero, side);
            var lamp = m.Finish("Lamp", set, p).transform;
            if (!lit) return;
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(lamp, false);
            light.transform.localPosition = new Vector3(side * .75f, 3.5f, 0);
            light.type = LightType.Point;
            light.color = PigeonWorld.Hex("FFC27A");
            light.intensity = 6;
            light.range = 9;
            light.shadows = LightShadows.None;
        }

        static void LampPost(Mason m, Vector3 p, int side)
        {
            m.Push(p);
            m.Tube("Iron", Vector3.zero, .17f, .12f, .5f, 10);
            m.Tube("Iron", new Vector3(0, .5f, 0), .06f, .045f, 3.7f, 8);
            m.Bar("Iron", new Vector3(0, 4.15f, 0), new Vector3(side * .75f, 4.3f, 0), .035f);
            m.Bar("Iron", new Vector3(0, 3.7f, 0), new Vector3(side * .45f, 4.22f, 0), .02f);
            m.Tube("Iron", new Vector3(side * .75f, 4.02f, 0), .34f, .06f, .24f, 14);
            m.Ball("Lamp", new Vector3(side * .75f, 3.97f, 0), new Vector3(.2f, .17f, .2f), 10);
            m.Pop();
        }

        void Bin(string name, Vector3 p)
        {
            var m = new Mason();
            m.Tube("Green", new Vector3(0, .06f, 0), .34f, .4f, 1.1f, 16);
            m.Ring("Iron", new Vector3(0, 1.12f, 0), .46f, .34f, .07f, 16);
            m.Disc("Black", new Vector3(0, 1.17f, 0), .35f, 16);
            for (int k = 0; k < 14; k++)
            {
                float a = k * Mathf.PI / 7;
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                m.Bar("Iron", way * .35f + Vector3.up * .08f, way * .42f + Vector3.up * 1.14f, .018f);
            }
            m.Ball("Cream", new Vector3(.1f, 1.2f, .05f), new Vector3(.16f, .1f, .13f), 7);
            m.Finish(name, set, p);
        }
    }
}
