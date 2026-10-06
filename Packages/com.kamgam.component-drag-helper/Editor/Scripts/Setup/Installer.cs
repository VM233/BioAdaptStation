using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
#endif
namespace Kamgam.ComponentDragHelper
{
    public class Installer
#if UNITY_EDITOR
        : IActiveBuildTargetChanged
#endif
    {
        public const string AssetName = "Component Drag Helper";
        public const string Version = "1.0.4";
        public const string Define = "KAMGAM_COMPONENT_DRAG_HELPER";
        public const string ManualUrl = "https://kamgam.com/unity/ComponentDragHelperManual.pdf";
        public const string AssetLink = "https://kamgam.com/unity-assets/component-drag-helper-359380";

        static void showWelcomeMessage()
        {
            bool openManual = EditorUtility.DisplayDialog(
                    AssetName,
                    "Thank you for installing (or updating) " + AssetName + ".\n\n" +
                    "Please start by reading the manual.\n\n" +
                    "If you can find the time I would appreciate your feedback in the form of a review.\n\n" +
                    "Examples are in the package (see Samples in the Package Manager).",
                    "Open manual (recommended)", "Skip"
                    );

            if (openManual)
                OpenManual();
        }

        public static Version GetVersion() => new Version(Version);

#if UNITY_EDITOR
        [UnityEditor.Callbacks.DidReloadScripts(998001)]
        public static void InstallIfNeeded()
        {
            bool versionChanged = VersionHelper.UpgradeVersion(GetVersion, out Version oldVersion, out Version newVersion);
            if (versionChanged)
            {
                if (versionChanged)
                {
                    Debug.Log(AssetName + " version changed from " + oldVersion + " to " + newVersion);

                    if (AddDefineSymbol())
                    {
                        CrossCompileCallbacks.RegisterCallback(showWelcomeMessage);
                    }
                    else
                    {
                        showWelcomeMessage();
                    }
                }
            }
        }

        public int callbackOrder => 0;

        public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget)
        {
            // Debug.Log($"Build target changed from {previousTarget} to {newTarget}. Refreshing define symbols.");
            AddDefineSymbol();
        }

        [MenuItem("Tools/" + AssetName + "/Settings", priority = 401)]
        private static void OpenSettings()
        {
            SettingsService.OpenProjectSettings("Project/" + Installer.AssetName);
        }
        
        [MenuItem("Tools/" + AssetName + "/Debug/Add Defines", priority = 501)]
        private static void AddDefineSymbolMenu()
        {
            AddDefineSymbol();
        }

        private static bool AddDefineSymbol()
        {
            bool didChange = false;

            foreach (BuildTargetGroup targetGroup in System.Enum.GetValues(typeof(BuildTargetGroup)))
            {
                if (isObsolete(targetGroup))
                    continue;
				
				if (targetGroup == BuildTargetGroup.Unknown)
					continue;

#if UNITY_2023_1_OR_NEWER
				string currentDefineSymbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(targetGroup));
#else
				string currentDefineSymbols = PlayerSettings.GetScriptingDefineSymbolsForGroup(targetGroup);
#endif

				if (currentDefineSymbols.Contains(Define))
					continue;

#if UNITY_2023_1_OR_NEWER
				PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(targetGroup), currentDefineSymbols + ";" + Define);
#else
				PlayerSettings.SetScriptingDefineSymbolsForGroup(targetGroup, currentDefineSymbols + ";" + Define);
#endif
				// Logger.LogMessage($"{Define} symbol has been added for {targetGroup}.");

				didChange = true;
			}

            return didChange;
        }

        [MenuItem("Tools/" + AssetName + "/Debug/Remove Defines", priority = 502)]
        private static void RemoveDefineSymbol()
        {
            foreach (BuildTargetGroup targetGroup in System.Enum.GetValues(typeof(BuildTargetGroup)))
            {
                if (isObsolete(targetGroup))
                    continue;

#if UNITY_2023_1_OR_NEWER
				string currentDefineSymbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(targetGroup));
#else
				string currentDefineSymbols = PlayerSettings.GetScriptingDefineSymbolsForGroup(targetGroup);
#endif

				if (currentDefineSymbols.Contains(Define))
				{
					currentDefineSymbols = currentDefineSymbols.Replace(";" + Define, "");
#if UNITY_2023_1_OR_NEWER
					PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(targetGroup), currentDefineSymbols);
#else
					PlayerSettings.SetScriptingDefineSymbolsForGroup(targetGroup, currentDefineSymbols);
#endif
					// Debug.Log($"{Define} symbol has been removed for {targetGroup}.");
				}

            }
        }
		
		private static bool isObsolete(Enum value)
		{
			var fi = value.GetType().GetField(value.ToString());
			var attributes = (ObsoleteAttribute[]) fi.GetCustomAttributes(typeof(ObsoleteAttribute), inherit: false);
			return (attributes != null && attributes.Length > 0);
		}

        [MenuItem("Tools/" + AssetName + "/Manual", priority = 101)]
        public static void OpenManual()
        {
            Application.OpenURL(ManualUrl);
        }

        [MenuItem("Tools/" + AssetName + "/Tips and Tricks", priority = 103)]
        public static void Hints()
        {
            bool openAManual = EditorUtility.DisplayDialog("Some useful tips",
                "Hold ALT to copy components instead of moving them.\n\n" +
                "Read the manual ;)"
                , "Open Manual", "Close");
            
            if(openAManual)
                OpenManual();
        }

        [MenuItem("Tools/" + AssetName + "/Please leave a review :-)", priority = 510)]
        public static void LeaveReview()
        {
            Application.OpenURL(AssetLink);
        }

        [MenuItem("Tools/" + AssetName + "/More Assets by KAMGAM", priority = 511)]
        public static void MoreAssets()
        {
            Application.OpenURL("https://kamgam.com/unity-assets?ref=asset");
        }

        [MenuItem("Tools/" + AssetName + "/Version " + Version, priority = 512)]
        public static void LogVersion()
        {
            Debug.Log(AssetName + " v" + Version + ", Unity: " + Application.unityVersion);
        }
#endif
    }
}