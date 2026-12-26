using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoomChain.EditorTools
{
    /// <summary>
    /// Editor conveniences. The game needs no scene objects at all (the bootstrap builds
    /// everything from code), but a player build does need one saved scene in Build Settings.
    /// Windows prototype, Android APK for testers and Android App Bundle for Play are built from
    /// here; the app icon is generated procedurally (no external assets).
    /// </summary>
    public static class BoomEditorTools
    {
        public const string SceneDir = "Assets/BoomChain/Scenes";
        public const string ScenePath = SceneDir + "/Main.unity";
        public const string OutputDir = "Build/Windows";
        public const string OutputExe = OutputDir + "/Chainoku.exe";
        public const string AndroidOutputDir = "Build/Android";
        public const string AndroidApk = AndroidOutputDir + "/Chainoku.apk";
        public const string AndroidAab = AndroidOutputDir + "/Chainoku.aab";
        public const string IconDir = "Assets/BoomChain/Icon";
        public const string IconPath = IconDir + "/ChainokuIcon.png";
        public const string AndroidPackage = "com.hexflow.chainoku";
        public const string VersionName = "0.10.0";
        public const int VersionCode = 10;

        [MenuItem("Chainoku/Create Main Scene")]
        public static void CreateMainScene()
        {
            if (!Directory.Exists(SceneDir))
            {
                Directory.CreateDirectory(SceneDir);
                AssetDatabase.Refresh();
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Chainoku] Main scene saved at " + ScenePath + " and added to Build Settings.");
        }

        [MenuItem("Chainoku/Open Main Scene")]
        public static void OpenMainScene()
        {
            if (!File.Exists(ScenePath)) CreateMainScene();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // ------------------------------------------------------------------ Windows prototype

        [MenuItem("Chainoku/Build Windows Prototype")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) CreateMainScene();
            Directory.CreateDirectory(OutputDir);
            ApplySharedSettings();

            // A portrait window that fits on a normal monitor without going fullscreen.
            PlayerSettings.defaultScreenWidth = 450;
            PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            LogReport("windows", report, OutputExe);
        }

        // ------------------------------------------------------------------ Android

        [MenuItem("Chainoku/Build Android APK (testers)")]
        public static void BuildAndroidApk()
        {
            ConfigureAndroid(false);
            RunAndroidBuild(AndroidApk);
        }

        [MenuItem("Chainoku/Build Android App Bundle (Play)")]
        public static void BuildAndroidAab()
        {
            ConfigureAndroid(true);
            RunAndroidBuild(AndroidAab);
        }

        private static void ApplySharedSettings()
        {
            PlayerSettings.companyName = "HexFlow";
            PlayerSettings.productName = "Chainoku";
            PlayerSettings.bundleVersion = VersionName;
            // Our custom AndroidManifest declares UnityPlayerActivity as the launcher. GameActivity
            // would disable that activity and leave the installed app with no enabled launcher icon.
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        }

        private static void ConfigureAndroid(bool appBundle)
        {
            if (!File.Exists(ScenePath)) CreateMainScene();
            ApplySharedSettings();

            Texture2D icon = EnsureIcon();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackage);
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; // Android 7.0+
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // IL2CPP so the APK ships both ARMv7 and ARM64 (Mono on Android is 32-bit only, and many
            // newer phones are 64-bit only).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = appBundle;
            PlayerSettings.Android.forceInternetPermission = false; // the game is fully offline
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.minifyRelease = false;
            if (icon != null)
            {
                try { PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Application); }
                catch (System.Exception e) { Debug.LogWarning("[Chainoku] could not set the Android icon: " + e.Message); }
            }
            AssetDatabase.SaveAssets();
        }

        private static void RunAndroidBuild(string output)
        {
            Directory.CreateDirectory(AndroidOutputDir);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            LogReport("android", report, output);
        }

        private static void LogReport(string what, BuildReport report, string output)
        {
            BuildSummary summary = report.summary;
            Debug.Log("[Chainoku] " + what + " build result=" + summary.result + " errors=" + summary.totalErrors +
                      " sizeMB=" + (summary.totalSize / (1024 * 1024)) + " time=" + summary.totalTime +
                      " output=" + Path.GetFullPath(output));

            if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        // ------------------------------------------------------------------ procedural app icon

        /// <summary>Rebuilds the 512x512 galactic neon icon: nebula space, orbit rings, star dust and a hot magenta gem in a golden ring.</summary>
        private static Texture2D EnsureIcon()
        {
            try
            {
                Directory.CreateDirectory(IconDir);
                const int n = 512;
                Color[] px = new Color[n * n];
                Color bgTop = new Color(0.120f, 0.060f, 0.280f, 1f);
                Color bgBottom = new Color(0.024f, 0.014f, 0.075f, 1f);
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                        Color c = Color.Lerp(bgBottom, bgTop, Mathf.SmoothStep(0f, 1f, v));
                        float cyan = Mathf.Clamp01(1f - Mathf.Sqrt((u - 0.24f) * (u - 0.24f) + (v - 0.62f) * (v - 0.62f)) / 0.62f);
                        c += new Color(0.10f, 0.42f, 0.58f) * (cyan * cyan * 0.72f);
                        float pink = Mathf.Clamp01(1f - Mathf.Sqrt((u - 0.76f) * (u - 0.76f) + (v - 0.50f) * (v - 0.50f)) / 0.60f);
                        c += new Color(0.52f, 0.10f, 0.34f) * (pink * pink * 0.72f);
                        float glow = Mathf.Clamp01(1f - Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) / 0.50f);
                        c += new Color(0.16f, 0.12f, 0.50f) * (glow * glow * 0.50f);
                        c.a = 1f;
                        px[y * n + x] = c;
                    }
                }

                Color cyan2 = new Color(0.20f, 0.90f, 1.00f, 1f);
                Color violet = new Color(0.58f, 0.44f, 1.00f, 1f);
                Color gold = new Color(1.00f, 0.86f, 0.45f, 1f);
                Color ink = new Color(0.035f, 0.045f, 0.13f, 1f);
                Color pinkMain = new Color(1.00f, 0.24f, 0.58f, 1f);
                Color amber = new Color(1.00f, 0.78f, 0.24f, 1f);

                // Star dust.
                System.Random rng = new System.Random(808);
                for (int i = 0; i < 42; i++)
                {
                    float sx = 18f + (float)rng.NextDouble() * (n - 36f);
                    float sy = 18f + (float)rng.NextDouble() * (n - 36f);
                    float sr = 1.8f + (float)rng.NextDouble() * 3.4f;
                    Color sc = i % 3 == 0 ? cyan2 : i % 3 == 1 ? Color.white : gold;
                    DrawGlow(px, n, sx, sy, sr * 2.1f, sc, 0.55f + 0.35f * (float)rng.NextDouble());
                }

                // Tilted orbit ring behind the gems.
                DrawRing(px, n, 256f, 256f, 198f, 5f, cyan2, 0.34f);

                // Nebula halos under the gems.
                DrawGlow(px, n, 256f, 250f, 168f, pinkMain, 0.34f);
                DrawGlow(px, n, 114f, 322f, 100f, cyan2, 0.32f);
                DrawGlow(px, n, 398f, 326f, 104f, amber, 0.32f);
                DrawGlow(px, n, 424f, 358f, 14f, cyan2, 0.85f);

                // Side gems (behind the main gem), then the main gem: pink face, gloss blob, bold "1", gold ring.
                DrawHex(px, n, 114f, 322f, 58f, cyan2);
                DrawHex(px, n, 398f, 326f, 62f, amber);
                DrawHex(px, n, 256f, 250f, 108f, pinkMain);
                DrawGlow(px, n, 226f, 296f, 36f, new Color(1f, 1f, 1f, 1f), 0.25f);
                // Subtle inner white rim on the main gem.
                DrawRing(px, n, 256f, 250f, 94f, 3.5f, Color.white, 0.24f);
                FillRoundedRect(px, n, 268f, 242f, 13f, 54f, 9f, ink);
                FillRoundedRect(px, n, 244f, 280f, 20f, 12f, 9f, ink);
                DrawRing(px, n, 256f, 250f, 124f, 12f, gold, 1f);

                Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(IconPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Chainoku] icon generation skipped: " + e.Message);
                return null;
            }
        }

        private static void BlendPixel(Color[] px, int n, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= n || y >= n || a <= 0f) return;
            float k = Mathf.Clamp01(a);
            Color d = px[y * n + x];
            px[y * n + x] = new Color(Mathf.Lerp(d.r, c.r, k), Mathf.Lerp(d.g, c.g, k), Mathf.Lerp(d.b, c.b, k), 1f);
        }

        private static void DrawHex(Color[] px, int n, float cx, float cy, float r, Color c)
        {
            float halfW = 0.8660254f * r;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - halfW - 2));
            int x1 = Mathf.Min(n - 1, Mathf.CeilToInt(cx + halfW + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 2));
            int y1 = Mathf.Min(n - 1, Mathf.CeilToInt(cy + r + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx);
                    float dy = Mathf.Abs(y + 0.5f - cy);
                    float sd = Mathf.Max(dx - halfW, (dx + 1.7320508f * dy - 1.7320508f * r) * 0.5f);
                    float a = Mathf.Clamp01(0.5f - sd);
                    if (a > 0f) BlendPixel(px, n, x, y, c, a);
                }
            }
        }

        private static void DrawRing(Color[] px, int n, float cx, float cy, float radius, float thickness, Color c, float opacity = 1f)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - thickness - 2));
            int x1 = Mathf.Min(n - 1, Mathf.CeilToInt(cx + radius + thickness + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - thickness - 2));
            int y1 = Mathf.Min(n - 1, Mathf.CeilToInt(cy + radius + thickness + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float sd = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius) - thickness * 0.5f;
                    float a = Mathf.Clamp01(0.5f - sd) * opacity;
                    if (a > 0f) BlendPixel(px, n, x, y, c, a);
                }
            }
        }

        private static void DrawGlow(Color[] px, int n, float cx, float cy, float radius, Color c, float alpha)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 2));
            int x1 = Mathf.Min(n - 1, Mathf.CeilToInt(cx + radius + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 2));
            int y1 = Mathf.Min(n - 1, Mathf.CeilToInt(cy + radius + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float t = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / radius);
                    float a = alpha * t * t;
                    if (a > 0f) BlendPixel(px, n, x, y, c, a);
                }
            }
        }

        private static void FillRoundedRect(Color[] px, int n, float cx, float cy, float hw, float hh, float radius, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - hw - 2));
            int x1 = Mathf.Min(n - 1, Mathf.CeilToInt(cx + hw + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - hh - 2));
            int y1 = Mathf.Min(n - 1, Mathf.CeilToInt(cy + hh + 2));
            radius = Mathf.Min(radius, Mathf.Min(hw, hh));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - cx) - (hw - radius);
                    float qy = Mathf.Abs(y + 0.5f - cy) - (hh - radius);
                    float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                    float sd = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - sd);
                    if (a > 0f) BlendPixel(px, n, x, y, c, a);
                }
            }
        }
    }
}
