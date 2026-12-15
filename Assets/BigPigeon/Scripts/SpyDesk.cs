using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigPigeon
{
    public enum DeskItem { None = -1, Dossier, Monitor, Manual, Recorder, Door, Phone, Lamp }

    // The director's office: a small set far below the city, filmed by its own camera for the main menu.
    public sealed partial class SpyDesk
    {
        sealed class Prop
        {
            public DeskItem id;
            public Transform root;
            public Vector3 home, lift, anchor, focus;
            public Bounds bounds;
            public float glow;
        }

        const float LampPower = 7.5f;
        static readonly Vector3 Origin = new Vector3(0, -200, 0);
        static readonly Vector3 Seat = Origin + new Vector3(0, 1.98f, -2.62f), Look = Origin + new Vector3(0, 1.17f, .7f);
        static readonly Color Night = PigeonWorld.Hex("3A4544");

        public readonly Camera camera;
        public RenderTexture View { get; private set; }
        public DeskItem Hovered = DeskItem.None, Dive = DeskItem.None;
        public float DiveProgress { get; private set; }
        public bool LampOn = true;

        readonly Transform root;
        readonly List<Prop> props = new List<Prop>();
        readonly List<Material> owned = new List<Material>();
        readonly List<Transform> reels = new List<Transform>();
        readonly Texture2D snow;
        Transform cover, receiver, door, pigeon, head;
        Material screen, map, bulb;
        TextMesh stampText;
        Light lamp, spill, tube, sun;
        DeskItem lastDive = DeskItem.None;
        Vector2 sway;
        float ringing, ruffle;
        Color cityAmbient;
        bool cityFog, citySun;
        AmbientMode cityMode;

        public SpyDesk(Transform parent, Texture2D snowTexture, Font stencil)
        {
            snow = snowTexture;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) sun = light;
            root = PigeonWorld.Group("BP | DIRECTOR'S DESK", parent, Origin).transform;
            BuildRoom();
            BuildDossier(stencil);
            BuildMonitor();
            BuildManual();
            BuildRecorder();
            BuildDoor();
            BuildPhone();
            BuildLamp();
            BuildClutter();

            camera = new GameObject("DESK CAMERA").AddComponent<Camera>();
            camera.transform.SetParent(root);
            camera.transform.SetPositionAndRotation(Seat, Quaternion.LookRotation(Look - Seat));
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 12;
            camera.depth = -60;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            RenderPipelineManager.beginCameraRendering += Before;
            RenderPipelineManager.endCameraRendering += After;
        }

        // The office has its own light: no sun, no city fog.
        void Before(ScriptableRenderContext context, Camera current)
        {
            if (current != camera) return;
            cityMode = RenderSettings.ambientMode;
            cityAmbient = RenderSettings.ambientLight;
            cityFog = RenderSettings.fog;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Night;
            RenderSettings.fog = false;
            if (sun != null) { citySun = sun.enabled; sun.enabled = false; }
        }

        void After(ScriptableRenderContext context, Camera current)
        {
            if (current != camera) return;
            RenderSettings.ambientMode = cityMode;
            RenderSettings.ambientLight = cityAmbient;
            RenderSettings.fog = cityFog;
            if (sun != null) sun.enabled = citySun;
        }

        public void Show(bool visible)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) { Dive = Hovered = DeskItem.None; DiveProgress = 0; }
        }

        void FitView()
        {
            float scale = Mathf.Min(1, 1440f / Mathf.Max(1, Screen.height));
            int width = Mathf.Max(16, Mathf.RoundToInt(Screen.width * scale));
            int height = Mathf.Max(16, Mathf.RoundToInt(Screen.height * scale));
            if (View != null && View.width == width && View.height == height) return;
            ReleaseView();
            View = new RenderTexture(width, height, 24) { name = "Director's desk", antiAliasing = 4 };
            View.Create();
            camera.targetTexture = View;
            camera.aspect = width / (float)height;
            // Narrow windows still need the whole desk in frame.
            float half = Mathf.Tan(21 * Mathf.Deg2Rad) * Mathf.Max(1, 1.7f / camera.aspect);
            camera.fieldOfView = Mathf.Min(70, 2 * Mathf.Rad2Deg * Mathf.Atan(half));
        }

        void ReleaseView()
        {
            if (View == null) return;
            camera.targetTexture = null;
            View.Release();
            Object.Destroy(View);
            View = null;
        }

        public DeskItem Pick(Vector2 viewport)
        {
            if (viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) return DeskItem.None;
            Ray ray = camera.ViewportPointToRay(viewport);
            float best = float.MaxValue;
            var found = DeskItem.None;
            foreach (var prop in props)
                if (prop.bounds.IntersectRay(ray, out float distance) && distance < best) { best = distance; found = prop.id; }
            return found;
        }

        public Vector2 Anchor(DeskItem id) => camera.WorldToViewportPoint(root.position + Find(id).anchor);
        public void Ring() { ringing = 1.1f; }
        public void Ruffle() { ruffle = .6f; }

        public bool PickPigeon(Vector2 viewport)
        {
            Ray ray = camera.ViewportPointToRay(viewport);
            foreach (var part in pigeon.GetComponentsInChildren<Renderer>())
                if (part.bounds.IntersectRay(ray)) return true;
            return false;
        }
        Prop Find(DeskItem id) => props.Find(p => p.id == id);
        float Glow(DeskItem id) => Find(id).glow;

        public void Tick(float dt, Vector2 pointer, Texture feed, Texture cityMap, string secret, Font font)
        {
            FitView();
            bool calm = PigeonOptions.Current.reduceMotion;
            pointer = new Vector2(Mathf.Clamp01(pointer.x), Mathf.Clamp01(pointer.y));
            MoveCamera(dt, pointer, calm);
            MoveProps(dt, calm);
            ShowPictures(feed, cityMap, calm);
            if (stampText.text != secret || stampText.font != font)
            {
                stampText.font = font;
                stampText.GetComponent<Renderer>().sharedMaterial = font.material;
                stampText.text = secret;
            }
            Watch(dt, pointer, calm);
        }

        void MoveCamera(float dt, Vector2 pointer, bool calm)
        {
            sway = Vector2.Lerp(sway, calm ? Vector2.zero : pointer - Vector2.one * .5f, 1 - Mathf.Exp(-dt * 4));
            if (Dive != DeskItem.None) lastDive = Dive;
            DiveProgress = Mathf.MoveTowards(DiveProgress, Dive == DeskItem.None ? 0 : 1, calm ? 1 : dt / .55f);
            Vector3 position = Seat + new Vector3(sway.x * .34f, sway.y * .16f, 0);
            Vector3 look = Look + new Vector3(sway.x * .12f, sway.y * .06f, 0);
            if (DiveProgress > 0 && lastDive != DeskItem.None && !calm)
            {
                Vector3 target = root.position + Find(lastDive).focus;
                float t = Mathf.SmoothStep(0, 1, DiveProgress);
                position = Vector3.Lerp(position, Vector3.Lerp(target, Seat, .42f) + Vector3.up * .1f, t);
                look = Vector3.Lerp(look, target, t);
            }
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(look - position));
        }

        void MoveProps(float dt, bool calm)
        {
            float ease = calm ? 1 : 1 - Mathf.Exp(-dt * 11);
            foreach (var prop in props)
            {
                prop.glow = Mathf.Lerp(prop.glow, prop.id == Hovered || prop.id == Dive ? 1 : 0, ease);
                prop.root.localPosition = prop.home + prop.lift * prop.glow;
            }
            cover.localRotation = Quaternion.Euler(0, 0, Glow(DeskItem.Dossier) * 22);
            door.localRotation = Quaternion.Euler(0, Glow(DeskItem.Door) * 38, 0);
            spill.intensity = Glow(DeskItem.Door) * 5;
            if (!calm) foreach (var reel in reels) reel.Rotate(0, dt * (45 + Glow(DeskItem.Recorder) * 260), 0, Space.Self);

            ringing = Mathf.Max(0, ringing - dt);
            float call = Glow(DeskItem.Phone), time = Time.unscaledTime;
            receiver.localPosition = new Vector3(0, .205f + call * .05f, 0);
            receiver.localRotation = Quaternion.Euler(0, 0, calm ? 0 : call * -7 + Mathf.Sin(time * 70) * 5 * ringing);

            lamp.intensity = Mathf.Lerp(lamp.intensity, LampOn ? LampPower + Glow(DeskItem.Lamp) * 2 : 0, calm ? 1 : 1 - Mathf.Exp(-dt * 18));
            bulb.SetColor("_BaseColor", Color.Lerp(PigeonWorld.Hex("3A382E"), PigeonWorld.Hex("FFE2A0"), lamp.intensity / LampPower));
            tube.intensity = .5f + Glow(DeskItem.Monitor) * .6f + (calm ? 0 : Mathf.PerlinNoise(time * 7, 2) * .2f);
        }

        void ShowPictures(Texture feed, Texture cityMap, bool calm)
        {
            float jump = calm || feed != null ? 0 : Mathf.Floor(Time.unscaledTime * 14) * .37f;
            screen.SetTexture("_BaseMap", feed != null ? feed : snow);
            screen.SetTextureOffset("_BaseMap", new Vector2(jump, jump * 1.7f));
            screen.SetColor("_BaseColor", PigeonWorld.Hex(feed != null ? "A9F2B0" : "8FB996"));
            map.SetTexture("_BaseMap", cityMap);
        }

        // Big pigeon is watching: the head follows the pointer, in small pigeon jerks.
        void Watch(float dt, Vector2 pointer, bool calm)
        {
            Vector3 towards = pigeon.InverseTransformDirection(camera.ViewportPointToRay(pointer).GetPoint(1.7f) - head.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg, -80, 80);
            float pitch = Mathf.Clamp(-Mathf.Atan2(towards.y, new Vector2(towards.x, towards.z).magnitude) * Mathf.Rad2Deg, -30, 40);
            var wanted = Quaternion.Euler(Mathf.Round(pitch / 7) * 7, Mathf.Round(yaw / 9) * 9, 0);
            head.localRotation = Quaternion.Slerp(head.localRotation, wanted, calm ? 1 : 1 - Mathf.Exp(-dt * 20));
            // Poked: an offended little hop and a head shake.
            ruffle = Mathf.Max(0, ruffle - dt);
            float shake = calm ? 0 : ruffle / .6f;
            pigeon.localPosition = PigeonHome + Vector3.up * Mathf.Abs(Mathf.Sin(shake * Mathf.PI * 2)) * .03f * shake;
            if (shake > 0) head.localRotation *= Quaternion.Euler(0, Mathf.Sin(Time.unscaledTime * 55) * 18 * shake, 0);
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            RenderPipelineManager.endCameraRendering -= After;
            if (camera != null) ReleaseView();
            foreach (var material in owned) if (material != null) Object.Destroy(material);
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
