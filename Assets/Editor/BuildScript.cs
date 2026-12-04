using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string IconPath = "Assets/Icon/AppIcon.png";
    const string ApkPath = "Builds/Android/BlastThePlate.apk";

    [MenuItem("BlastThePlate/Setup Scene")]
    public static void SetupScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.AddComponent<AudioListener>();
        new GameObject("Game").AddComponent<Game>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    static void MakeIcon()
    {
        Directory.CreateDirectory("Assets/Icon");
        const int S = 512;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var hex = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.PI / 2 + Mathf.PI * 2 * i / 6;
            hex.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
        }
        var star = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2 + Mathf.PI * i / 5;
            star.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 0.62f : 0.28f));
        }
        Color top = new Color(0.98f, 0.45f, 0.55f), bottom = new Color(0.35f, 0.25f, 0.85f);
        Color plate = new Color(0.95f, 0.93f, 1f), hole = new Color(0.12f, 0.08f, 0.25f), shape = new Color(1f, 0.82f, 0.25f);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
            Color col = Color.Lerp(bottom, top, v);
            if (v < 0.36f && v > 0.08f) col = v > 0.32f ? Color.white : plate;
            Vector2 hp = new Vector2(u - 0.5f, v - 0.22f) / 0.17f;
            if (Geo.Inside(hex, new Vector2(hp.x, hp.y * 0.55f))) col = hole;
            Vector2 sp = new Vector2(u - 0.5f, v - 0.62f) / 0.36f;
            if (Geo.Inside(star, sp)) col = shape;
            else if (Geo.Inside(star, sp * 0.93f)) col = shape * 0.7f;
            col.a = 1;
            tex.SetPixel(x, y, col);
        }
        tex.Apply();
        File.WriteAllBytes(IconPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
    }

    public static void BuildWindowsPreview()
    {
        SetupScene();
        PlayerSettings.productName = "Blast The Plate";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/WindowsPreview/BlastThePlate.exe",
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            // -admin: preview the admin build (tap-to-unlock levels and guns)
            extraScriptingDefines = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-admin") >= 0 ? new[] { "ADMIN_BUILD" } : null,
            options = BuildOptions.None
        });
        Debug.Log("BUILD RESULT: " + report.summary.result);
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    public static void BuildAndroid() => BuildAndroidInternal(false);

    /// <summary>Admin build: all levels unlocked, installs next to the normal game.</summary>
    public static void BuildAndroidAdmin() => BuildAndroidInternal(true);

    static void BuildAndroidInternal(bool admin)
    {
        SetupScene();
        string apkPath = admin ? "Builds/Android/BlastThePlate_Admin.apk" : ApkPath;

        PlayerSettings.companyName = "BlastStudio";
        PlayerSettings.productName = admin ? "Blast The Plate Admin" : "Blast The Plate";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,
            admin ? "com.blaststudio.blasttheplate.admin" : "com.blaststudio.blasttheplate");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        EditorUserBuildSettings.buildAppBundle = false;

        // keep the APK small: aggressive code stripping and size-optimised IL2CPP output
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
        // fastest native code the compiler can make (link-time optimisation), no size cost
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Master);
        PlayerSettings.Android.minifyRelease = true;

        try
        {
            MakeIcon();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, UnityEditor.IconKind.Any);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Icon setup failed: " + e.Message);
        }

        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Path.GetDirectoryName(apkPath));

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = apkPath,
            extraScriptingDefines = admin ? new[] { "ADMIN_BUILD" } : null,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("BUILD RESULT: " + report.summary.result + " size=" + report.summary.totalSize +
                  " errors=" + report.summary.totalErrors + " path=" + Path.GetFullPath(apkPath));
        // restore the normal identity so the next regular build is unaffected
        PlayerSettings.productName = "Blast The Plate";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.blaststudio.blasttheplate");
        AssetDatabase.SaveAssets();
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
