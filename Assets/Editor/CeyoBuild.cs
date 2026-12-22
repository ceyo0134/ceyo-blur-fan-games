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
        // Sahne her derlemede yeniden kurulur: oyunun tamami koddan (Boot -> CeyoRush.Game) olusur.
        if (File.Exists(SahnePath)) AssetDatabase.DeleteAsset(SahnePath);
        Directory.CreateDirectory("Assets/Scenes");
        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Sis ve isik ayarlari sahnede de olsun ki shader varyantlari derlemeden atilmasin.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0024f;
        var isik = new GameObject("GunesYer").AddComponent<Light>();
        isik.type = LightType.Directional;
        isik.shadows = LightShadows.Soft;
        isik.enabled = false;
        new GameObject("Boot").AddComponent<Boot>();
        EditorSceneManager.SaveScene(sahne, SahnePath);
        AssetDatabase.Refresh();
    }

    // Projenin ayar dosyasinda bir alani guvenle degistir (alan yoksa dokunma).
    static void AyarYaz(string dosya, string alan, int deger)
    {
        var nesneler = AssetDatabase.LoadAllAssetsAtPath(dosya);
        if (nesneler == null || nesneler.Length == 0) return;
        var so = new SerializedObject(nesneler[0]);
        var p = so.FindProperty(alan);
        if (p == null) { Debug.Log("Ayar bulunamadi: " + alan); return; }
        p.intValue = deger;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AyarYaz(string dosya, string alan, bool deger)
    {
        var nesneler = AssetDatabase.LoadAllAssetsAtPath(dosya);
        if (nesneler == null || nesneler.Length == 0) return;
        var so = new SerializedObject(nesneler[0]);
        var p = so.FindProperty(alan);
        if (p == null) { Debug.Log("Ayar bulunamadi: " + alan); return; }
        p.boolValue = deger;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Oyun kolu eksenleri: CA1..CA11 = kolun 1..11. eksenleri (klavye ok tuslarindan bagimsiz okunsun diye).
    static void InputEksenleriYaz()
    {
        try
        {
            var nesneler = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (nesneler == null || nesneler.Length == 0) { Debug.Log("InputManager bulunamadi"); return; }
            var so = new SerializedObject(nesneler[0]);
            var axes = so.FindProperty("m_Axes");
            if (axes == null) { Debug.Log("m_Axes bulunamadi"); return; }
            for (int k = 1; k <= 11; k++)
            {
                string ad = "CA" + k;
                bool bulundu = false;
                for (int i = 0; i < axes.arraySize; i++)
                    if (axes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue == ad) { bulundu = true; break; }
                if (bulundu) continue;
                axes.arraySize++;
                var a = axes.GetArrayElementAtIndex(axes.arraySize - 1);
                a.FindPropertyRelative("m_Name").stringValue = ad;
                a.FindPropertyRelative("descriptiveName").stringValue = "";
                a.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
                a.FindPropertyRelative("negativeButton").stringValue = "";
                a.FindPropertyRelative("positiveButton").stringValue = "";
                a.FindPropertyRelative("altNegativeButton").stringValue = "";
                a.FindPropertyRelative("altPositiveButton").stringValue = "";
                a.FindPropertyRelative("gravity").floatValue = 0f;
                a.FindPropertyRelative("dead").floatValue = 0.1f;
                a.FindPropertyRelative("sensitivity").floatValue = 1f;
                a.FindPropertyRelative("snap").boolValue = false;
                a.FindPropertyRelative("invert").boolValue = false;
                a.FindPropertyRelative("type").intValue = 2;      // joystick ekseni
                a.FindPropertyRelative("axis").intValue = k - 1;
                a.FindPropertyRelative("joyNum").intValue = 0;    // tum kollar
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        catch (Exception e) { Debug.Log("Input eksenleri yazilamadi: " + e.Message); }
    }

    public static void Android()
    {
        SahneHazirla();
        InputEksenleriYaz();

        // Eski Input Manager (klavye, oyun kolu ve dokunmatik icin UnityEngine.Input kullaniliyor)
        AyarYaz("ProjectSettings/ProjectSettings.asset", "activeInputHandler", 0);
        // Sis varyantlarini her durumda koru
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogStripping", 1);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogKeepLinear", true);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogKeepExp", true);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogKeepExp2", true);

        PlayerSettings.companyName = "ceyo0134";
        PlayerSettings.productName = "Bclur";
        PlayerSettings.SplashScreen.show = false;            // Unity acilis ekrani kapali: kendi acilisimiz var
        { var ico = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/bclur_icon.png"); if (ico != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { ico }, IconKind.Any); }
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ceyo0134.studio");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        EditorUserBuildSettings.buildAppBundle = false;

        // Sabit imza: her derleme ayni anahtarla imzalanir, telefona kaldirmadan guncelleme olarak kurulur.
        string ks = Path.GetFullPath("Keystore/ceyo.keystore");
        if (File.Exists(ks))
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = "ceyorush2026";
            PlayerSettings.Android.keyaliasName = "ceyo";
            PlayerSettings.Android.keyaliasPass = "ceyorush2026";
        }
        else Debug.LogWarning("Keystore/ceyo.keystore yok: hata ayiklama imzasi kullanilacak");
        // Surum kodu her derlemede artar (2026'dan beri gecen dakika): guncelleme olarak kurulabilsin
        int dk = (int)((System.DateTime.UtcNow - new System.DateTime(2026, 1, 1)).TotalMinutes);
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, dk);
        PlayerSettings.bundleVersion = "1." + (dk / 1440);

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

    // Reklam videosu icin Linux surumu (GitHub Actions'ta sanal ekranda calisir, MP4 cikarir)
    public static void Linux()
    {
        SahneHazirla();
        AyarYaz("ProjectSettings/ProjectSettings.asset", "activeInputHandler", 0);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogStripping", 1);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogKeepLinear", true);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogKeepExp", true);
        AyarYaz("ProjectSettings/GraphicsSettings.asset", "m_FogKeepExp2", true);
        PlayerSettings.companyName = "ceyo0134";
        PlayerSettings.productName = "Bclur";
        PlayerSettings.SplashScreen.show = false;            // Unity acilis ekrani kapali: kendi acilisimiz var
        { var ico = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/bclur_icon.png"); if (ico != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { ico }, IconKind.Any); }
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore });

        string yol = Arg("-customBuildPath", "build/StandaloneLinux64/CeyoRush");
        if (Directory.Exists(yol) || !Path.HasExtension(yol) && yol.EndsWith("/")) yol = Path.Combine(yol, "CeyoRush");
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        var rapor = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { SahnePath },
            locationPathName = yol,
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.None
        });
        if (rapor.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Derleme basarisiz: " + rapor.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
