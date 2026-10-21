using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SnowSense.Editor
{
    public static class OpenXRPreload
    {
        public static void Register()
        {
            Type settingsType = Type.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings, Unity.XR.OpenXR.Editor");
            if (settingsType == null) throw new InvalidOperationException("OpenXR editor package settings type is unavailable.");
            MethodInfo factory = settingsType.GetMethod("GetOrCreateInstance", BindingFlags.Public | BindingFlags.Static);
            UnityEngine.Object settings = factory?.Invoke(null, null) as UnityEngine.Object;
            if (settings == null) throw new InvalidOperationException("Could not create OpenXR package settings.");
            EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4", settings, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Registered OpenXR package settings for build.");
        }
    }
}
