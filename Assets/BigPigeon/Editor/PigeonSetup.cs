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

        static GameObject SaveBird()
        {
            var bird=PigeonWorld.Bird(null,"Pigeon Agent");
            var prefab=PrefabUtility.SaveAsPrefabAsset(bird,"Assets/BigPigeon/Prefabs/PigeonAgent.prefab");Object.DestroyImmediate(bird);return prefab;
        }

        /// Replaces the city, its light and the bird model. The director and its settings stay as they are.
        [MenuItem("Big Pigeon/Rebuild city in scene")]
        public static void RebuildCity()
        {
            var scene=EditorSceneManager.OpenScene(GameScenePath);
            CityMaterials.Build();
            var old=GameObject.Find("BP | PARC DES MIETTES");if(old!=null)Object.DestroyImmediate(old);
            PigeonWorld.Build().transform.SetAsFirstSibling();
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional)CityMaterials.Atmosphere(light);
            Object.FindFirstObjectByType<PigeonGame>().birdPrefab=SaveBird();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }

        [MenuItem("Big Pigeon/Create playable scene")]
        public static void CreateScene()
        {
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Scenes");
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Art");
            System.IO.Directory.CreateDirectory("Assets/BigPigeon/Prefabs");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            CityMaterials.Build();PigeonWorld.Build();
            CityMaterials.Atmosphere(new GameObject("Main Light / late afternoon").AddComponent<Light>());
            var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.backgroundColor=PigeonWorld.Hex("101D1F");camera.clearFlags=CameraClearFlags.SolidColor;
            camera.cullingMask=0;camera.depth=0;camera.gameObject.AddComponent<AudioListener>();camera.transform.position=new Vector3(0,20,-24);
            var root=new GameObject("BP | AGENCY DIRECTOR");var game=root.AddComponent<PigeonGame>();root.AddComponent<BunkerTerminal>();root.AddComponent<PigeonSound>();
            game.birdPrefab=SaveBird();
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
