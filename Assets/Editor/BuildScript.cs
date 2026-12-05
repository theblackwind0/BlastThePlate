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

    static void ApplyIcons()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null) return;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, UnityEditor.IconKind.Any);
#if UNITY_ANDROID
        var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/AppIcon_Background.png");
        var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/AppIcon_Foreground.png");
        // this Unity only has adaptive icons on Android (background + foreground layers)
        if (bg != null && fg != null)
        {
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var ic in icons) ic.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
#endif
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

    /// <summary>Test APK (current version, debug signing unless keystore.properties exists).</summary>
    public static void BuildAndroid() => BuildAndroidInternal(false, false);

    /// <summary>Admin build: all levels unlocked, installs next to the normal game.</summary>
    public static void BuildAndroidAdmin() => BuildAndroidInternal(true, false);

    /// <summary>Google Play release: raises versionCode by one (BuildVersion.txt), signs with the
    /// upload key from keystore.properties and writes an .aab for Play Console.</summary>
    public static void BuildAndroidRelease() => BuildAndroidInternal(false, true);

    // ------------------------------------------------------------------ version

    const string VersionFile = "BuildVersion.txt";

    /// <summary>Reads BuildVersion.txt: "versionName=1.0" (the part people see; the build adds
    /// ".code") and "versionCode=N" (Play needs a higher one for every upload).</summary>
    static void ReadVersion(out string name, out int code)
    {
        name = "1.0"; code = 1;
        if (!File.Exists(VersionFile)) return;
        foreach (var raw in File.ReadAllLines(VersionFile))
        {
            var line = raw.Trim();
            if (line.StartsWith("#") || !line.Contains("=")) continue;
            string k = line.Substring(0, line.IndexOf('=')).Trim(), v = line.Substring(line.IndexOf('=') + 1).Trim();
            if (k == "versionName" && v.Length > 0) name = v;
            if (k == "versionCode" && int.TryParse(v, out var c)) code = c;
        }
    }

    static void WriteVersion(string name, int code)
    {
        File.WriteAllText(VersionFile,
            "# Blast The Plate version. BuildScript.BuildAndroidRelease raises versionCode by one for\n" +
            "# every Play upload; change versionName yourself for bigger updates (shown as name.code).\n" +
            "versionName=" + name + "\nversionCode=" + code + "\n");
    }

    // ------------------------------------------------------------------ signing

    /// <summary>keystore.properties (git-ignored, project root): storeFile, storePassword,
    /// keyAlias, keyPassword. Returns false when it is missing.</summary>
    static bool ApplyKeystore()
    {
        const string f = "keystore.properties";
        if (!File.Exists(f)) { PlayerSettings.Android.useCustomKeystore = false; return false; }
        var kv = new System.Collections.Generic.Dictionary<string, string>();
        foreach (var raw in File.ReadAllLines(f))
        {
            int i = raw.IndexOf('=');
            if (i > 0 && !raw.TrimStart().StartsWith("#")) kv[raw.Substring(0, i).Trim()] = raw.Substring(i + 1).Trim();
        }
        if (!kv.ContainsKey("storeFile") || !File.Exists(kv["storeFile"]))
            throw new BuildFailedException("keystore.properties: storeFile not found");
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = Path.GetFullPath(kv["storeFile"]);
        PlayerSettings.Android.keystorePass = kv.TryGetValue("storePassword", out var sp) ? sp : "";
        PlayerSettings.Android.keyaliasName = kv.TryGetValue("keyAlias", out var ka) ? ka : "";
        PlayerSettings.Android.keyaliasPass = kv.TryGetValue("keyPassword", out var kp) ? kp : PlayerSettings.Android.keystorePass;
        return true;
    }

    // ------------------------------------------------------------------ Play Games resources

    const string ServicesLib = "Assets/Plugins/Android/BlastServices.androidlib";

    /// <summary>Writes the Play Games project id from ReleaseConfig into the Android library
    /// (the APP_ID meta-data is only added once an id is set, so an unconfigured build
    /// never starts Play Games).</summary>
    static void WriteServicesConfig()
    {
        string id = ReleaseConfig.PlayGamesAppId.Trim();
        File.WriteAllText(ServicesLib + "/res/values/games-ids.xml",
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<!-- Written by BuildScript from ReleaseConfig.PlayGamesAppId. Do not edit by hand. -->\n" +
            "<resources>\n    <string name=\"game_services_project_id\" translatable=\"false\">" + id + "</string>\n</resources>\n");
        // without an id, also drop the Play Games auto-init provider so nothing starts at launch
        string meta = id.Length == 0
            ? "        <provider\n            android:name=\"com.google.android.gms.games.provider.PlayGamesInitProvider\"\n" +
              "            android:authorities=\"${applicationId}.playgamesinitprovider\"\n            tools:node=\"remove\" />\n"
            : "        <meta-data\n            android:name=\"com.google.android.gms.games.APP_ID\"\n            android:value=\"@string/game_services_project_id\" />\n";
        File.WriteAllText(ServicesLib + "/AndroidManifest.xml",
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<!-- Written by BuildScript (WriteServicesConfig). Do not edit by hand. -->\n" +
            "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" xmlns:tools=\"http://schemas.android.com/tools\">\n" +
            "    <uses-permission android:name=\"android.permission.INTERNET\" />\n" +
            "    <application>\n" + meta + "    </application>\n</manifest>\n");
        AssetDatabase.Refresh();
    }

    static void BuildAndroidInternal(bool admin, bool release)
    {
        SetupScene();
        WriteServicesConfig();
        string apkPath = release ? "Builds/Android/BlastThePlate.aab"
            : admin ? "Builds/Android/BlastThePlate_Admin.apk" : ApkPath;

        ReadVersion(out string verName, out int verCode);
        if (release)
        {
            verCode++;
            WriteVersion(verName, verCode);
            if (!ApplyKeystore())
            {
                Debug.LogError("RELEASE BUILD needs keystore.properties (see PLAY_RELEASE.md)");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
        }
        else ApplyKeystore();

        PlayerSettings.companyName = "BlastStudio";
        PlayerSettings.productName = admin ? "Blast The Plate Admin" : "Blast The Plate";
        PlayerSettings.bundleVersion = verName + "." + verCode;
        PlayerSettings.Android.bundleVersionCode = verCode;
        // Google Play: new apps and updates must target Android 16 (API 36) since 31 Aug 2026
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,
            admin ? "com.karapp.blasttheplate.admin" : "com.karapp.blasttheplate");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        EditorUserBuildSettings.buildAppBundle = release;
#if UNITY_ANDROID
        // native symbols inside the bundle so Play Console can symbolicate crashes
        UnityEditor.Android.UserBuildSettings.DebugSymbols.level = release
            ? Unity.Android.Types.DebugSymbolLevel.SymbolTable : Unity.Android.Types.DebugSymbolLevel.None;
        UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
#endif

        // keep the APK small: aggressive code stripping and size-optimised IL2CPP output
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
        // fastest native code the compiler can make (link-time optimisation), no size cost
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Master);
        PlayerSettings.Android.minifyRelease = true;

        try
        {
            // icon art is drawn by tools/make_icon.py (full icon + adaptive background/foreground)
            if (!File.Exists(IconPath)) MakeIcon();
            ApplyIcons();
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
        Debug.Log("BUILD VERSION: " + PlayerSettings.bundleVersion + " (code " + verCode + ")");
        Debug.Log("BUILD RESULT: " + report.summary.result + " size=" + report.summary.totalSize +
                  " errors=" + report.summary.totalErrors + " path=" + Path.GetFullPath(apkPath));
        // restore the normal identity so the next regular build is unaffected
        PlayerSettings.productName = "Blast The Plate";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.karapp.blasttheplate");
        EditorUserBuildSettings.buildAppBundle = false;
        // never leave passwords in ProjectSettings.asset (it is in git)
        PlayerSettings.Android.keystorePass = ""; PlayerSettings.Android.keyaliasPass = "";
        AssetDatabase.SaveAssets();
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
