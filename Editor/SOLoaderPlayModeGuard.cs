using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    [InitializeOnLoad]
    public static class SOLoaderPlayModeGuard
    {
        private const string menuPath = "Tools/ProjectLibrary/ScriptableObject/Restore Assets After Play Mode";
        private const string prefsKey = "SOLoader_RestoreAssetsAfterPlayMode";
        private const string snapshotPathsKey = "SOLoader_PlayModeSnapshotPaths";
        private const string snapshotKeyPrefix = "SOLoader_PlayModeSnapshot_";
        private const char pathSeparator = '\n';

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(prefsKey, true);
            set => EditorPrefs.SetBool(prefsKey, value);
        }

        static SOLoaderPlayModeGuard()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem(menuPath, priority = 3)]
        private static void Toggle()
        {
            IsEnabled = IsEnabled == false;
        }

        [MenuItem(menuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(menuPath, IsEnabled);
            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (IsEnabled == false)
            {
                ClearSnapshots();
                return;
            }

            if (change == PlayModeStateChange.ExitingEditMode)
            {
                Capture();
                return;
            }

            if (change == PlayModeStateChange.EnteredEditMode)
            {
                Restore();
            }
        }

        private static void Capture()
        {
            ClearSnapshots();
            Object[] assets = Resources.LoadAll(SOProps.folderName, typeof(ScriptableObject));
            List<string> paths = new List<string>();

            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is ISOLoaderState == false)
                {
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(assets[i]);

                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                SessionState.SetString(snapshotKeyPrefix + path, EditorJsonUtility.ToJson(assets[i]));
                paths.Add(path);
            }

            SessionState.SetString(snapshotPathsKey, string.Join(pathSeparator.ToString(), paths));
        }

        private static void Restore()
        {
            string[] paths = ReadSnapshotPaths();

            if (paths.Length == 0)
            {
                return;
            }

            int restored = 0;

            for (int i = 0; i < paths.Length; i++)
            {
                string snapshot = SessionState.GetString(snapshotKeyPrefix + paths[i], string.Empty);

                if (string.IsNullOrEmpty(snapshot))
                {
                    continue;
                }

                ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(paths[i]);

                if (asset == null)
                {
                    continue;
                }

                string current = EditorJsonUtility.ToJson(asset);

                if (current == snapshot)
                {
                    continue;
                }

                EditorJsonUtility.FromJsonOverwrite(snapshot, asset);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                restored++;
            }

            ClearSnapshots();

            if (restored == 0)
            {
                return;
            }

            SOReserveValidator.Invalidate();
            Debug.Log($"[SOLoader] Restored {restored} SOLoader asset(s) to their pre-play-mode values. Toggle this in {menuPath}.");
        }

        private static string[] ReadSnapshotPaths()
        {
            string joined = SessionState.GetString(snapshotPathsKey, string.Empty);

            if (string.IsNullOrEmpty(joined))
            {
                return new string[0];
            }

            return joined.Split(pathSeparator);
        }

        private static void ClearSnapshots()
        {
            string[] paths = ReadSnapshotPaths();

            for (int i = 0; i < paths.Length; i++)
            {
                SessionState.EraseString(snapshotKeyPrefix + paths[i]);
            }

            SessionState.EraseString(snapshotPathsKey);
        }
    }
}
