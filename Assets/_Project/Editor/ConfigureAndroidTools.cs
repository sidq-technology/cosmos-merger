using System;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

public static class ConfigureAndroidTools
{
    public static void Apply()
    {
        string jdk = @"D:\Dev\android_app\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK";
        string sdk = @"D:\Dev\android_app\Editor\Data\PlaybackEngines\AndroidPlayer\SDK";
        string ndk = @"D:\Dev\android_app\Editor\Data\PlaybackEngines\AndroidPlayer\NDK";

        AndroidExternalToolsSettings.jdkRootPath = jdk;
        AndroidExternalToolsSettings.sdkRootPath = sdk;
        AndroidExternalToolsSettings.ndkRootPath = ndk;

        Debug.Log($"[ConfigureAndroidTools] JDK={AndroidExternalToolsSettings.jdkRootPath} SDK={AndroidExternalToolsSettings.sdkRootPath} NDK={AndroidExternalToolsSettings.ndkRootPath}");
        EditorApplication.Exit(0);
    }

    public static void ResolveMdr()
    {
        var androidTarget = UnityEditor.Build.NamedBuildTarget.Android;
        var defines = PlayerSettings.GetScriptingDefineSymbols(androidTarget);
        if (!defines.Contains("LEVELPLAY_DEPENDENCIES_INSTALLED"))
        {
            defines = string.IsNullOrEmpty(defines)
                ? "LEVELPLAY_DEPENDENCIES_INSTALLED"
                : defines + ";LEVELPLAY_DEPENDENCIES_INSTALLED";
            PlayerSettings.SetScriptingDefineSymbols(androidTarget, defines);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var resolverType = Type.GetType("GooglePlayServices.PlayServicesResolver, Google.IOSResolver")
                           ?? Type.GetType("GooglePlayServices.PlayServicesResolver, Google.JarResolver");
        if (resolverType == null)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                resolverType = asm.GetType("GooglePlayServices.PlayServicesResolver");
                if (resolverType != null) break;
            }
        }

        if (resolverType == null)
        {
            Debug.LogError("[ConfigureAndroidTools] PlayServicesResolver type not found.");
            EditorApplication.Exit(1);
            return;
        }

        var resolveSync = resolverType.GetMethod("ResolveSync",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
            null,
            new[] { typeof(bool) },
            null);

        if (resolveSync != null)
        {
            bool ok = (bool)resolveSync.Invoke(null, new object[] { true });
            Debug.Log($"[ConfigureAndroidTools] PlayServicesResolver.ResolveSync(true) -> {ok}");
        }
        else
        {
            var resolve = resolverType.GetMethod("Resolve", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            resolve?.Invoke(null, null);
            Debug.Log("[ConfigureAndroidTools] PlayServicesResolver.Resolve() invoked.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorApplication.Exit(0);
    }
}
