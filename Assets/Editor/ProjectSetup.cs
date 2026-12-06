// One-time project setup that would otherwise be clicks in the editor:
//  - IL2CPP scripting backend for desktop builds (compiled to native code, much harder to
//    decompile than Mono builds)
//  - a 120 Hz fixed timestep, matching the reference car physics
//  - materials in Assets/Resources/Airroll (kept in builds)
//  - Assets/Scenes/TestMap.unity with the test-map bootstrap, opened and added to the build
// Run again any time from the menu: Airroll > Run Project Setup.

using System.Linq;
using Airroll.World;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Airroll.EditorTools
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/TestMap.unity";
        // In Resources so builds keep them (and their shaders) even without a scene reference.
        const string MaterialPath = "Assets/Resources/Airroll/TestMapBase.mat";
        const string TerrainMaterialPath = "Assets/Resources/Airroll/DigTerrain.mat";
        const string DoneKey = "airroll.projectSetup.v1";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(DoneKey, false)) return;
                SessionState.SetBool(DoneKey, true);
                Run(openScene: !System.IO.File.Exists(ScenePath));
            };
        }

        [MenuItem("Airroll/Run Project Setup")]
        static void RunFromMenu() => Run(openScene: true);

        static void Run(bool openScene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
                Debug.Log("Airroll: desktop builds now use IL2CPP.");
            }

            var time = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset").FirstOrDefault();
            if (time != null)
            {
                var so = new SerializedObject(time);
                var step = so.FindProperty("Fixed Timestep");
                if (step != null)
                {
                    // Unity 6 stores the timestep as a rational number; older versions as a float.
                    var num = step.FindPropertyRelative("m_Count");
                    if (num != null) num.longValue = 1;
                    var rate = step.FindPropertyRelative("m_Rate");
                    if (rate != null)
                    {
                        var n = rate.FindPropertyRelative("m_Numerator");
                        var d = rate.FindPropertyRelative("m_Denominator");
                        if (n != null) n.longValue = 120;
                        if (d != null) d.longValue = 1;
                    }
                    else if (step.propertyType == SerializedPropertyType.Float)
                    {
                        step.floatValue = 1f / 120f;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EnsureMaterials();
            EnsureTestMap(openScene);
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        static void EnsureMaterials()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Airroll");
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                AssetDatabase.CreateAsset(new Material(shader) { name = "TestMapBase" }, MaterialPath);
            }
            if (AssetDatabase.LoadAssetAtPath<Material>(TerrainMaterialPath) == null)
            {
                var shader = Shader.Find("Airroll/DigTerrain");
                if (shader != null)
                    AssetDatabase.CreateAsset(new Material(shader) { name = "DigTerrain" }, TerrainMaterialPath);
                else
                    Debug.LogWarning("Airroll: shader Airroll/DigTerrain not found; run Airroll > Run Project Setup again once it has imported.");
            }
            AssetDatabase.SaveAssets();
        }

        static void EnsureTestMap(bool openScene)
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                EnsureFolder("Assets", "Scenes");

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var go = new GameObject("Test Map");
                var boot = go.AddComponent<TestMapBootstrap>();
                boot.baseMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                boot.terrainMaterial = AssetDatabase.LoadAssetAtPath<Material>(TerrainMaterialPath);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log($"Airroll: created {ScenePath}. Press Play to drive.");
            }
            else if (openScene && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }

            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
