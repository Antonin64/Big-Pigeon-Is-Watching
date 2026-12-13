#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace BigPigeon
{
    // Wait for the asset database before resolving the scene after a script reload.
    internal sealed class PigeonPlayModeSetup : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted,
            string[] moved, string[] movedFrom, bool didDomainReload)
        {
            if (!didDomainReload || EditorSceneManager.playModeStartScene != null)
                return;

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PigeonSetup.GameScenePath);
            if (scene != null)
                EditorSceneManager.playModeStartScene = scene;
        }
    }

    public static class PigeonSetup
    {
        internal const string GameScenePath = "Assets/BigPigeon/Scenes/BigPigeon.unity";

        [MenuItem("Big Pigeon/Open game scene")]
        static void OpenGameScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(GameScenePath);
        }

        [MenuItem("Big Pigeon/Create playable scene")]
        public static void CreateScene()
        {
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Scenes");
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Art");
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Prefabs");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            PigeonWorld.Build();
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=PigeonWorld.Hex("A6B9AD");RenderSettings.ambientIntensity=.8f;
            RenderSettings.fog=true;RenderSettings.fogColor=PigeonWorld.Hex("B9C4AC");RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=35;RenderSettings.fogEndDistance=78;
            var sun=new GameObject("Main Light / late afternoon").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.7f;sun.color=PigeonWorld.Hex("FFE5B0");sun.shadows=LightShadows.Soft;sun.shadowStrength=.55f;sun.transform.rotation=Quaternion.Euler(42,-32,0);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.backgroundColor=PigeonWorld.Hex("101D1F");camera.clearFlags=CameraClearFlags.SolidColor;
            camera.cullingMask=0;camera.depth=0;camera.gameObject.AddComponent<AudioListener>();camera.transform.position=new Vector3(0,20,-24);
            var root=new GameObject("BP | AGENCY DIRECTOR");var game=root.AddComponent<PigeonGame>();root.AddComponent<BunkerTerminal>();root.AddComponent<PigeonSound>();
            var bird=PigeonWorld.Bird(null,"Pigeon Agent");
            game.birdPrefab=PrefabUtility.SaveAsPrefabAsset(bird,"Assets/BigPigeon/Prefabs/PigeonAgent.prefab");Object.DestroyImmediate(bird);
            EditorSceneManager.SaveScene(scene,GameScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(GameScenePath,true)};
            PlayerSettings.productName="Big Pigeon Is Watching";PlayerSettings.companyName="Bureau des Miettes";PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=1000;
            PlayerSettings.runInBackground=true;Application.targetFrameRate=60;
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath);
            AssetDatabase.SaveAssets();
            if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,2),Quaternion.Euler(40,20,0),27);
            Debug.Log("BIG PIGEON scene ready. Press Play.");
        }
    }
}
#endif
