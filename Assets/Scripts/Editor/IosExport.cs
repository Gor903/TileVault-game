using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Tilevault.Game.Services;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Tilevault.Editor
{
    // Writes the Xcode project. TILEVAULT_IOS_SIMULATOR=1 targets the simulator with test ads;
    // without it, a device build that needs the live iOS ad IDs.
    public static class IosExport
    {
        public static void CIExport()
        {
            bool ok = false;
            try { ok = Export(); }
            catch (Exception e) { Debug.LogError($"[Tilevault] iOS export FAILED: {e}"); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Apply(bool simulator)
        {
            var ios = NamedBuildTarget.iOS;

            PlayerSettings.companyName = ReleaseSettings.CompanyName;
            PlayerSettings.productName = ReleaseSettings.ProductName;
            PlayerSettings.bundleVersion = ReleaseSettings.VersionName;
            PlayerSettings.SetApplicationIdentifier(ios, ReleaseSettings.ApplicationId);
            string build = Environment.GetEnvironmentVariable("TILEVAULT_IOS_BUILD");
            PlayerSettings.iOS.buildNumber = string.IsNullOrEmpty(build) ? "1" : build;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);

            EditorUserBuildSettings.development = false;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ReleaseSettings.ScenePath, true) };

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ReleaseSettings.IconPath);
            if (icon == null) throw new FileNotFoundException("the app icon is missing", ReleaseSettings.IconPath);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(ios))
            {
                var slots = PlayerSettings.GetPlatformIcons(ios, kind);
                foreach (var slot in slots)
                    for (int layer = 0; layer < slot.maxLayerCount; layer++) slot.SetTexture(icon, layer);
                PlayerSettings.SetPlatformIcons(ios, kind, slots);
            }

            AssetDatabase.SaveAssets();
        }

        static bool Export()
        {
            bool simulator = Environment.GetEnvironmentVariable("TILEVAULT_IOS_SIMULATOR") == "1";
            Apply(simulator);

            // Test IDs in a store build would earn nothing.
            if (!simulator && !AdIdsBuildStep.HasLiveIds(AdIds.Ios))
            {
                Debug.LogError($"[Tilevault] iOS export refused; set all of: {string.Join(", ", AdIds.Ios.RequiredVars)}");
                return false;
            }

            string output = Environment.GetEnvironmentVariable("TILEVAULT_IOS_OUTPUT");
            if (string.IsNullOrEmpty(output)) output = Path.Combine(ReleaseSettings.OutputDirectory, "ios");
            Directory.CreateDirectory(output);

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ReleaseSettings.ScenePath },
                locationPathName = output,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            });

            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"[Tilevault] iOS export {report.summary.result}, {report.summary.totalErrors} error(s): {output}");
            return ok && DeclareEncryption(output);
        }

        // The game only uses the system's HTTPS; without this key every upload waits for an answer by hand.
        static bool DeclareEncryption(string output)
        {
#if UNITY_IOS
            string path = Path.Combine(output, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(path);
            return true;
#else
            Debug.LogError("[Tilevault] launch Unity with -buildTarget iOS");
            return false;
#endif
        }
    }
}
