using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// GitHub Actions bu sinifi cagirir: CeyoBuild.Android
public static class CeyoBuild
{
    const string SahnePath = "Assets/Scenes/Main.unity";

    static string Arg(string ad, string yedek)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == ad) return a[i + 1];
        return yedek;
    }

    static void SahneHazirla()
    {
        if (File.Exists(SahnePath)) return;
        Directory.CreateDirectory("Assets/Scenes");
        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Boot").AddComponent<Boot>();
        EditorSceneManager.SaveScene(sahne, SahnePath);
        AssetDatabase.Refresh();
    }

    public static void Android()
    {
        SahneHazirla();

        PlayerSettings.companyName = "ceyo0134";
        PlayerSettings.productName = "Ceyo Studio";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ceyo0134.studio");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        EditorUserBuildSettings.buildAppBundle = false;

        string yol = Arg("-customBuildPath", "build/Android/CeyoStudio.apk");
        if (!yol.EndsWith(".apk")) yol = Path.Combine(yol, "CeyoStudio.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(yol));

        var secenek = new BuildPlayerOptions
        {
            scenes = new[] { SahnePath },
            locationPathName = yol,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var rapor = BuildPipeline.BuildPlayer(secenek);
        if (rapor.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Derleme basarisiz: " + rapor.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
