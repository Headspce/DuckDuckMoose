using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DuckDuckMoose.EditorTools
{
    public static class DuckDuckMooseMenu
    {
        const string AutoPlayItem = "Duck Duck Moose/Auto Play";

        /// <summary>Demo mode: the game plays itself. Works before pressing Play and while playing.</summary>
        [MenuItem(AutoPlayItem, false, 0)]
        static void ToggleAutoPlay() { AutoPlay.On = !AutoPlay.On; }

        [MenuItem(AutoPlayItem, true)]
        static bool ShowAutoPlay()
        {
            Menu.SetChecked(AutoPlayItem, AutoPlay.On);
            return true;
        }

        /// <summary>Makes a fresh level select scene, for when these files are added to another project.</summary>
        [MenuItem("Duck Duck Moose/Create Level Select Scene")]
        static void CreateLevelSelect()
        {
            CreateScene<LevelSelectScreen>("Level Select", "LevelSelect");
        }

        [MenuItem("Duck Duck Moose/Create First Cozy Cove Level")]
        static void CreateCrash()
        {
            CreateScene<CrashLevel>("The Crash", "CozyCove_1");
        }

        [MenuItem("Duck Duck Moose/Create Opening House Scene")]
        static void CreateHouse()
        {
            CreateScene<HouseLevel>("The House", "House");
        }

        [MenuItem("Duck Duck Moose/Create Open Cozy Cove Trial Scene")]
        static void CreateOpenCove()
        {
            CreateScene<OpenCove>("Open Cozy Cove", "OpenCove");
        }

        [MenuItem("Duck Duck Moose/Create The Other Level Scenes")]
        static void CreateOthers()
        {
            CreateScene<CozyCove2>("Tide Pools", "CozyCove_2");
            CreateScene<CozyCove3>("The Shell Arch", "CozyCove_3");
            CreateScene<DismalDesert1>("The Railroad", "DismalDesert_1");
            CreateScene<DismalDesert2>("Tumbleweed Pass", "DismalDesert_2");
            CreateScene<MeteorMountains1>("The Foothills", "MeteorMountains_1");
            CreateScene<MeteorMountains2>("The Long Climb", "MeteorMountains_2");
            CreateScene<CrescentClouds1>("Soft Steps", "CrescentClouds_1");
            CreateScene<CrescentClouds2>("Join The Stars", "CrescentClouds_2");
            CreateScene<CrescentClouds3>("The Moon Boat", "CrescentClouds_3");
            CreateScene<GaleGrasslands1>("The Open Field", "GaleGrasslands_1");
            CreateScene<GaleGrasslands2>("The Windmill", "GaleGrasslands_2");
        }

        static void CreateScene<T>(string objectName, string sceneName) where T : Component
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            new GameObject(objectName).AddComponent<T>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/" + sceneName + ".unity");
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) }.Concat(EditorBuildSettings.scenes).ToArray();
        }

        [MenuItem("Duck Duck Moose/Forget Saved Progress")]
        static void Forget()
        {
            PlayerPrefs.DeleteKey("DDM.LastPuck");
            for (int world = 1; world <= 5; world++)
                for (int level = 1; level <= 20; level++)
                    PlayerPrefs.DeleteKey("DDM.Finished." + world + "." + level);
        }
    }
}
