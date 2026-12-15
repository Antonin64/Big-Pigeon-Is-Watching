using UnityEngine;
using UnityEngine.InputSystem;

namespace BigPigeon
{
    // Main menu: every entry is an object on the director's desk.
    public partial class BunkerTerminal
    {
        static readonly DeskItem[] deskOrder = { DeskItem.Recorder, DeskItem.Monitor, DeskItem.Dossier, DeskItem.Manual, DeskItem.Lamp, DeskItem.Phone, DeskItem.Door };
        SpyDesk desk;
        DeskItem deskFocus = DeskItem.None, tagHover = DeskItem.None, heard = DeskItem.None;
        Vector2 lastPointer;
        bool deskEntered, hasSave;
        float menuOpened, noteStart = -100;
        int calls = -1;
        string note = "";

        bool ModalOpen => G.optionsOpen || G.help || G.opsOpen || !string.IsNullOrEmpty(pending);
        bool DeskReady => desk != null && G.mainMenu && !ModalOpen && desk.Dive == DeskItem.None;

        void Update()
        {
            if (G == null || G.birds.Count == 0 || grain == null) return;
            if (!G.mainMenu)
            {
                if (desk != null) desk.Show(false);
                deskEntered = false;
                menuOpened = Time.unscaledTime;
                return;
            }
            if (desk == null) desk = new SpyDesk(G.dynamicRoot, snow, stencilFont);
            desk.Show(true);
            hasSave = G.HasSave;

            var mouse = Mouse.current;
            Vector2 pointer = mouse == null ? new Vector2(Screen.width, Screen.height) / 2 : mouse.position.ReadValue();
            if ((pointer - lastPointer).sqrMagnitude > 1)
            {
                lastPointer = pointer;
                deskFocus = tagHover != DeskItem.None ? tagHover : desk.Pick(new Vector2(pointer.x / Screen.width, pointer.y / Screen.height));
            }
            DeskKeys();
            desk.Hovered = DeskReady ? deskFocus : DeskItem.None;
            if (desk.Hovered != heard)
            {
                heard = desk.Hovered;
                if (heard != DeskItem.None && Time.unscaledTime - menuOpened > .5f) PigeonSound.DeskHover();
            }

            // Four seconds per agent, like a security monitor.
            var shown = G.birds[Mathf.FloorToInt(Time.unscaledTime / 4) % G.birds.Count];
            desk.Tick(Time.unscaledDeltaTime, new Vector2(pointer.x / Screen.width, pointer.y / Screen.height),
                hasSave ? shown.feed : null, G.city.mapView, L.T("stamp.secret"), title);

            if (desk.Dive == DeskItem.None || desk.DiveProgress < 1) return;
            if (!deskEntered) { deskEntered = true; Enter(desk.Dive); }
            else if (!ModalOpen) { desk.Dive = DeskItem.None; deskEntered = false; }
        }

        void DeskKeys()
        {
            var keys = Keyboard.current;
            if (keys == null || !DeskReady) return;
            int move = keys.rightArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame ? 1
                : keys.leftArrowKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame ? -1 : 0;
            if (move != 0)
            {
                int index = System.Array.IndexOf(deskOrder, deskFocus);
                deskFocus = index < 0 ? MainEntry : deskOrder[(index + move + deskOrder.Length) % deskOrder.Length];
            }
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                Choose(deskFocus == DeskItem.None ? MainEntry : deskFocus);
        }

        DeskItem MainEntry => hasSave ? DeskItem.Monitor : DeskItem.Dossier;

        void Choose(DeskItem item)
        {
            if (item == DeskItem.None || !DeskReady) return;
            deskFocus = item;
            if (item == DeskItem.Lamp) { desk.LampOn = !desk.LampOn; PigeonSound.Desk(item, desk.LampOn); return; }
            if (item == DeskItem.Phone)
            {
                calls = (calls + 1) % 4;
                desk.Ring();
                PigeonSound.Desk(item);
                Note(L.T("desk.call." + calls));
                return;
            }
            if (item == DeskItem.Monitor && !hasSave) { PigeonSound.Mistake(); Note(L.T("desk.nosave")); return; }
            PigeonSound.Desk(item);
            desk.Dive = item;
        }

