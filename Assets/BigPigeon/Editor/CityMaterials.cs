#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigPigeon
{
    /// Writes the materials used by CitySet into Resources/City, and the sky.
    /// Run "Big Pigeon/Rebuild city materials" after changing a texture or a colour here.
    public static class CityMaterials
    {
        const string Art = "Assets/BigPigeon/Art/City/", Out = "Assets/BigPigeon/Resources/City/";
        internal const string Fog = "93A0A3";

        [MenuItem("Big Pigeon/Rebuild city materials")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Out);
            AssetDatabase.Refresh();
            foreach (string name in new[] { "Asphalt", "Cobble", "Paving", "Grass", "Sand", "Plaster", "Brick", "Concrete", "Tiles", "Panel", "Panel_E", "Signs", "Beam" }) Import(name);
            foreach (string name in new[] { "Cobble_N", "Paving_N", "Brick_N", "Tiles_N" }) Import(name, TextureImporterType.NormalMap);
            Import("Graffiti");

            // Surfaces with a texture: name, texture, tint, metres per repeat, smoothness.
            Surface("Asphalt", "Asphalt", "6F757A", 6, .34f);
            Surface("Cobble", "Cobble", "C9CBD0", 2.6f, .36f, 1);
            Surface("Paving", "Paving", "B3B2AC", 4, .2f, .8f);
            Surface("Grass", "Grass", "C4CCBA", 7, .05f);
            Surface("Soil", "Grass", "7C6753", 3, .05f);
            Surface("Hedge", "Grass", "8FA07E", 2.4f, .05f);
            Surface("Sand", "Sand", "B9AC8C", 4, .05f);
            Surface("Concrete", "Concrete", "BDBDB4", 4, .12f);
            Surface("ConcreteDark", "Concrete", "8B8D88", 4, .12f);
            Surface("Stone", "Concrete", "DBD2BC", 3, .15f);
            Surface("PlasterOchre", "Plaster", "C69F62", 6, .08f);
            Surface("PlasterRose", "Plaster", "B17C6A", 6, .08f);
            Surface("PlasterCream", "Plaster", "DCCFAE", 6, .08f);
            Surface("PlasterGrey", "Plaster", "9BA3A4", 6, .08f);
            Surface("PlasterGreen", "Plaster", "8B9C86", 6, .08f);
            Surface("Brick", "Brick", "FFFFFF", 2, .1f, 1);
            Surface("Tiles", "Tiles", "7C8A95", 3, .28f, 1);
            Surface("TilesRed", "Tiles", "B5654C", 3, .2f, 1);
            Surface("Tar", "Asphalt", "565B5E", 5, .12f);
            foreach (var skin in new[] { new[] { "Panel", "C3C4BE" }, new[] { "PanelOchre", "CDB894" }, new[] { "PanelGreen", "A6B5AD" } })
            {
                var panel = Surface(skin[0], "Panel", skin[1], 1, .1f);
                Glow(panel, Color.white * 1.1f, "Panel_E");
            }
            var signs = Surface("Signs", "Signs", "F2F0EA", 1, .12f);
            EditorUtility.SetDirty(signs);
            Glow(Surface("SignsLit", "Signs", "FFFFFF", 1, .12f), Color.white * .85f, "Signs");
            var graffiti = Surface("Graffiti", "Graffiti", "E2DED4", 1, .1f);
            graffiti.SetFloat("_AlphaClip", 1);
            graffiti.SetFloat("_Cutoff", .5f);
            graffiti.EnableKeyword("_ALPHATEST_ON");
            graffiti.renderQueue = (int)RenderQueue.AlphaTest;

            // Plain colours.
            foreach (string item in new[]
            {
                "GlassDark 2A3C48 .86", "GlassPale 8CA6AE .85", "Iron 2E383B .4", "Metal 8E989C .5", "Rust 7A4C37 .1", "Brass B08D4C .55",
                "Copper 6F978A .3", "WoodLight A06F46 .2", "WoodDark 4C3527 .3", "Bark 5F5146 .05", "White E4DED0 .2", "Cream D9C9A2 .2",
                "Red A5372B .25", "Yellow D3A83A .3", "Green 33574C .25", "Teal 2C5F64 .3", "Black 16191B .25", "Fries E9BE55 .15",
                "LeafAmber A67A38 .05", "LeafRust 85502F .05", "LeafOlive 7B8044 .05", "Water 3F6E76 .9", "Foam CFE3E4 .5",
                "CarBlue 6E93A8 .6", "CarBeige CDBB95 .55", "CarGreen 5B7563 .55", "CarGrey 8A9092 .6"
            })
            {
                var part = item.Split(' ');
                Surface(part[0], null, part[1], 1, float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture));
            }
            Glow(Surface("Lit", null, "E9B56A", 1, .3f), PigeonWorld.Hex("FFB65C") * 1.25f);
            Glow(Surface("LitDim", null, "B98B55", 1, .3f), PigeonWorld.Hex("E79A4A") * .62f);
            Glow(Surface("Lamp", null, "FFE6B8", 1, .3f), PigeonWorld.Hex("FFDDA0") * 2.2f);
            Glow(Surface("Neon", null, "D83A2A", 1, .3f), PigeonWorld.Hex("FF3A24") * 2.5f);

            var beam = Asset("Beam", "Universal Render Pipeline/Unlit");
            beam.SetTexture("_BaseMap", Texture("Beam"));
            beam.SetTextureScale("_BaseMap", new Vector2(1, 1 / 18f));
            beam.SetColor("_BaseColor", PigeonWorld.Hex("FFF0CC"));
            beam.SetFloat("_Surface", 1);
            beam.SetFloat("_Blend", 0);
            beam.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            beam.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            beam.SetFloat("_ZWrite", 0);
            beam.SetFloat("_Cull", (float)CullMode.Off);
            beam.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            beam.SetOverrideTag("RenderType", "Transparent");
            beam.renderQueue = (int)RenderQueue.Transparent;

            Import("Sky", TextureImporterType.Default, false);
            var sky = Asset("Sky", "Skybox/Panoramic");
            sky.SetTexture("_MainTex", Texture("Sky"));
            sky.SetColor("_Tint", new Color(.5f, .5f, .5f, .5f));
            sky.SetFloat("_Exposure", 1);
            AssetDatabase.SaveAssets();
        }

        /// Light, fog and sky of the open scene.
        public static void Atmosphere(Light sun)
        {
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Out + "Sky.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = PigeonWorld.Hex("8FA2B0");
            RenderSettings.ambientEquatorColor = PigeonWorld.Hex("8A8C88");
            RenderSettings.ambientGroundColor = PigeonWorld.Hex("5A544B");
            RenderSettings.ambientIntensity = 1;
            RenderSettings.reflectionIntensity = .7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = PigeonWorld.Hex(Fog);
            RenderSettings.fogStartDistance = 34;
            RenderSettings.fogEndDistance = 125;
            sun.type = LightType.Directional;
            sun.color = PigeonWorld.Hex("FFDCB4");
            sun.intensity = 1.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .72f;
            sun.transform.rotation = Quaternion.Euler(33, -38, 0);
            RenderSettings.sun = sun;
        }

        static Texture2D Texture(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png"); }

        static void Import(string name, TextureImporterType type = TextureImporterType.Default, bool mips = true)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
            if (importer == null) { Debug.LogError("Missing texture " + name); return; }
            importer.textureType = type;
            importer.mipmapEnabled = mips;
            importer.anisoLevel = 6;
            importer.wrapMode = name == "Beam" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.alphaIsTransparency = name == "Graffiti" || name == "Beam";
            importer.maxTextureSize = 2048;
            importer.textureCompression = name == "Sky" || name == "Signs" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        static Material Asset(string name, string shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Out + name + ".mat");
            if (material == null)
            {
                material = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(material, Out + name + ".mat");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Surface(string name, string texture, string tint, float metres, float smoothness, float bump = 0)
        {
            var material = Asset(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", PigeonWorld.Hex(tint));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", name == "Brass" || name == "Metal" ? .5f : 0);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", Texture(texture));
                material.SetTextureScale("_BaseMap", Vector2.one / metres);
            }
            if (bump > 0)
            {
                material.SetTexture("_BumpMap", Texture(texture + "_N"));
                material.SetFloat("_BumpScale", bump);
                material.EnableKeyword("_NORMALMAP");
            }
            return material;
        }

        static void Glow(Material material, Color colour, string texture = null)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", colour);
            if (texture != null) material.SetTexture("_EmissionMap", Texture(texture));
        }
    }
}
#endif
