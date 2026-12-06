// One-time project setup that would otherwise be clicks in the editor:
//  - IL2CPP scripting backend for desktop builds (compiled to native code, much harder to
//    decompile than Mono builds)
//  - a 120 Hz fixed timestep, matching the reference car physics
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
        const string MaterialPath = "Assets/Materials/TestMapBase.mat";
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

            EnsureTestMap(openScene);
        }

        static void EnsureTestMap(bool openScene)
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
                if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

                var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (mat == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    mat = new Material(shader) { name = "TestMapBase" };
                    AssetDatabase.CreateAsset(mat, MaterialPath);
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var go = new GameObject("Test Map");
                var boot = go.AddComponent<TestMapBootstrap>();
                boot.baseMaterial = mat;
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
