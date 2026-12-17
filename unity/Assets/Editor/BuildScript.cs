using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bulutta (GitHub Actions / GameCI) çağrılan derleme betiği.
/// Sahneyi ve oyuncu ayarlarını kodla oluşturur; bu yüzden projeyi bilgisayarda açmaya gerek yoktur.
/// </summary>
public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Tools/Holding Sim/Android APK derle")]
    public static void BuildAndroid()
    {
        EnsureScene();
        ConfigurePlayer();

        string outDir = GetArg("-customBuildPath") ?? "Builds/Android/HoldingSim.apk";
        if (!outDir.EndsWith(".apk") && !outDir.EndsWith(".aab")) outDir = Path.Combine(outDir, "HoldingSim.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(outDir));
        EditorUserBuildSettings.buildAppBundle = outDir.EndsWith(".aab");

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outDir,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"Derleme sonucu: {report.summary.result} · {report.summary.totalSize / 1024 / 1024} MB · {outDir}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    static void EnsureScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("App").AddComponent<HoldingSim.App>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Umit";
        PlayerSettings.productName = "Holding Simülasyonu";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "io.github.umitgoncaacell.holdingsim");
        string build = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        PlayerSettings.bundleVersion = "0.2." + (build ?? "0");
        PlayerSettings.Android.bundleVersionCode = int.TryParse(build, out var n) ? n : 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
        PlayerSettings.SplashScreen.backgroundColor = new Color32(0x18, 0x25, 0x2a, 0xff);
        PlayerSettings.Android.forceInternetPermission = true;
        SetIcon();
    }

    /// <summary>Uygulama ikonu: Assets/Art/app-icon.png (512x512) tüm boyutlar için kullanılır</summary>
    static void SetIcon()
    {
        const string path = "Assets/Art/app-icon.png";
        if (!File.Exists(path)) { Debug.LogWarning("Uygulama ikonu yok: " + path); return; }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) { Debug.LogWarning("Uygulama ikonu yüklenemedi"); return; }
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { tex });
        Debug.Log("Uygulama ikonu ayarlandı");
    }

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
        return null;
    }
}
