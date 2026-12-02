using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using CosmosMerge.Core;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace CosmosMerge.Editor
{
    /// <summary>
    /// CI/Release automation & Android Gradle manifest post-processor:
    /// - Enforces android:allowBackup="false" in generated AndroidManifest.xml
    /// - Validates campaign mass-budget solvability across all 30 levels
    /// - Builds signed release AAB/APK with env-injected LevelPlay credentials, unique versionCode, clean-tree check, and commit SHA artifact naming.
    /// </summary>
    public class ReleaseBuildTools : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 999;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // Patch both unityLibrary and launcher manifests if present so PlayerPrefs/VIP progress never auto-backups to Google Drive
            string[] candidates =
            {
                Path.Combine(path, "src", "main", "AndroidManifest.xml"),
                Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml")
            };

            foreach (string manifestPath in candidates)
            {
                if (!File.Exists(manifestPath)) continue;
                string xml = File.ReadAllText(manifestPath);
                string updated = PatchAllowBackupFalse(xml);
                if (updated != xml)
                {
                    File.WriteAllText(manifestPath, updated);
                    Debug.Log($"[ReleaseBuildTools] Enforced android:allowBackup=\"false\" in {manifestPath}");
                }
            }
        }

        public static string PatchAllowBackupFalse(string manifestXml)
        {
            if (string.IsNullOrEmpty(manifestXml)) return manifestXml;
            if (!manifestXml.Contains("<application")) return manifestXml;

            if (Regex.IsMatch(manifestXml, @"android:allowBackup\s*="))
                manifestXml = Regex.Replace(manifestXml, @"android:allowBackup\s*=\s*""[^""]*""", "android:allowBackup=\"false\"");
            else
                manifestXml = manifestXml.Replace("<application", "<application android:allowBackup=\"false\"");

            return manifestXml;
        }

        [MenuItem("CosmosMerge/Validate Campaign Mass Budgets")]
        public static void ValidateCampaignMassBudgetMenu()
        {
            var failures = FindMassBudgetFailures();
            if (failures.Count == 0)
            {
                Debug.Log("[ReleaseBuildTools] All 30 campaign levels passed mass-budget solvability checks!");
            }
            else
            {
                foreach (var f in failures) Debug.LogError(f);
            }
        }

        public static List<string> FindMassBudgetFailures()
        {
            var failures = new List<string>();
            var levels = LevelConfig.BuildDefaultCampaignLevels();
            foreach (var lvl in levels)
            {
                if (lvl.maxDrops <= 0) continue;
                int req = LevelConfig.RequiredMassForLevel(lvl);
                int maxMass = LevelConfig.MaxObtainableMass(lvl);
                float expMass = LevelConfig.ExpectedObtainableMass(lvl);

                if (maxMass < req)
                    failures.Add($"L{lvl.levelNumber} ({lvl.levelTitle}): maxObtainableMass={maxMass} < required={req}");
                if (expMass < req * 1.05f)
                    failures.Add($"L{lvl.levelNumber} ({lvl.levelTitle}): expectedMass={expMass:F1} < 1.05 * required ({req * 1.05f:F1})");
            }
            return failures;
        }

        public static void BuildAndroidRelease()
        {
            bool allowDirty = HasArg("-allowDirty");
            if (!allowDirty && !IsGitTreeClean(out string dirtyOutput))
                throw new InvalidOperationException($"[ReleaseBuildTools] Refusing release build from dirty git tree:\n{dirtyOutput}");

            var massFailures = FindMassBudgetFailures();
            if (massFailures.Count > 0)
                throw new InvalidOperationException("[ReleaseBuildTools] Level mass-budget validation failed:\n" + string.Join("\n", massFailures));

            string appKey = RequireEnv("LEVELPLAY_APP_KEY", "REPLACE_WITH_LEVELPLAY_APP_KEY");
            string rewId = RequireEnv("LEVELPLAY_REWARDED_ID", "REPLACE_WITH_REWARDED_UNIT_ID");
            string intId = RequireEnv("LEVELPLAY_INTERSTITIAL_ID", "REPLACE_WITH_INTERSTITIAL_UNIT_ID");
            string banId = RequireEnv("LEVELPLAY_BANNER_ID", "REPLACE_WITH_BANNER_UNIT_ID");

            string ksPath = RequireEnv("ANDROID_KEYSTORE_PATH", string.Empty);
            string ksPass = RequireEnv("ANDROID_KEYSTORE_PASS", string.Empty);
            string aliasName = RequireEnv("ANDROID_KEY_ALIAS", string.Empty);
            string aliasPass = RequireEnv("ANDROID_KEY_PASS", string.Empty);
            if (!File.Exists(ksPath))
                throw new FileNotFoundException($"[ReleaseBuildTools] Release keystore not found at '{ksPath}'.");

            string verName = Environment.GetEnvironmentVariable("BUILD_VERSION_NAME");
            if (string.IsNullOrWhiteSpace(verName)) verName = PlayerSettings.bundleVersion;
            int verCode = int.TryParse(Environment.GetEnvironmentVariable("BUILD_VERSION_CODE"), out int parsed) && parsed > 0
                ? parsed
                : PlayerSettings.Android.bundleVersionCode + 1;

            string gitSha = RunGit("rev-parse --short HEAD");
            if (string.IsNullOrWhiteSpace(gitSha)) gitSha = "nogit";

            bool buildApk = string.Equals(Environment.GetEnvironmentVariable("BUILD_FORMAT"), "apk", StringComparison.OrdinalIgnoreCase);
            string ext = buildApk ? "apk" : "aab";
            string outPath = $"Builds/CosmosMerge-v{verName}-b{verCode}-{gitSha}.{ext}";

            Directory.CreateDirectory("Builds");
            WriteAdRuntimeConfig(appKey, rewId, intId, banId);

            try
            {
                PlayerSettings.bundleVersion = verName;
                PlayerSettings.Android.bundleVersionCode = verCode;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
                PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Master);
                PlayerSettings.Android.minifyRelease = true;
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = aliasName;
                PlayerSettings.Android.keyaliasPass = aliasPass;
                EditorUserBuildSettings.buildAppBundle = !buildApk;

                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                    locationPathName = outPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.StrictMode
                };

                AssetDatabase.Refresh();
                BuildReport report = BuildPipeline.BuildPlayer(opts);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception($"[ReleaseBuildTools] Android release build failed: {report.summary.result}");

                Debug.Log($"[ReleaseBuildTools] Signed release artifact created: {outPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            finally
            {
                CleanupAdRuntimeConfig();
            }
        }

        private static void WriteAdRuntimeConfig(string appKey, string rewId, string intId, string banId)
        {
            string dir = Path.Combine("Assets", "_Project", "Resources", "Config");
            Directory.CreateDirectory(dir);
            string json = JsonUtility.ToJson(new AdCfg { appKey = appKey, rewardedAdUnitId = rewId, interstitialAdUnitId = intId, bannerAdUnitId = banId }, true);
            File.WriteAllText(Path.Combine(dir, "AdRuntimeConfig.json"), json);
        }

        private static void CleanupAdRuntimeConfig()
        {
            string jsonPath = Path.Combine("Assets", "_Project", "Resources", "Config", "AdRuntimeConfig.json");
            string metaPath = jsonPath + ".meta";
            if (File.Exists(jsonPath)) File.Delete(jsonPath);
            if (File.Exists(metaPath)) File.Delete(metaPath);
        }

        private static string RequireEnv(string key, string forbiddenPlaceholder)
        {
            string val = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrWhiteSpace(val) || (!string.IsNullOrEmpty(forbiddenPlaceholder) && val.Contains(forbiddenPlaceholder)))
                throw new InvalidOperationException($"[ReleaseBuildTools] Missing or placeholder environment variable '{key}'.");
            return val.Trim();
        }

        private static bool HasArg(string flag)
        {
            foreach (string arg in Environment.GetCommandLineArgs())
                if (string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static bool IsGitTreeClean(out string status)
        {
            status = RunGit("status --porcelain");
            return string.IsNullOrWhiteSpace(status);
        }

        private static string RunGit(string args)
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("git", args)
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                if (p == null) return string.Empty;
                string output = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(3000);
                return output;
            }
            catch
            {
                return string.Empty;
            }
        }

        [Serializable]
        private class AdCfg
        {
            public string appKey;
            public string rewardedAdUnitId;
            public string interstitialAdUnitId;
            public string bannerAdUnitId;
        }
    }
}