        void Enter(DeskItem item)
        {
            if (item == DeskItem.Dossier) NewGame();
            else if (item == DeskItem.Monitor) G.ContinueCampaign();
            else if (item == DeskItem.Manual) { guidePage = 0; G.help = true; }
            else if (item == DeskItem.Recorder) G.OpenOptions();
            else if (item == DeskItem.Door) G.Quit();
        }

        void Note(string words) { note = words; noteStart = Time.unscaledTime; }

        void MainMenu()
        {
            if (desk == null || desk.View == null) return;
            var fitted = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (Painting) GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), desk.View, ScaleMode.StretchToFill, false);
            Tint(new Rect(0, 0, Screen.width, Screen.height), vignette, new Color(1, 1, 1, .8f));
            GUI.matrix = fitted;

            GUI.enabled = GUI.enabled && desk.Dive == DeskItem.None;
            float left = CanvasBounds.xMin + 62, right = CanvasBounds.xMax - 62;
            float away = 1 - desk.DiveProgress;
            if (away > .02f)
            {
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, away);
                Text(left, 48, 640, 110, "BIG PIGEON", 92, cream, false, stencilFont);
                Box(new Rect(left + 3, 157, 92, 40), new Color(enamel.r, enamel.g, enamel.b, away));
                Seal(left + 31, 159, 36);
                Text(left + 108, 151, 500, 54, "IS WATCHING", 43, PigeonWorld.Hex("F0563B"), false, stencilFont);
                Text(left + 4, 211, 560, 30, L.T("agency"), 18, PigeonWorld.Hex("D8D3B8"), false, mono);
                GUI.color = old;
            }

            if (desk.Dive == DeskItem.None)
            {
                DeskNote(left);
                if (Painting) tagHover = DeskItem.None;
                var save = hasSave ? G.ReadSave() : null;
                Tag(DeskItem.Door, L.T("quit"), L.T("help.quit"));
                Tag(DeskItem.Lamp, L.T("desk.lamp"), L.T("desk.lamp.help"), true);
                Tag(DeskItem.Phone, L.T("desk.phone"), L.T("desk.phone.help"), true);
                Tag(DeskItem.Recorder, L.T("options"), L.T("help.options"));
                Tag(DeskItem.Monitor, L.T("continue"), save == null ? L.T("desk.nosave") : L.T("help.continue") + "\n\n" + L.F("saved", save.day, save.funds));
                Tag(DeskItem.Manual, L.T("guide"), L.T("help.guide"));
                Tag(DeskItem.Dossier, L.T("new"), L.T("help.new"));
                Text(left, 944, 620, 28, L.T("desk.hint"), 17, PigeonWorld.Hex("D8D3B8"), false, mono);
                Languages(new Rect(right - 400, 930, 400, 42));
                // Anything the buttons left over is a click on the desk itself.
                var e = Event.current;
                if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0)
                {
                    var pixel = GUI.matrix.MultiplyPoint3x4(e.mousePosition);
                    var viewport = new Vector2(pixel.x / Screen.width, 1 - pixel.y / Screen.height);
                    var picked = desk.Pick(viewport);
                    if (picked == DeskItem.None && desk.PickPigeon(viewport)) { desk.Ruffle(); PigeonSound.Poke(); }
                    else Choose(picked);
                }
            }
            MenuFade();
        }

        void MenuFade()
        {
            bool leaves = desk.Dive == DeskItem.Monitor || desk.Dive == DeskItem.Door || desk.Dive == DeskItem.Dossier && !hasSave;
            float leaving = leaves ? Mathf.InverseLerp(.45f, 1, desk.DiveProgress) : 0;
            float arriving = PigeonOptions.Current.reduceMotion ? 0 : 1 - Mathf.Clamp01((Time.unscaledTime - menuOpened) / .7f);
            float dark = Mathf.Max(leaving, arriving);
            if (dark > 0) Box(CanvasBounds, new Color(0, 0, 0, dark));
        }

        // Teletype answer from the phone or the dead monitor.
        void DeskNote(float left)
        {
            float age = Time.unscaledTime - noteStart;
            if (age > 8 || note.Length == 0) return;
            var strip = new Rect(left, 262, 520, 92);
            var previous = Use(Sheet);
            PaperSheet(strip);
            int typed = PigeonOptions.Current.reduceMotion ? note.Length : Mathf.Min(note.Length, Mathf.FloorToInt(age * 48));
            Text(strip.x + 20, strip.y + 14, strip.width - 40, 66, note.Substring(0, typed), 19, ink, false, mono);
            Use(previous);
        }

        // Embossed label tape stuck next to each object.
        void Tag(DeskItem item, string words, string help, bool minor = false)
        {
            Vector2 view = desk.Anchor(item);
            Vector2 p = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(view.x * Screen.width, (1 - view.y) * Screen.height));
            bool active = deskFocus == item, main = item == MainEntry, dead = item == DeskItem.Monitor && !hasSave;
            words = words.ToUpperInvariant();
            int size = minor ? 16 : main ? 22 : 19;
            label.font = sans; label.fontSize = size; label.fontStyle = FontStyle.Bold; label.wordWrap = false;
            float width = label.CalcSize(new GUIContent(words)).x + (main ? 62 : 34), height = minor ? 31 : main ? 46 : 38;
            label.wordWrap = true;
            var r = new Rect(Mathf.Clamp(p.x - width / 2, CanvasBounds.xMin + 12, CanvasBounds.xMax - width - 12), Mathf.Clamp(p.y, 12, 880), width, height);
            Cast(r, 9, .7f);
            Round(r, active && !dead ? cream : main ? enamel : PigeonWorld.Hex("191B17"), 3);
            Box(new Rect(r.x + 3, r.y + 1, r.width - 6, 1), new Color(1, 1, 1, .22f));
            Color letters = dead ? PigeonWorld.Hex("9A9C8C") : active ? PigeonWorld.Hex("191B17") : cream;
            if (main) Bulb(r.x + 16, r.center.y - 6, 12, PigeonWorld.Hex("FFC24A"), Blink(.9f));
            Text(r.x + (main ? 38 : 8), r.y, r.width - (main ? 46 : 16), r.height, words, size, letters, true, null, TextAnchor.MiddleCenter);
            if (Painting && GUI.enabled && r.Contains(Event.current.mousePosition)) tagHover = item;
            if (Hotspot(r, words, help, true, true)) Choose(item);
            else if (active && GUI.enabled && !r.Contains(Event.current.mousePosition)) RegisterObjectHelp(help);
        }

#if UNITY_EDITOR
        // Lets the editor show private view states when reviewing the interface.
        public void Preview(DeskItem item, bool press = false) { deskFocus = item; if (press) Choose(item); }
        public void Preview(string dialog, bool tuning = false, int operations = 0, int city = 0)
        {
            pending = dialog;
            advanced = tuning;
            operationTab = operations;
            cityMode = city;
        }
#endif

        // Pointing at the object itself explains it as well as pointing at its label.
        void RegisterObjectHelp(string help)
        {
            var pixel = GUI.matrix.MultiplyPoint3x4(Event.current.mousePosition);
            if (desk.Pick(new Vector2(pixel.x / Screen.width, 1 - pixel.y / Screen.height)) != deskFocus) return;
            hoverText = help;
            hoverPoint = Event.current.mousePosition;
        }
    }
}
