using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AILabSim.EditorTools
{
    public static class BuildScript
    {

        // Unity Build Automation 的 Pre-Export 入口：只建场景并登记，导出交给 UBA
        public static void PreExport()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameRoot");
            go.AddComponent<GameUI>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
            PlayerSettings.companyName = "KuriSu";
            PlayerSettings.productName = "AI公司经营模拟";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kurisu.ailabsim");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            AssetDatabase.SaveAssets();
            Debug.Log("PreExport done: scene created and registered.");
        }

        // 云构建入口：自动建场景（空物体挂 GameUI）并打 Android APK
        public static void BuildAndroid()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameRoot");
            go.AddComponent<GameUI>();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");

            PlayerSettings.companyName = "KuriSu";
            PlayerSettings.productName = "AI公司经营模拟";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kurisu.ailabsim");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);

            Directory.CreateDirectory("build/Android");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = "build/Android/AILabSim.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Build failed: " + report.summary.result);
            Debug.Log("APK built: build/Android/AILabSim.apk");
        }
    }
}
