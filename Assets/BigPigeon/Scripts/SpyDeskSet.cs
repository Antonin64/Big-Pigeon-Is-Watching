using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigPigeon
{
    // Set construction for the office, in the same primitive style as the city.
    public sealed partial class SpyDesk
    {
        const float Top = .795f;
        const PrimitiveType Round = PrimitiveType.Cylinder, Ball = PrimitiveType.Sphere;

        Transform Place(DeskItem id, Vector3 home, float turn, Vector3 lift, Vector3 anchor, Vector3 focus, Vector3 centre, Vector3 size)
        {
            var t = PigeonWorld.Group(id.ToString(), root, home).transform;
            t.localRotation = Quaternion.Euler(0, turn, 0);
            props.Add(new Prop { id = id, root = t, home = home, lift = lift, anchor = anchor, focus = focus, bounds = new Bounds(root.position + centre, size) });
            return t;
        }

        static Transform Add(string name, Transform parent, Vector3 position, Vector3 scale, string color, PrimitiveType type = PrimitiveType.Cube)
        {
            return PigeonWorld.Part(name, parent, position, scale, color, type).transform;
        }

        Material Own(Material source)
        {
            var copy = new Material(source);
            owned.Add(copy);
            return copy;
        }

        static Light AddLight(Transform parent, Vector3 position, LightType type, string color, float intensity, float range)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = type;
            light.color = PigeonWorld.Hex(color);
            light.intensity = intensity;
            light.range = range;
            return light;
        }

        void BuildRoom()
        {
            Add("Floor", root, new Vector3(0, -.05f, 0), new Vector3(8, .1f, 7), "3A3A30");
            Add("Wall", root, new Vector3(-1.1f, 1.6f, 1.95f), new Vector3(5.6f, 3.4f, .1f), "6E7A63");
            Add("Wall", root, new Vector3(3.6f, 1.6f, 1.95f), new Vector3(1.6f, 3.4f, .1f), "6E7A63");
            Add("Wall lintel", root, new Vector3(2.25f, 2.85f, 1.95f), new Vector3(1.2f, .9f, .1f), "6E7A63");
            Add("Wainscot", root, new Vector3(-1.1f, .55f, 1.89f), new Vector3(5.6f, 1.1f, .05f), "45503F");
            Add("Wainscot rail", root, new Vector3(-1.1f, 1.12f, 1.87f), new Vector3(5.6f, .05f, .07f), "2C342A");
            Add("Left wall", root, new Vector3(-3.6f, 1.6f, 0), new Vector3(.1f, 3.4f, 5), "5A6551");
            Add("Pipe", root, new Vector3(0, 2.72f, 1.78f), new Vector3(.09f, 3.6f, .09f), "7B7A66", Round).localRotation = Quaternion.Euler(0, 0, 90);

            Add("Desk top", root, new Vector3(0, .76f, .12f), new Vector3(3.7f, .07f, 1.75f), "6B4A30");
            Add("Desk edge", root, new Vector3(0, .73f, -.765f), new Vector3(3.72f, .12f, .04f), "4F3522");
            Add("Desk blotter", root, new Vector3(-.12f, .799f, -.36f), new Vector3(1.75f, .012f, .68f), "33473A");
            for (int s = -1; s <= 1; s += 2) Add("Desk drawers", root, new Vector3(s * 1.4f, .36f, .12f), new Vector3(.7f, .74f, 1.6f), "573C27");
            BuildWarMap();

            var cabinet = PigeonWorld.Group("Filing cabinet", root, new Vector3(-2.35f, 0, 1.45f)).transform;
            Add("Body", cabinet, new Vector3(0, .72f, 0), new Vector3(.72f, 1.44f, .7f), "55604F");
            for (int i = 0; i < 4; i++)
            {
                Add("Drawer", cabinet, new Vector3(0, .22f + i * .34f, -.36f), new Vector3(.64f, .3f, .03f), "637059");
                Add("Handle", cabinet, new Vector3(0, .24f + i * .34f, -.39f), new Vector3(.2f, .03f, .04f), "B2B7AE");
            }
            AddLight(root, new Vector3(-1.7f, 2.5f, -.9f), LightType.Point, "9FC2C8", 2.4f, 6).name = "Night fill";
        }

        // Live city overview with the red string of an ongoing investigation.
        void BuildWarMap()
        {
            var board = PigeonWorld.Group("War map", root, new Vector3(1.0f, 1.83f, 1.86f)).transform;
            Add("Frame", board, Vector3.zero, new Vector3(1.22f, 1.06f, .05f), "4F3522");
            var sheet = Add("City map", board, new Vector3(0, 0, -.03f), new Vector3(1.12f, .96f, .01f), "E8D5B2").GetComponent<Renderer>();
            sheet.sharedMaterial = map = Own(sheet.sharedMaterial);
            map.color = PigeonWorld.Hex("F2E3C0");
            // The front face of a cube shows its texture turned by half a turn.
            map.SetTextureScale("_BaseMap", new Vector2(-1, -1));
            map.SetTextureOffset("_BaseMap", Vector2.one);
            AddLight(board, new Vector3(0, .75f, -.5f), LightType.Point, "FFDFAE", .9f, 1.7f).name = "Picture light";
            Vector2[] pins = { new Vector2(-.36f, -.22f), new Vector2(-.12f, .24f), new Vector2(.2f, -.06f), new Vector2(.4f, .3f), new Vector2(.32f, -.34f) };
            for (int i = 0; i < pins.Length; i++)
            {
                Add("Pin", board, new Vector3(pins[i].x, pins[i].y, -.05f), Vector3.one * .04f, i == 2 ? "E9B45F" : "C22F20", Ball);
                if (i == 0) continue;
                Vector2 middle = (pins[i - 1] + pins[i]) / 2, span = pins[i] - pins[i - 1];
                Add("Red string", board, new Vector3(middle.x, middle.y, -.05f), new Vector3(span.magnitude, .008f, .008f), "C22F20")
                    .localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
            }
        }

        void BuildDossier(Font stencil)
        {
            var t = Place(DeskItem.Dossier, new Vector3(-.2f, .81f, -.4f), -7, new Vector3(0, .05f, -.02f),
                new Vector3(-.2f, .84f, -.72f), new Vector3(-.2f, .82f, -.38f), new Vector3(-.2f, .86f, -.38f), new Vector3(.78f, .14f, .56f));
            Add("Folder back", t, new Vector3(0, .006f, 0), new Vector3(.7f, .012f, .5f), "A88E62");
            Add("Folder tab", t, new Vector3(.2f, .006f, .265f), new Vector3(.22f, .012f, .05f), "A88E62");
            for (int i = 0; i < 3; i++)
                Add("Sheet", t, new Vector3(.008f * i, .016f + i * .004f, -.006f * i), new Vector3(.64f, .004f, .45f), i % 2 == 0 ? "F4EEDC" : "DDD3B8")
                    .localRotation = Quaternion.Euler(0, i * 1.6f - 1, 0);
            cover = PigeonWorld.Group("Cover hinge", t, new Vector3(-.35f, .03f, 0)).transform;
            Add("Folder cover", cover, new Vector3(.35f, 0, 0), new Vector3(.7f, .01f, .49f), "BFA67C");
            Add("Label", cover, new Vector3(.2f, .007f, .15f), new Vector3(.24f, .003f, .1f), "F4EEDC");
            Add("Label line", cover, new Vector3(.2f, .0095f, .165f), new Vector3(.18f, .002f, .008f), "4A4438");
            Add("Label line", cover, new Vector3(.17f, .0095f, .14f), new Vector3(.12f, .002f, .008f), "4A4438");
            var words = PigeonWorld.Group("Secret stamp", cover, new Vector3(.4f, .012f, -.06f));
            words.transform.localRotation = Quaternion.Euler(90, -9, 0);
            stampText = words.AddComponent<TextMesh>();
            stampText.fontSize = 90;
            stampText.characterSize = .0085f;
            stampText.anchor = TextAnchor.MiddleCenter;
            stampText.color = PigeonWorld.Hex("A3261A");
            stampText.font = stencil;
            words.GetComponent<Renderer>().sharedMaterial = stencil.material;
        }

        void BuildMonitor()
        {
            var t = Place(DeskItem.Monitor, new Vector3(-.12f, Top, .5f), 0, new Vector3(0, 0, -.03f),
                new Vector3(-.12f, .9f, .12f), new Vector3(-.13f, 1.24f, .2f), new Vector3(-.12f, 1.2f, .5f), new Vector3(1.04f, .82f, .62f));
            Add("Foot", t, new Vector3(0, .03f, 0), new Vector3(.8f, .06f, .5f), "2A3129");
            Add("Case", t, new Vector3(0, .42f, .02f), new Vector3(1.02f, .74f, .52f), "59644F");
            Add("Tube back", t, new Vector3(0, .42f, .34f), new Vector3(.7f, .52f, .2f), "434D3D");
            Add("Bezel", t, new Vector3(-.09f, .43f, -.25f), new Vector3(.78f, .64f, .05f), "1D221B");
            var glass = Add("Screen", t, new Vector3(-.09f, .43f, -.278f), new Vector3(.7f, .56f, 1), "101D28", PrimitiveType.Quad).GetComponent<Renderer>();
            glass.sharedMaterial = screen = Own(Resources.Load<Material>("SpyDesk/Screen"));
            for (int i = 0; i < 2; i++)
            {
                Add("Tuner", t, new Vector3(.405f, .66f - i * .16f, -.255f), new Vector3(.1f, .025f, .1f), "C9C2A6", Round).localRotation = Quaternion.Euler(90, 0, 0);
                Add("Tuner mark", t, new Vector3(.405f, .69f - i * .16f, -.285f), new Vector3(.012f, .04f, .01f), "1D221B");
            }
            for (int i = 0; i < 5; i++) Add("Grille", t, new Vector3(.405f, .36f - i * .035f, -.245f), new Vector3(.13f, .012f, .02f), "1D221B");
            for (int s = -1; s <= 1; s += 2)
                Add("Antenna", t, new Vector3(.3f + s * .1f, .96f, .16f), new Vector3(.012f, .22f, .012f), "B2B7AE", Round).localRotation = Quaternion.Euler(0, 0, -s * 24);
            tube = AddLight(t, new Vector3(-.09f, .45f, -.62f), LightType.Point, "8EEA9B", .5f, 1.5f);
            BuildPigeon(t);
        }

        static readonly Vector3 PigeonHome = new Vector3(-.2f, .752f, .02f);

        void BuildPigeon(Transform perch)
        {
            pigeon = PigeonWorld.Bird(perch, "Big Pigeon").transform;
            pigeon.localPosition = PigeonHome;
            pigeon.localScale = Vector3.one * .46f;
            pigeon.localRotation = Quaternion.Euler(0, 180, 0);
            PigeonWorld.FitLenses(pigeon);
            head = PigeonWorld.Group("Head pivot", pigeon, new Vector3(0, .83f, .2f)).transform;
            var moving = new List<Transform>();
            foreach (Transform part in pigeon) if (part.name is "Head" or "Beak" or "Cere" or "Eye" or "Pupil" or "Optics") moving.Add(part);
            foreach (var part in moving) part.SetParent(head, true);
            // This one is undercover.
            Add("Hat brim", head, new Vector3(0, .2f, .04f), new Vector3(.5f, .018f, .5f), "3C3A31", Round);
            Add("Hat crown", head, new Vector3(0, .28f, .03f), new Vector3(.32f, .08f, .34f), "4A473B", Round);
            Add("Hat band", head, new Vector3(0, .225f, .03f), new Vector3(.33f, .022f, .35f), "8E2B1F", Round);
        }

        void BuildManual()
        {
            var t = Place(DeskItem.Manual, new Vector3(.62f, .8f, -.4f), 13, new Vector3(0, .05f, -.02f),
                new Vector3(.66f, .84f, -.7f), new Vector3(.62f, .84f, -.38f), new Vector3(.62f, .86f, -.38f), new Vector3(.5f, .14f, .58f));
            Add("Pages", t, new Vector3(0, .032f, 0), new Vector3(.36f, .05f, .47f), "EDE4CB");
            Add("Back cover", t, new Vector3(0, .004f, 0), new Vector3(.39f, .008f, .5f), "7B2A20");
            Add("Front cover", t, new Vector3(0, .062f, 0), new Vector3(.39f, .01f, .5f), "8E3325");
            Add("Spine", t, new Vector3(-.195f, .033f, 0), new Vector3(.012f, .066f, .5f), "6B231A");
            Add("Cover plate", t, new Vector3(.01f, .069f, .1f), new Vector3(.26f, .004f, .13f), "E5D3A2");
            Add("Plate line", t, new Vector3(.01f, .072f, .12f), new Vector3(.19f, .002f, .012f), "3B2A1C");
            Add("Plate line", t, new Vector3(.01f, .072f, .085f), new Vector3(.12f, .002f, .01f), "3B2A1C");
            Add("Emblem", t, new Vector3(.01f, .069f, -.1f), new Vector3(.13f, .003f, .13f), "E5D3A2", Round);
            Add("Emblem eye", t, new Vector3(.01f, .072f, -.1f), new Vector3(.06f, .003f, .06f), "8E3325", Round);
        }

        void BuildRecorder()
        {
            var t = Place(DeskItem.Recorder, new Vector3(-1.25f, Top, .3f), -12, new Vector3(0, 0, -.04f),
                new Vector3(-1.22f, .87f, -.04f), new Vector3(-1.22f, 1.12f, .15f), new Vector3(-1.25f, 1.12f, .3f), new Vector3(.86f, .7f, .42f));
            Add("Case", t, new Vector3(0, .32f, 0), new Vector3(.84f, .64f, .26f), "4A3A2B");
            Add("Deck", t, new Vector3(0, .33f, -.135f), new Vector3(.78f, .58f, .02f), "B7B49C");
            Add("Control strip", t, new Vector3(0, .1f, -.15f), new Vector3(.74f, .1f, .02f), "2A3129");
            for (int s = -1; s <= 1; s += 2)
            {
                // After the quarter turn, local -Y faces the camera.
                var reel = PigeonWorld.Group("Reel", t, new Vector3(s * .195f, .415f, -.165f)).transform;
                reel.localRotation = Quaternion.Euler(90, 0, 0);
                Add("Tape", reel, Vector3.zero, new Vector3(s < 0 ? .3f : .24f, .011f, s < 0 ? .3f : .24f), "3A2419", Round);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120;
                    var spoke = Add("Flange spoke", reel, Quaternion.Euler(0, a, 0) * new Vector3(0, -.014f, .085f), new Vector3(.075f, .004f, .17f), "D8D5C4");
                    spoke.localRotation = Quaternion.Euler(0, a, 0);
                }
                Add("Rim", reel, new Vector3(0, .004f, 0), new Vector3(.35f, .004f, .35f), "D8D5C4", Round);
                Add("Hub", reel, new Vector3(0, -.016f, 0), new Vector3(.09f, .008f, .09f), "8E2B1F", Round);
                Add("Hub key", reel, new Vector3(0, -.026f, 0), new Vector3(.055f, .006f, .012f), "EDE4CB");
                reels.Add(reel);
            }
            Add("Head cover", t, new Vector3(0, .24f, -.155f), new Vector3(.16f, .07f, .03f), "2A3129");
            for (int i = 0; i < 4; i++) Add("Key", t, new Vector3(-.3f + i * .085f, .1f, -.165f), new Vector3(.07f, .055f, .025f), i < 3 ? "C9C2A6" : "C22F20");
            Add("Level window", t, new Vector3(.22f, .1f, -.162f), new Vector3(.22f, .065f, .01f), "E9D9A0");
            Add("Level needle", t, new Vector3(.25f, .1f, -.17f), new Vector3(.006f, .055f, .004f), "8E2B1F").localRotation = Quaternion.Euler(0, 0, -24);
        }

        void BuildDoor()
        {
            // A lit corridor behind the door, so it has somewhere to lead when it swings.
            Add("Corridor", root, new Vector3(2.25f, 1.2f, 3.2f), new Vector3(2.2f, 2.5f, .1f), "C9B98A");
            var t = Place(DeskItem.Door, new Vector3(1.7f, 0, 1.9f), 0, Vector3.zero,
                new Vector3(2.2f, 1.55f, 1.8f), new Vector3(2.2f, 1.45f, 1.9f), new Vector3(2.25f, 1.2f, 1.9f), new Vector3(1.1f, 2.45f, .25f));
            door = PigeonWorld.Group("Door hinge", t, Vector3.zero).transform;
            Add("Door", door, new Vector3(.55f, 1.19f, .02f), new Vector3(1.08f, 2.38f, .06f), "4B5A50");
            Add("Door panel", door, new Vector3(.55f, 1.65f, -.02f), new Vector3(.8f, .95f, .03f), "566659");
            Add("Door panel", door, new Vector3(.55f, .6f, -.02f), new Vector3(.8f, .75f, .03f), "566659");
            Add("Peephole", door, new Vector3(.55f, 1.82f, -.045f), new Vector3(.07f, .012f, .07f), "D9BC6C", Round).localRotation = Quaternion.Euler(90, 0, 0);
            Add("Handle", door, new Vector3(.96f, 1.1f, -.06f), Vector3.one * .07f, "D9BC6C", Ball);
            foreach (float x in new[] { -.04f, 1.14f }) Add("Door frame", t, new Vector3(x, 1.2f, -.02f), new Vector3(.09f, 2.45f, .16f), "2C342A");
            Add("Door frame", t, new Vector3(.55f, 2.43f, -.02f), new Vector3(1.27f, .09f, .16f), "2C342A");
            spill = AddLight(root, new Vector3(2.25f, 1.7f, 2.6f), LightType.Point, "FFD58C", 0, 3.5f);
        }

        void BuildPhone()
        {
            var t = Place(DeskItem.Phone, new Vector3(1.22f, Top, -.16f), 18, Vector3.zero,
                new Vector3(1.25f, .83f, -.44f), new Vector3(1.22f, .95f, -.16f), new Vector3(1.22f, .94f, -.16f), new Vector3(.52f, .34f, .42f));
            Add("Base", t, new Vector3(0, .045f, 0), new Vector3(.36f, .09f, .32f), "B5301D");
            Add("Body", t, new Vector3(0, .12f, .03f), new Vector3(.28f, .08f, .22f), "C22F20");
            var dial = PigeonWorld.Group("Dial", t, new Vector3(0, .105f, -.12f)).transform;
            dial.localRotation = Quaternion.Euler(-38, 0, 0);
            Add("Dial plate", dial, Vector3.zero, new Vector3(.19f, .012f, .19f), "EDE4CB", Round);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 6 + .4f;
                Add("Finger hole", dial, new Vector3(Mathf.Cos(a) * .07f, .012f, Mathf.Sin(a) * .07f), new Vector3(.028f, .003f, .028f), "2A3129", Round);
            }
            Add("Dial centre", dial, new Vector3(0, .013f, 0), new Vector3(.07f, .004f, .07f), "B5301D", Round);
            for (int s = -1; s <= 1; s += 2) Add("Cradle", t, new Vector3(s * .1f, .17f, .04f), new Vector3(.03f, .05f, .12f), "2A3129");
            receiver = PigeonWorld.Group("Receiver", t, new Vector3(0, .205f, 0)).transform;
            Add("Grip", receiver, new Vector3(0, .03f, .04f), new Vector3(.36f, .04f, .06f), "C22F20");
            for (int s = -1; s <= 1; s += 2) Add("Ear", receiver, new Vector3(s * .18f, .005f, .04f), new Vector3(.11f, .035f, .11f), "B5301D", Round);
        }

        void BuildLamp()
        {
            var t = Place(DeskItem.Lamp, new Vector3(.82f, Top, .52f), 0, Vector3.zero,
                new Vector3(.8f, 1.14f, .4f), new Vector3(.76f, 1.4f, .4f), new Vector3(.74f, 1.22f, .42f), new Vector3(.46f, .86f, .5f));
            Add("Base", t, new Vector3(.06f, .02f, .05f), new Vector3(.24f, .02f, .24f), "2A3129", Round);
            Add("Stem", t, new Vector3(.06f, .3f, .05f), new Vector3(.025f, .29f, .025f), "D9BC6C", Round);
            Add("Arm", t, new Vector3(-.03f, .64f, -.04f), new Vector3(.022f, .14f, .022f), "D9BC6C", Round)
                .localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-.18f, .13f, -.18f));
            var shade = PigeonWorld.Group("Shade", t, new Vector3(-.12f, .7f, -.13f)).transform;
            shade.localRotation = Quaternion.FromToRotation(Vector3.down, new Vector3(-.5f, -1, -.35f));
            Add("Shade top", shade, new Vector3(0, .05f, 0), new Vector3(.15f, .04f, .15f), "25523F", Round);
            Add("Shade rim", shade, Vector3.zero, new Vector3(.27f, .03f, .27f), "2D6049", Round);
            var glass = Add("Bulb", shade, new Vector3(0, -.032f, 0), new Vector3(.2f, .006f, .2f), "FFE2A0", Round).GetComponent<Renderer>();
            glass.sharedMaterial = bulb = Own(Resources.Load<Material>("SpyDesk/Screen"));
            // The bulb would sit inside the shade; the shade therefore casts no shadow.
            foreach (var part in t.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
            lamp = AddLight(t, new Vector3(-.1f, .95f, -.2f), LightType.Spot, "FFDDB0", LampPower, 5);
            lamp.transform.localRotation = Quaternion.LookRotation(new Vector3(-.52f, -1, -.38f));
            lamp.spotAngle = 118;
            lamp.innerSpotAngle = 46;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = .85f;
        }

        void BuildClutter()
        {
            var mug = PigeonWorld.Group("Mug", root, new Vector3(-.78f, Top, -.3f)).transform;
            Add("Mug", mug, new Vector3(0, .065f, 0), new Vector3(.12f, .065f, .12f), "EDE4CB", Round);
            Add("Coffee", mug, new Vector3(0, .129f, 0), new Vector3(.1f, .003f, .1f), "3A2419", Round);
            Add("Mug handle", mug, new Vector3(-.075f, .07f, 0), new Vector3(.05f, .07f, .02f), "EDE4CB");
            var fries = PigeonWorld.Group("Evidence: fries", root, new Vector3(-1.32f, Top, -.34f)).transform;
            fries.localRotation = Quaternion.Euler(0, 24, 0);
            Add("Cone", fries, new Vector3(0, .07f, 0), new Vector3(.15f, .14f, .09f), "C22F20");
            for (int i = 0; i < 9; i++)
                Add("Fry", fries, new Vector3(-.055f + i % 5 * .027f, .16f + i % 3 * .015f, -.02f + i / 5 * .035f), new Vector3(.018f, .12f, .018f), "EFC75D")
                    .localRotation = Quaternion.Euler(i * 5 - 18, 0, 12 - i * 3);
            for (int i = 0; i < 9; i++)
                Add("Crumb", root, new Vector3(-1.05f + i * .043f, .803f, -.52f + Mathf.Sin(i * 2.3f) * .06f), Vector3.one * (.012f + i % 3 * .005f), "D9BC6C");
            Add("Pencil", root, new Vector3(.3f, .812f, -.55f), new Vector3(.014f, .15f, .014f), "D9BC6C", Round).localRotation = Quaternion.Euler(90, 62, 0);
            string[] shots = { "6A8A7A", "B98168", "8DA49C" };
            for (int i = 0; i < 3; i++)
            {
                var print = PigeonWorld.Group("Surveillance print", root, new Vector3(-.78f + i * .1f, .802f + i * .004f, -.6f + i * .03f)).transform;
                print.localRotation = Quaternion.Euler(0, -24 + i * 21, 0);
                Add("Print", print, Vector3.zero, new Vector3(.15f, .003f, .17f), "F4EEDC");
                Add("Image", print, new Vector3(0, .0025f, .012f), new Vector3(.125f, .002f, .115f), shots[i]);
            }
        }
    }
}
