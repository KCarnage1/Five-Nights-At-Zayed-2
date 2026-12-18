using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fnaz.EditorTools
{
    /// <summary>
    /// Batch-mode builds for CI and for local one-click builds (menu: FNAZ).
    /// The whole game is created at runtime by GameFlow, so the scene only has to exist.
    /// Not compile-checked outside Unity (UnityEditor assemblies are not on NuGet): see docs/VERIFICATION.md.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string Product = "Five Nights at Zayed's - Shabubu's Revenge";

        [MenuItem("FNAZ/Build Windows")] public static void Windows() { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/FNAZ-ShabubusRevenge.exe"); }
        [MenuItem("FNAZ/Build macOS")] public static void MacOS() { Build(BuildTarget.StandaloneOSX, "Builds/macOS/FNAZ-ShabubusRevenge.app"); }
        [MenuItem("FNAZ/Build Windows (Demo: Nights 1-2)")] public static void WindowsDemo() { Build(BuildTarget.StandaloneWindows64, "Builds/Demo/FNAZ-ShabubusRevenge-DEMO.exe", new[] { "FNAZ_DEMO" }); }
        [MenuItem("FNAZ/Build Linux")] public static void Linux() { Build(BuildTarget.StandaloneLinux64, "Builds/Linux/FNAZ-ShabubusRevenge.x86_64"); }

        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(ScenePath)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, ScenePath); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = Product; PlayerSettings.companyName = "KCarnage1";
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = false;
            IncludeShaders("Standard", "Unlit/Color", "Unlit/Texture", "Sprites/Default", "Legacy Shaders/Diffuse", "Unlit/Transparent");
        }

        /// <summary>Shader.Find only works in a player build for shaders listed in Always Included Shaders.</summary>
        static void IncludeShaders(params string[] names)
        {
            var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(gs); var arr = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (string n in names)
            {
                var sh = Shader.Find(n); if (sh == null) continue;
                bool have = false; for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) have = true;
                if (have) continue; arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            }
            so.ApplyModifiedProperties();
        }

        static void Build(BuildTarget t, string path, string[] defines = null)
        {
            Prepare(); Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = t, options = BuildOptions.None, extraScriptingDefines = defines ?? new string[0] });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) { Debug.LogError("Build failed: " + report.summary.result); EditorApplication.Exit(1); }
        }
    }
}
