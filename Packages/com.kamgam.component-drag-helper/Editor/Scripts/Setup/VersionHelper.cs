#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kamgam.ComponentDragHelper
{
    public static class VersionHelper
    {
        public static string VersionFileName = "." + typeof(VersionHelper).FullName + ".txt";
        public static Version DefaultVersion = new Version(0, 0, 0, 1);

        public delegate bool UpgradeVersionDelegate(Version oldVersion, Version newVersion);

        public static Version Parse(string version)
        {
            if (string.IsNullOrEmpty(version))
                return DefaultVersion;

            if (Version.TryParse(version, out var versionObj))
                return versionObj;
            else
                return VersionHelper.DefaultVersion;
        }

        /// <summary>
        /// Returns false if upgrading was not necessary, True otherwise.
        /// </summary>
        /// <param name="getVersionFunc">Change this to return the version of the software.<br />
        /// This is a separate method because your version may be stored in another class or a file.<br />
        /// The return value if this is compared against the install version marker.</param>
        /// <param name="upgradeVersionFunc">Use this to execute some custom code before upgrading
        /// the installed version info. If this returns false then the installed version will NOT be changed.</param>
        /// <returns></returns>
        public static bool UpgradeVersion(Func<Version> getVersionFunc, UpgradeVersionDelegate upgradeVersionFunc = null)
        {
            return UpgradeVersion(getVersionFunc, out _, out _, upgradeVersionFunc);
        }

        /// <summary>
        /// Returns false if upgrading was not necessary, True otherwise.<br />
        /// Upgrades the version number only if the version info file path is valid. Otherwise it will abort.
        /// </summary>
        /// <param name="getVersionFunc">Change this to return the version of the software.<br />
        /// This is a separate method because your version may be stored in another class or a file.<br />
        /// The return value if this is compared against the install version marker.</param>
        /// <param name="oldVersion"></param>
        /// <param name="newVersion"></param>
        /// <param name="upgradeVersionFunc">Use this to execute some custom code before upgrading
        /// the installed version info. If this returns false then the installed version will NOT be changed.</param>
        /// <returns>Returns false if upgrading was not necessary (or impossible). Returns true if an upgrade is needed (and possible).</returns>
        public static bool UpgradeVersion(Func<Version> getVersionFunc, out Version oldVersion, out Version newVersion, UpgradeVersionDelegate upgradeVersionFunc = null)
        {
            oldVersion = GetInstalledVersion();
            newVersion = getVersionFunc();

            // Notice: this also cover downgrades.
            if (oldVersion != newVersion)
            {
                if (upgradeVersionFunc != null)
                {
                    bool upgradeSucceeded = upgradeVersionFunc(oldVersion, newVersion);
                    if (upgradeSucceeded)
                        SetInstalledVersion(newVersion);
                    return upgradeSucceeded;
                }
                else
                {
                    SetInstalledVersion(newVersion);
                }
                return true;
            }

            return false;
        }

        public static void SetInstalledVersion(Version version)
        {
            if (version == null)
                return;

            var settings = ComponentDraggerSettings.instance;
            
            string versionString = version.ToString();
            settings.InstalledVersion = versionString;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        public static Version GetInstalledVersion()
        {
            string version = ComponentDraggerSettings.instance.InstalledVersion;
            return Parse(version);
        }
    }
}
#endif