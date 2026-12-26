using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public class SOLoaderDashboard : EditorWindow
    {
        private const float typeWidth = 260.0f;
        private const float flagWidth = 62.0f;
        private const float stateWidth = 84.0f;
        private const float bytesWidth = 76.0f;
        private const float actionWidth = 108.0f;

        private Vector2 scroll;
        private bool showConfigAssets = true;
        private bool showLinkXml = true;
        private GUIStyle headerStyle;
        private List<string> requiredNamespaces = new List<string>();

        [MenuItem("Tools/ProjectLibrary/ScriptableObject/SO System Status", priority = 2)]
        private static void Open()
        {
            SOLoaderDashboard window = GetWindow<SOLoaderDashboard>();
            window.titleContent = new GUIContent("SO System");
            window.minSize = new Vector2(860.0f, 420.0f);
            window.Show();
        }

        private void OnEnable()
        {
            Rescan();
        }

        private void Rescan()
        {
            SOReserveValidator.Invalidate();
            SOPersistenceModel.Invalidate();
            requiredNamespaces = SOLinkXml.RequiredNamespaces();
        }

        private void OnGUI()
        {
            List<ScriptableObject> assets = LoadAssets();

            InitializeStyles();
            DrawToolbar(HasAnySavedData(assets));
            DrawLinkXmlSection();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawHeader();

            int staleCount = 0;
            int mismatchCount = 0;

            for (int i = 0; i < assets.Count; i++)
            {
                ISOLoaderState loader = assets[i] as ISOLoaderState;

                if (loader == null)
                {
                    continue;
                }

                if (loader.Savable == false && showConfigAssets == false)
                {
                    continue;
                }

                SOReserveStatus reserve = SOReserveValidator.Get(assets[i]);
                SOPersistenceReport report = SOPersistenceModel.Get(assets[i].GetType());

                if (loader.Savable && reserve != null && reserve.IsStale)
                {
                    staleCount++;
                }

                if (loader.Savable && report != null)
                {
                    mismatchCount += report.MismatchCount;
                }

                DrawRow(assets[i], loader, reserve, report);
            }

            EditorGUILayout.EndScrollView();
            DrawFooter(assets, staleCount, mismatchCount);
        }

        private void InitializeStyles()
        {
            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleLeft
                };
            }
        }

        private void DrawToolbar(bool hasAnySavedData)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70.0f)))
                {
                    Rescan();
                }

                showConfigAssets = GUILayout.Toggle(
                    showConfigAssets,
                    new GUIContent("Show non-savable", "Include assets whose Enable Saving is off."),
                    EditorStyles.toolbarButton,
                    GUILayout.Width(130.0f));

                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
                {
                    if (GUILayout.Button("Re-export stale reserves", EditorStyles.toolbarButton, GUILayout.Width(170.0f)))
                    {
                        ReExportStaleReserves();
                        Rescan();
                    }

                    if (GUILayout.Button("Update Link XML", EditorStyles.toolbarButton, GUILayout.Width(120.0f)))
                    {
                        SOLinkXml.UpdateLinkFile();
                        Rescan();
                    }
                }

                using (new EditorGUI.DisabledScope(hasAnySavedData == false))
                {
                    if (GUILayout.Button(
                        new GUIContent("Wipe All", "Delete the saved data of every savable asset and restore factory defaults."),
                        EditorStyles.toolbarButton,
                        GUILayout.Width(70.0f)))
                    {
                        WipeAllSavedData();
                    }
                }
            }
        }

        private static bool HasAnySavedData(List<ScriptableObject> assets)
        {
            for (int i = 0; i < assets.Count; i++)
            {
                if (assets[i] is ISOLoaderState loader && loader.Savable && PlayerPrefs.HasKey(loader.PrefsKey))
                {
                    return true;
                }
            }

            return false;
        }

        private void WipeAllSavedData()
        {
            bool shouldWipe = EditorUtility.DisplayDialog(
                "Wipe all saved data?",
                "This deletes the saved data of every savable SOLoader asset and restores their factory defaults. Asset values, reserve files and shipped config are not touched.",
                "Wipe All",
                "Cancel");

            if (shouldWipe == false)
            {
                return;
            }

            SOLoaderRegistry.DeleteSaveDataForAllLoaders();
            Rescan();

            Debug.Log("[SOLoader] Saved data wiped for every savable loader.");
        }

        private void DrawLinkXmlSection()
        {
            showLinkXml = EditorGUILayout.Foldout(showLinkXml, $"Stripping protection in {requiredNamespaces.Count} namespace(s)", true);
            if (showLinkXml)
            {
                EditorGUILayout.HelpBox("Builds automatically generate linker rules for loader types and their data in Library/SOLoader/link.xml. " +
                    string.Join(", ", requiredNamespaces), MessageType.Info);
            }
        }

        private void DrawHeader()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Type", headerStyle, GUILayout.Width(typeWidth));
                EditorGUILayout.LabelField("Saving", headerStyle, GUILayout.Width(flagWidth));
                EditorGUILayout.LabelField("Auto", headerStyle, GUILayout.Width(flagWidth));
                EditorGUILayout.LabelField("Reserve", headerStyle, GUILayout.Width(stateWidth));
                EditorGUILayout.LabelField("Members", headerStyle, GUILayout.Width(stateWidth));
                EditorGUILayout.LabelField("Saved", headerStyle, GUILayout.Width(bytesWidth));
                EditorGUILayout.LabelField(string.Empty, headerStyle, GUILayout.Width(actionWidth));
            }
        }

        private void DrawRow(ScriptableObject asset, ISOLoaderState loader, SOReserveStatus reserve, SOPersistenceReport report)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent(asset.name, asset.name), EditorStyles.linkLabel, GUILayout.Width(typeWidth)))
                {
                    Selection.activeObject = asset;
                    EditorGUIUtility.PingObject(asset);
                }

                DrawFlag(loader.Savable, "ON", "OFF", loader.Savable ? SOPersistenceStyles.savedColor : SOPersistenceStyles.disabledColor);
                DrawFlag(loader.AutoSave && loader.Savable, "ON", "OFF", loader.AutoSave && loader.Savable ? SOPersistenceStyles.savedColor : SOPersistenceStyles.disabledColor);
                DrawReserveCell(loader, reserve);
                DrawMembersCell(loader, report);
                DrawBytesCell(loader);
                DrawActionsCell(asset, loader);
            }
        }

        private void DrawFlag(bool state, string onText, string offText, Color color)
        {
            Rect rect = GUILayoutUtility.GetRect(flagWidth, 16.0f, GUILayout.Width(flagWidth));
            Rect pill = new Rect(rect.x, rect.y + 1.0f, flagWidth - 6.0f, 14.0f);
            SOPersistenceStyles.DrawPill(pill, state ? onText : offText, color, string.Empty);
        }

        private void DrawReserveCell(ISOLoaderState loader, SOReserveStatus reserve)
        {
            Rect rect = GUILayoutUtility.GetRect(stateWidth, 16.0f, GUILayout.Width(stateWidth));
            Rect pill = new Rect(rect.x, rect.y + 1.0f, stateWidth - 6.0f, 14.0f);

            if (loader.Savable == false)
            {
                SOPersistenceStyles.DrawPill(pill, "N/A", SOPersistenceStyles.disabledColor, "Saving is off, so no reserve is needed.");
                return;
            }

            if (reserve == null || reserve.HasReserve == false)
            {
                SOPersistenceStyles.DrawPill(pill, "MISSING", SOPersistenceStyles.mismatchColor, "No reserve file. Defaults come from the asset only.");
                return;
            }

            if (reserve.IsStale)
            {
                SOPersistenceStyles.DrawPill(
                    pill,
                    "STALE",
                    SOPersistenceStyles.mismatchColor,
                    $"Missing keys: {string.Join(", ", reserve.MissingKeys)}\nObsolete keys: {string.Join(", ", reserve.ObsoleteKeys)}");
                return;
            }

            SOPersistenceStyles.DrawPill(pill, "IN SYNC", SOPersistenceStyles.savedColor, "Reserve matches the asset's persisted members.");
        }

        private void DrawMembersCell(ISOLoaderState loader, SOPersistenceReport report)
        {
            Rect rect = GUILayoutUtility.GetRect(stateWidth, 16.0f, GUILayout.Width(stateWidth));
            Rect pill = new Rect(rect.x, rect.y + 1.0f, stateWidth - 6.0f, 14.0f);

            if (report == null)
            {
                SOPersistenceStyles.DrawPill(pill, "-", SOPersistenceStyles.disabledColor, string.Empty);
                return;
            }

            if (loader.Savable == false)
            {
                SOPersistenceStyles.DrawPill(pill, $"0/{report.Members.Count}", SOPersistenceStyles.disabledColor, "Saving is off for this asset.");
                return;
            }

            if (report.MismatchCount > 0)
            {
                SOPersistenceStyles.DrawPill(
                    pill,
                    $"{report.MismatchCount} FIX ME",
                    SOPersistenceStyles.mismatchColor,
                    "Members written to the save that can never be read back. Open the asset for the exact fix.");
                return;
            }

            SOPersistenceStyles.DrawPill(
                pill,
                $"{report.SavedCount}/{report.Members.Count}",
                SOPersistenceStyles.savedColor,
                "Persisted members out of all inspectable members.");
        }

        private void DrawBytesCell(ISOLoaderState loader)
        {
            string text = "-";

            if (loader.Savable && PlayerPrefs.HasKey(loader.PrefsKey))
            {
                text = $"{SOLoaderRegistry.SavedDataBytes(loader):N0} B";
            }

            EditorGUILayout.LabelField(text, EditorStyles.miniLabel, GUILayout.Width(bytesWidth));
        }

        private void DrawActionsCell(ScriptableObject asset, ISOLoaderState loader)
        {
            bool hasSavedData = loader.Savable && PlayerPrefs.HasKey(loader.PrefsKey);

            using (new EditorGUI.DisabledScope(hasSavedData == false))
            {
                if (GUILayout.Button(new GUIContent("Wipe", "Delete this asset's saved data and restore its defaults."), EditorStyles.miniButton, GUILayout.Width(actionWidth)))
                {
                    loader.ManualDeleteData();
                    EditorUtility.SetDirty(asset);
                }
            }
        }

        private void DrawFooter(List<ScriptableObject> assets, int staleCount, int mismatchCount)
        {
            string message = $"{assets.Count} SOLoader asset(s). {staleCount} stale reserve(s), {mismatchCount} member mismatch(es).";

            if (staleCount == 0 && mismatchCount == 0)
            {
                EditorGUILayout.HelpBox(message, MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(message, MessageType.Warning);
        }

        private void ReExportStaleReserves()
        {
            bool shouldExport = EditorUtility.DisplayDialog(
                "Re-export stale reserves?",
                "This overwrites every stale reserve JSON with the current inspector values of its asset. Make sure those values are the defaults you want to ship.",
                "Re-export",
                "Cancel");

            if (shouldExport == false)
            {
                return;
            }

            List<ScriptableObject> assets = LoadAssets();
            int exported = 0;

            for (int i = 0; i < assets.Count; i++)
            {
                ISOLoaderState loader = assets[i] as ISOLoaderState;

                if (loader == null || loader.Savable == false)
                {
                    continue;
                }

                SOReserveStatus reserve = SOReserveValidator.Get(assets[i]);

                if (reserve != null && reserve.HasReserve && reserve.IsStale == false)
                {
                    continue;
                }

                loader.SaveReserveData();
                exported++;
            }

            SOReserveValidator.Invalidate();
            Debug.Log($"[SOLoader] Re-exported {exported} reserve file(s).");
        }

        private static List<ScriptableObject> LoadAssets()
        {
            List<ScriptableObject> result = new List<ScriptableObject>();
            Object[] loaded = Resources.LoadAll(SOProps.folderName, typeof(ScriptableObject));

            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] is ScriptableObject asset && asset is ISOLoaderState)
                {
                    result.Add(asset);
                }
            }

            result.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            return result;
        }
    }
}
