using UnityEngine;

namespace BigPigeon
{
    /// The twelve buildings the player can construct. All fit the same 3.2 x 2.8 m plot,
    /// and each keeps a distinct outline from above, for the city map.
    public static class AgencyBuildings
    {
        public static void Raise(Transform root, int id, int level, string colour)
        {
            var m = new Mason();
            float h = 1.5f + level * .7f, roof = h + .3f;
            string wall = "#" + colour;
            m.Box("Stone", 0, .15f, 0, 3.2f, .3f, 2.8f);
            if (id == 5) Watchtower(m, wall, roof + .9f);
            else if (id == 9) Garden(m, level);
            else
            {
                m.Box(wall, 0, h * .5f + .3f, 0, 2.7f, h, 2.3f);
                m.Box("Stone", 0, roof + .05f, 0, 2.95f, .16f, 2.55f);
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) m.Box("Stone", x * 1.33f, h * .5f + .3f, z * 1.13f, .16f, h, .16f);
                int rows = Mathf.Max(1, level);
                for (int side = 0; side < 4; side++)
                {
                    m.Push(Vector3.zero, side * 90);
                    float face = side % 2 == 0 ? -1.15f : -1.35f;
                    int count = side % 2 == 0 ? 3 : 2;
                    for (int row = 0; row < rows; row++)
                        for (int k = 0; k < count; k++)
                        {
                            if (side == 0 && row == 0 && k == 1) continue;
                            Window(m, (k - (count - 1) * .5f) * .82f, 1.1f + row * .72f, face, (id + side + row * 2 + k) % 3 != 0);
                        }
                    m.Pop();
                }
                m.Box("Stone", 0, .78f, -1.17f, .72f, 1.1f, .1f);
                m.Box("WoodDark", 0, .75f, -1.22f, .54f, .96f, .06f);
                m.Ball("Lamp", new Vector3(0, 1.45f, -1.26f), .07f, 8);
                Rooftop(m, id, level, roof + .13f, wall);
            }
            m.Finish("Building", root);
        }

        static void Window(Mason m, float x, float y, float face, bool lit)
        {
            m.Box("Stone", x, y, face, .46f, .56f, .08f);
            m.Box(lit ? "Lit" : "GlassDark", x, y, face - .03f, .36f, .46f, .05f);
            m.Box("White", x, y, face - .05f, .03f, .46f, .04f);
        }

        static void Dish(Mason m, Vector3 p, float radius, float yaw, float tilt)
        {
            m.Tube("Metal", p, .06f, .05f, .4f, 6);
            m.Push(p + Vector3.up * .4f, new Vector3(tilt, yaw, 0), Vector3.one);
            m.Tube("White", Vector3.zero, .05f, radius, radius * .35f, 16, false);
            m.Ring("White", Vector3.up * radius * .33f, radius + .02f, radius - .05f, .03f, 16);
            m.Disc("Metal", Vector3.up * radius * .16f, radius * .5f, 14);
            m.Tube("Iron", Vector3.zero, .02f, .02f, radius * .8f, 5);
            m.Pop();
        }

        static void Mast(Mason m, Vector3 p, float height)
        {
            m.Tube("Iron", p, .04f, .02f, height, 5);
            for (int k = 0; k < 3; k++) m.Box("Iron", p.x, p.y + height * (.6f + k * .14f), p.z, .9f - k * .2f, .03f, .03f);
            m.Ball("Neon", p + Vector3.up * height, .05f, 6);
        }

