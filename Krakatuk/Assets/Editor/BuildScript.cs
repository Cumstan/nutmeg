using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// CLI entry points:
//   -executeMethod BuildScript.Setup     — player settings + Main scene (idempotent)
//   -executeMethod BuildScript.BuildWeb  — WebGL build to Builds/Web
public static class BuildScript
{
    const string MainScene = "Assets/Scenes/Main.unity";
    const string WebOut = "Builds/Web";

    [MenuItem("Build/Setup Project")]
    public static void Setup()
    {
        PlayerSettings.companyName = "gametrial";
        PlayerSettings.productName = "Krakatuk";
        PlayerSettings.runInBackground = true;

        // New Input System only.
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            var handler = so.FindProperty("activeInputHandler");
            if (handler != null) { handler.intValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // Gzip + fallback: works on GitHub Pages / itch / any static host without header config.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.nameFilesAsHashes = true;   // new deploy = new file names, no stale cache on Pages
        PlayerSettings.WebGL.template = "PROJECT:Krakatuk";   // Assets/WebGLTemplates/Krakatuk: full-window, touch-safe
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        if (!File.Exists(MainScene)) CreateMainScene();

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[BuildScript] Setup done");
    }

    static void CreateMainScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.05f, 0.08f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();

        var game = new GameObject("Game");
        game.AddComponent<Krakatuk.GameController>();

        EditorSceneManager.SaveScene(scene, MainScene);
    }

    [MenuItem("Build/WebGL")]
    public static void BuildWeb() => Build(WebOut, BuildOptions.None);

    /// <summary>Development build in Builds/WebDev: readable stack traces, F8–F11 debug keys.</summary>
    [MenuItem("Build/WebGL (development)")]
    public static void BuildWebDev() => Build(WebOut + "Dev", BuildOptions.Development);

    static void Build(string outDir, BuildOptions options)
    {
        Setup();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MainScene },
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            options = options,
        });
        var s = report.summary;
        if (s.result != BuildResult.Succeeded)
        {
            Debug.LogError($"[BuildScript] WebGL build failed: {s.totalErrors} errors");
            EditorApplication.Exit(1);
        }
        Debug.Log($"[BuildScript] WebGL OK: {s.totalSize / (1024f * 1024f):F1} MB in {s.totalTime}");
    }
}
