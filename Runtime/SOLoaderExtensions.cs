using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Project.Tools.SOHelp
{
    public static class SOLoaderExtensions
    {
        public static string GetFileNameWithoutExtension(this string fullPath)
        {
            return Path.GetFileNameWithoutExtension(fullPath);
        }

        public static void ResetFieldsRecursively(this object target, object defaultObject)
        {
            if (target == null || defaultObject == null)
            {
                return;
            }

            SOLoaderJsonUtility.TryPopulate(SOLoaderJsonUtility.ToJson(defaultObject), target);
        }

#if UNITY_EDITOR
        public static void SelectReserveFile(this string fullPath)
        {
            if (File.Exists(fullPath) == false)
            {
                Debug.LogWarning($"File not found: {fullPath}");
                return;
            }

            AssetDatabase.Refresh();

            string assetPath = "Assets" + fullPath.Substring(Application.dataPath.Length);
            assetPath = assetPath.Replace("\\", "/");
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);

            if (asset != null)
            {
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            }
            else
            {
                Debug.LogWarning($"File found but could not be loaded: {assetPath}");
            }
        }
#endif
    }
}