        static void Rooftop(Mason m, int id, int level, float y, string wall)
        {
            switch (id)
            {
                case 0: // Headquarters: aerials and a command cabin.
                    m.Box("ConcreteDark", -.5f, y + .35f, .2f, 1.2f, .7f, 1.1f);
                    m.Box("Lit", -.5f, y + .42f, -.37f, .9f, .26f, .04f);
                    Mast(m, new Vector3(.8f, y, .6f), 2.2f + level * .3f);
                    Mast(m, new Vector3(.3f, y, .8f), 1.6f);
                    Dish(m, new Vector3(.75f, y, -.45f), .45f, 200, 50);
                    break;
                case 1: // Grand loft: a dovecote.
                    m.Box("WoodLight", 0, y + .5f, 0, 1.9f, 1, 1.5f);
                    for (int k = 0; k < 8; k++) m.Box("Black", -.66f + k % 4 * .44f, y + .3f + k / 4 * .42f, -.76f, .2f, .24f, .03f);
                    for (int k = 0; k < 2; k++) m.Box("WoodDark", 0, y + .14f + k * .42f, -.86f, 1.9f, .04f, .2f);
                    m.Hip("TilesRed", new Vector3(0, y + 1, 0), 2.3f, 1.9f, .65f, .9f);
                    break;
                case 2: // Observatory.
                    m.Tube("White", new Vector3(0, y, 0), .95f, .95f, .4f, 20);
                    m.Ball("Copper", new Vector3(0, y + .4f, 0), .95f, 18);
                    m.Push(new Vector3(0, y + .8f, -.2f), new Vector3(-50, 0, 0), Vector3.one).Tube("Iron", Vector3.zero, .16f, .2f, 1.1f, 10);
                    m.Pop();
                    break;
                case 3: // Workshop: saw-tooth roof and a chimney.
                    for (int k = 0; k < 3; k++)
                    {
                        float x = -.9f + k * .9f;
                        Vector3 a = new Vector3(x - .45f, y, -1.2f), b = new Vector3(x - .45f, y, 1.2f), up = Vector3.up * .55f, w = Vector3.right * .9f;
                        m.Quad("Tiles", a + up, b + up, b + w, a + w);
                        m.Quad("Lit", b, b + up, a + up, a);
                        m.Quad("Stone", a, a + up, a + w, a + w);
                        m.Quad("Stone", b + w, b + w, b + up, b);
                    }
                    m.Tube("Brick", new Vector3(1, y, .8f), .2f, .15f, 1.7f, 10);
                    break;
                case 4: // Clinic.
                    foreach (int yaw in new[] { 0, 90, 180, 270 })
                    {
                        m.Push(new Vector3(0, y + .55f, 0), yaw);
                        m.Box("White", 0, 0, -.5f, 1.1f, 1.1f, .1f);
                        m.Box("Red", 0, 0, -.57f, .8f, .24f, .05f);
                        m.Box("Red", 0, 0, -.57f, .24f, .8f, .05f);
                        m.Pop();
                    }
                    m.Box("White", 0, y + 1.1f, 0, 1.2f, .06f, 1.2f);
                    m.Box("Red", 0, y + 1.15f, 0, .9f, .05f, .26f);
                    m.Box("Red", 0, y + 1.15f, 0, .26f, .05f, .9f);
                    break;
                case 6: // Market: striped canopy.
                    for (int k = 0; k < 8; k++)
                    {
                        float x = -1.4f + k * .35f;
                        Vector3 a = new Vector3(x, 1.55f, -1.95f), b = new Vector3(x, 1.95f, -1.2f), w = Vector3.right * .35f;
                        m.Quad(k % 2 == 0 ? "Red" : "Cream", a, b, b + w, a + w);
                        m.Quad(k % 2 == 0 ? "Red" : "Cream", a + w, b + w, b, a);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        m.Box("WoodLight", -.9f + k * .9f, .5f, -1.6f, .7f, .4f, .5f);
                        for (int n = 0; n < 4; n++) m.Ball(k == 1 ? "LeafAmber" : "Fries", new Vector3(-1.1f + k * .9f + n % 2 * .3f, .74f, -1.7f + n / 2 * .22f), .13f, 7);
                    }
                    m.Hip("TilesRed", new Vector3(0, y, 0), 2.8f, 2.4f, .8f, 1.1f);
                    break;
                case 7: // Air post: landing pad and windsock.
                    m.Tube("Asphalt", new Vector3(0, y, 0), 1.1f, 1.1f, .08f, 24);
                    m.Ring("Yellow", new Vector3(0, y + .06f, 0), .9f, .78f, .04f, 24);
                    m.Box("White", 0, y + .1f, 0, .14f, .03f, .7f);
                    m.Tube("Metal", new Vector3(1.15f, y, .9f), .03f, .03f, 1.4f, 5);
                    m.Bar("Red", new Vector3(1.15f, y + 1.35f, .9f), new Vector3(.5f, y + 1.2f, .7f), .14f, .07f, 8);
                    break;
                case 8: // Duck embassy: columns, dome and flags.
                    for (int k = 0; k < 4; k++) m.Tube("White", new Vector3(-.9f + k * .6f, .3f, -1.42f), .07f, .06f, 1.2f, 8);
                    m.Box("White", 0, 1.58f, -1.35f, 2.2f, .16f, .5f);
                    m.Tube("Stone", new Vector3(0, y, 0), .7f, .7f, .3f, 18);
                    m.Ball("Copper", new Vector3(0, y + .3f, 0), new Vector3(.7f, .6f, .7f), 16);
                    foreach (int s in new[] { -1, 1 }) { m.Tube("Metal", new Vector3(s * 1.1f, y, -.9f), .025f, .025f, 1.5f, 5); m.Box("Teal", s * 1.1f + .28f, y + 1.3f, -.9f, .5f, .32f, .02f); }
                    break;
                case 10: // Armory: vault door, crates and wire.
                    m.Box("ConcreteDark", 0, y + .2f, 0, 2.7f, .4f, 2.3f);
                    m.Push(new Vector3(0, .85f, -1.2f), new Vector3(-90, 0, 0), Vector3.one).Tube("Metal", Vector3.zero, .42f, .38f, .14f, 18);
                    m.Pop();
                    for (int k = 0; k < 5; k++) m.Box("Green", -.8f + k % 3 * .75f, y + .58f + k / 3 * .34f, .3f, .62f, .32f, .5f);
                    for (int k = 0; k < 7; k++) m.Box("Iron", -1.3f + k * .433f, y + .6f, -1.1f, .03f, .5f, .03f);
                    for (int k = 0; k < 3; k++) m.Box("Iron", 0, y + .5f + k * .15f, -1.1f, 2.6f, .02f, .02f);
                    break;
                default: // Academy: clock tower.
                    m.Hip("Tiles", new Vector3(0, y, 0), 2.9f, 2.5f, .7f, .9f);
                    m.Box(wall, 0, y + .8f, 0, .8f, 1.5f, .8f);
                    m.Hip("Copper", new Vector3(0, y + 1.55f, 0), 1, 1, .8f, .45f);
                    foreach (int yaw in new[] { 0, 90, 180, 270 })
                    {
                        m.Push(new Vector3(0, y + 1.1f, 0), yaw);
                        m.Push(new Vector3(0, 0, -.4f), new Vector3(-90, 0, 0), Vector3.one).Tube("White", Vector3.zero, .26f, .26f, .04f, 16);
                        m.Pop();
                        m.Bar("Black", new Vector3(0, 0, -.46f), new Vector3(.02f, .2f, -.46f), .014f);
                        m.Bar("Black", new Vector3(0, 0, -.46f), new Vector3(.13f, -.05f, -.46f), .016f);
                        m.Pop();
                    }
                    break;
            }
        }

        static void Watchtower(Mason m, string wall, float top)
        {
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) m.Bar("WoodDark", new Vector3(x * 1.1f, .3f, z * 1), new Vector3(x * .8f, top, z * .75f), .09f, .07f, 6);
            foreach (int s in new[] { -1, 1 })
            {
                m.Bar("WoodDark", new Vector3(-s * 1.05f, .5f, -.98f), new Vector3(s * .85f, top - .2f, -.77f), .04f);
                m.Bar("WoodDark", new Vector3(-s * 1.05f, .5f, .98f), new Vector3(s * .85f, top - .2f, .77f), .04f);
            }
            for (int k = 0; k < 7; k++) m.Box("WoodLight", 0, .5f + k * (top - .5f) / 7, -1.12f + k * .04f, .5f, .05f, .05f);
            m.Box("WoodDark", 0, top, 0, 2.3f, .14f, 2);
            m.Box(wall, 0, top + .4f, 0, 2, .7f, 1.7f);
            m.Box("GlassDark", 0, top + .98f, 0, 1.8f, .5f, 1.5f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) m.Box("WoodDark", x * .95f, top + .98f, z * .8f, .1f, .5f, .1f);
            m.Hip("Tiles", new Vector3(0, top + 1.22f, 0), 2.6f, 2.3f, .7f, 1);
            m.Ball("Lamp", new Vector3(0, top + .95f, -.95f), .17f, 10);
        }

        static void Garden(Mason m, int level)
        {
            // Greenhouse at the back, vegetable rows in front.
            m.Box("Grass", 0, .32f, 0, 3, .06f, 2.6f);
            for (int r = 0; r < 3; r++)
            {
                m.Box("Soil", 0, .36f, -1.05f + r * .4f, 2.7f, .08f, .26f);
                for (int k = 0; k < 8; k++) m.Ball(r == 1 ? "LeafAmber" : "LeafOlive", new Vector3(-1.2f + k * .34f, .44f, -1.05f + r * .4f), new Vector3(.12f, .1f + level * .02f, .12f), 6);
            }
            float h = .9f + level * .25f;
            m.Box("GlassPale", 0, .35f + h * .5f, .7f, 2.4f, h, 1);
            m.Hip("GlassPale", new Vector3(0, .35f + h, .7f), 2.4f, 1, .45f, .49f);
            for (int k = 0; k < 5; k++) foreach (int s in new[] { -1, 1 }) m.Box("White", -1.2f + k * .6f, .35f + h * .5f, .7f + s * .5f, .05f, h, .05f);
            m.Box("White", 0, .35f + h, .2f, 2.5f, .05f, .05f);
            m.Box("White", 0, .35f + h, 1.2f, 2.5f, .05f, .05f);
            m.Tube("WoodDark", new Vector3(1.3f, .3f, -1.2f), .03f, .03f, 1.1f, 5);
            m.Box("WoodDark", 1.3f, 1.1f, -1.2f, .7f, .05f, .05f);
            m.Ball("Cream", new Vector3(1.3f, 1.5f, -1.2f), .14f, 8);
        }
    }
}
