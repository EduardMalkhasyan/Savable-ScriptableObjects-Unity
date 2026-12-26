using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using UnityEngine;
#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace Project.Tools.SOHelp
{
    public class SOLoader<T> : ScriptableObject, ISOLoaderState where T : ScriptableObject
    {
        private static T value;
        private static string factoryJson;
        private static string lastWrittenJson;
        private static bool isLoading;
        private static bool saveBlocked;
        private static int loadedGeneration = -1;

        private static string fullName => typeof(T).FullName;
        private static string pathWithFullName => SOProps.AssetResourcePath(fullName);
        private static string pathWithReserveFullName => SOProps.ReserveResourcePath(fullName);
        private static string fullReservePath => SOProps.ReserveFilePath(fullName);
        private static string prefsKeyStatic => SOProps.PrefsKey(fullName);

#if UNITY_EDITOR && ODIN_INSPECTOR
        [JsonIgnore] private float savedDataViewWidth;
#endif

#if ODIN_INSPECTOR
        private const string controlGroup = "Control";
        private const string settingsGroup = controlGroup + "/Settings";
        private const string savedDataGroup = controlGroup + "/Saved Data";
        private const string savedDataActionsGroup = savedDataGroup + "/Actions";
        private const string savedDataPreviewGroup = controlGroup + "/Saved JSON Preview";
        private const string reserveDataGroup = controlGroup + "/Reserve Data (Protected)";

        [FoldoutGroup(controlGroup, expanded: true, order: -98)]
        [BoxGroup(settingsGroup, ShowLabel = false)]
        [LabelText("Enable Saving")]
        [PropertyTooltip("Allow this settings asset to persist data in PlayerPrefs.")]
#endif
        [SerializeField, JsonIgnore] private bool savable = true;

#if ODIN_INSPECTOR
        [ShowIf(nameof(savable))]
        [BoxGroup(settingsGroup)]
        [LabelText("Auto Save")]
        [PropertyTooltip("Queue a save whenever this singleton is accessed. The write happens at the end of the frame, after your mutations, and only when the data actually changed.")]
#endif
        [SerializeField, JsonIgnore] private bool autoSave = false;

#if ODIN_INSPECTOR
        [ShowIf(nameof(savable))]
        [BoxGroup(settingsGroup)]
        [LabelText("Debug Logs")]
        [PropertyTooltip("Log save, load, reset, and reserve operations to the Console.")]
#endif
        [SerializeField, JsonIgnore] private bool debug = false;

        [SerializeField, HideInInspector, JsonIgnore] private int schemaVersion;
        [System.NonSerialized] private bool isLegacyImportPending;

        [JsonProperty("__schema")]
        public int SchemaVersion
        {
            get => schemaVersion;
            private set => schemaVersion = value;
        }

        [JsonIgnore] public bool Savable => savable;
        [JsonIgnore] public bool AutoSave => autoSave;
        [JsonIgnore] public string PrefsKey => prefsKeyStatic;
        [JsonIgnore] public string TypeFullName => fullName;
        [JsonIgnore] public bool IsAutoSaveAndSavable => autoSave && savable;

        protected virtual int CurrentSchemaVersion => 0;

        protected virtual string LegacyPrefsKey => null;

        string ISOLoaderState.LegacyPrefsKey => LegacyPrefsKey;

        protected virtual void MigrateSavedPayload(JObject payload, int fromVersion)
        {
        }

        public static T Value
        {
            get
            {
                if (value == null || loadedGeneration != SOLoaderRegistry.Generation)
                {
                    Load();
                }

                if (Application.isPlaying && value is SOLoader<T> loader && loader.savable && loader.autoSave)
                {
                    SOLoaderRegistry.MarkDirty(loader);
                }

                return value;
            }
        }

        public static T Reload()
        {
            loadedGeneration = -1;
            Load();
            return value;
        }

        private static void Load()
        {
            if (isLoading)
            {
                return;
            }

            isLoading = true;

            try
            {
                loadedGeneration = SOLoaderRegistry.Generation;
                saveBlocked = false;
                T asset = Resources.Load<T>(pathWithFullName);

                if (asset == null)
                {
                    value = null;
                    Debug.LogError($"[SOLoader] Missing asset at Resources/{pathWithFullName}. Run Tools/ProjectLibrary/ScriptableObject/CreateSOs.");
                    return;
                }

                value = asset;

                SOLoader<T> loader = asset as SOLoader<T>;

                if (loader == null)
                {
                    return;
                }

                bool reset = string.IsNullOrEmpty(factoryJson) == false;
                if (reset == false)
                {
                    factoryJson = SOLoaderJsonUtility.ToJson(asset);
                }

                loader.schemaVersion = loader.CurrentSchemaVersion;
                SOLoaderRegistry.Register(loader);
                lastWrittenJson = null;

                if (loader.savable == false)
                {
                    return;
                }

                if (reset)
                {
                    SOLoaderJsonUtility.TryPopulate(factoryJson, loader);
                }

                loader.ApplyReserveLayer();
                loader.schemaVersion = loader.CurrentSchemaVersion;
                loader.ApplySavedLayer();
                lastWrittenJson = SOLoaderJsonUtility.ToJson(loader);
            }
            finally
            {
                isLoading = false;
            }
        }

        private void ApplyReserveLayer()
        {
            TextAsset reserveFile = Resources.Load<TextAsset>(pathWithReserveFullName);

            if (reserveFile == null)
            {
                LogDebug($"[SOLoader] No reserve file at Resources/{pathWithReserveFullName}. Asset values are used as defaults.");
                return;
            }

            if (SOLoaderJsonUtility.TryPopulate(reserveFile.text, this))
            {
                LogDebug($"[SOLoader] Applied reserve defaults for {fullName}.");
            }
        }

        private void ApplySavedLayer()
        {
            string json = ReadSavedJson();

            if (json == null)
            {
                return;
            }

            if (SOLoaderJsonUtility.TryParse(json, out JObject payload) == false)
            {
                saveBlocked = true;
                Debug.LogWarning($"[SOLoader] Invalid JSON for {fullName}. Defaults are used and the stored save is protected.");
                return;
            }

            int savedVersion = 0;
            if (payload.TryGetValue(SOProps.schemaKey, out JToken version) &&
                (version.Type != JTokenType.Integer || int.TryParse(version.ToString(), out savedVersion) == false ||
                 savedVersion < 0 || savedVersion > CurrentSchemaVersion))
            {
                saveBlocked = true;
                Debug.LogWarning($"[SOLoader] Unsupported schema for {fullName}. The stored save is protected.");
                return;
            }

            if (savedVersion < CurrentSchemaVersion)
            {
                try
                {
                    MigrateSavedPayload(payload, savedVersion);
                    payload[SOProps.schemaKey] = CurrentSchemaVersion;
                    LogDebug($"[SOLoader] Migrated saved data for {fullName} from schema {savedVersion} to {CurrentSchemaVersion}.");
                }
                catch (System.Exception exception)
                {
                    saveBlocked = true;
                    Debug.LogError($"[SOLoader] Migration failed for {fullName}. The stored save is protected. {exception.Message}");
                    return;
                }
            }

            string migrated = payload.ToString(Formatting.None);

            if (SOLoaderJsonUtility.TryPopulate(migrated, this) == false)
            {
                saveBlocked = true;
                Debug.LogWarning($"[SOLoader] Could not apply saved data for {fullName}. The stored save is protected.");
                return;
            }

            schemaVersion = CurrentSchemaVersion;
            LogDebug($"[SOLoader] Restored saved data for {fullName}: {migrated}");

            if (isLegacyImportPending)
            {
                CompleteLegacyImport();
            }
        }

        private string ReadSavedJson()
        {
            isLegacyImportPending = false;

            try
            {
                if (PlayerPrefs.HasKey(prefsKeyStatic))
                {
                    return PlayerPrefs.GetString(prefsKeyStatic);
                }

                string legacyKey = LegacyPrefsKey;

                if (string.IsNullOrEmpty(legacyKey) || PlayerPrefs.HasKey(legacyKey) == false)
                {
                    return null;
                }

                isLegacyImportPending = true;
                return PlayerPrefs.GetString(legacyKey);
            }
            catch (System.Exception exception)
            {
                saveBlocked = true;
                Debug.LogError($"[SOLoader] Could not read PlayerPrefs key {prefsKeyStatic}: {exception.Message}");
                return null;
            }
        }

        private void CompleteLegacyImport()
        {
            isLegacyImportPending = false;
            string json = SOLoaderJsonUtility.ToJson(this);

            if (string.IsNullOrEmpty(json) || TryWrite(json) == false || TryFlushPrefs() == false)
            {
                return;
            }

            DeleteLegacyKey();
            TryFlushPrefs();
            Debug.Log($"[SOLoader] Imported legacy PlayerPrefs key {LegacyPrefsKey} into {prefsKeyStatic}.");
        }

        private void DeleteLegacyKey()
        {
            string legacyKey = LegacyPrefsKey;

            if (string.IsNullOrEmpty(legacyKey))
            {
                return;
            }

            try
            {
                if (PlayerPrefs.HasKey(legacyKey))
                {
                    PlayerPrefs.DeleteKey(legacyKey);
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] Could not delete legacy PlayerPrefs key {legacyKey}: {exception.Message}");
            }
        }

        private bool TryWrite(string json)
        {
            try
            {
                PlayerPrefs.SetString(prefsKeyStatic, json);
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] Could not write PlayerPrefs key {prefsKeyStatic}: {exception.Message}");
                return false;
            }
        }

        private static bool TryFlushPrefs()
        {
            try
            {
                PlayerPrefs.Save();
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] PlayerPrefs.Save failed: {exception.Message}");
                return false;
            }
        }

        public bool FlushIfChanged()
        {
            if (savable == false || saveBlocked)
            {
                return false;
            }

            string json = SOLoaderJsonUtility.ToJson(this);

            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            if (json == lastWrittenJson)
            {
                return false;
            }

            if (TryWrite(json) == false)
            {
                return false;
            }

            lastWrittenJson = json;
            LogDebug($"[SOLoader] Saved {fullName} to key {prefsKeyStatic}: {json}");
            return true;
        }

        public void SetValuesManual(string json)
        {
            if (json == null)
            {
                RestoreFactoryDefaults();
                return;
            }

            if (SOLoaderJsonUtility.TryParse(json, out JObject payload) == false)
            {
                Debug.LogWarning($"[SOLoader] Invalid manual JSON for {fullName}.");
                return;
            }

            payload.Remove(SOProps.schemaKey);
            if (SOLoaderJsonUtility.TryPopulate(payload.ToString(Formatting.None), this))
            {
                schemaVersion = CurrentSchemaVersion;
                MarkAssetDirty();
            }
        }

        public void SaveData()
        {
            TrySaveData();
        }

        public bool TrySaveData()
        {
            if (savable == false || saveBlocked)
            {
                LogDebug($"[SOLoader] Saving is disabled or the stored save is protected for {fullName}.", isWarning: true);
                return false;
            }

            string json = SOLoaderJsonUtility.ToJson(this);
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            if (json == lastWrittenJson && PlayerPrefs.HasKey(prefsKeyStatic) && PlayerPrefs.GetString(prefsKeyStatic) == json)
            {
                return true;
            }

            if (TryWrite(json) == false || TryFlushPrefs() == false)
            {
                lastWrittenJson = null;
                return false;
            }

            lastWrittenJson = json;
            LogDebug($"[SOLoader] Saved {fullName} to key {prefsKeyStatic}.");
            return true;
        }

        public void DeleteData()
        {
            try
            {
                if (PlayerPrefs.HasKey(prefsKeyStatic))
                {
                    PlayerPrefs.DeleteKey(prefsKeyStatic);
                    LogDebug($"[SOLoader] Deleted key {prefsKeyStatic}");
                }

                DeleteLegacyKey();
                TryFlushPrefs();
                saveBlocked = false;
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] Could not delete PlayerPrefs key {prefsKeyStatic}: {exception.Message}");
            }

            RestoreFactoryDefaults();
        }

        public void RestoreFactoryDefaults()
        {
            if (string.IsNullOrEmpty(factoryJson) == false)
            {
                SOLoaderJsonUtility.TryPopulate(factoryJson, this);
            }

            ApplyReserveLayer();
            schemaVersion = CurrentSchemaVersion;
            lastWrittenJson = SOLoaderJsonUtility.ToJson(this);
            MarkAssetDirty();
            LogDebug($"[SOLoader] Restored factory defaults for {fullName}.");
        }

        private void MarkAssetDirty()
        {
#if UNITY_EDITOR
            if (Application.isPlaying == false)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }

        void ISOLoader.ManualSaveData()
        {
            if (TrySaveData())
            {
                Debug.Log($"[SOLoader] Manual save to key {prefsKeyStatic}.");
            }
        }

        void ISOLoader.SaveReserveData()
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SOLoader] Update reserve data in Edit Mode.");
                return;
            }

            schemaVersion = CurrentSchemaVersion;
            string json = SOLoaderJsonUtility.ToJson(this, prettyPrint: true);

            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            string directory = Path.GetDirectoryName(fullReservePath);

            if (Directory.Exists(directory) == false)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullReservePath, json);
            factoryJson = json;
            SOReserveValidator.Invalidate();
            UnityEditor.AssetDatabase.ImportAsset($"Assets/Resources/{pathWithReserveFullName}.json", UnityEditor.ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[SOLoader] Reserve updated: Resources/{pathWithReserveFullName}");
#endif
        }

        void ISOLoader.ManualDeleteData()
        {
            if (value == null)
            {
                value = Resources.Load<T>(pathWithFullName);
            }

            DeleteData();
        }

        private void LogDebug(string message, bool isWarning = false)
        {
            if (debug == false)
            {
                return;
            }

            if (isWarning)
            {
                Debug.LogWarning(message);
            }
            else
            {
                Debug.Log(message);
            }
        }

#if UNITY_EDITOR
#if ODIN_INSPECTOR
        [FoldoutGroup(controlGroup)]
        [PropertyOrder(-50)]
        [OnInspectorGUI]
        private void DrawPersistenceOverview()
        {
            SOPersistenceInspectorGUI.Draw(this);
        }

        [ShowIf(nameof(savable))]
        [BoxGroup(savedDataGroup)]
        [ButtonGroup(savedDataActionsGroup)]
        [Button("Save Current Data", ButtonSizes.Medium, Icon = SdfIconType.Save, IconAlignment = IconAlignment.LeftOfText)]
        [GUIColor(0.35f, 0.70f, 1.0f)]
        [PropertyTooltip("Write the current inspector values to this asset's PlayerPrefs key.")]
#endif
        private void ManualSaveData()
        {
            ((ISOLoader)this).ManualSaveData();
        }

#if ODIN_INSPECTOR
        [ShowIf(nameof(savable))]
        [ButtonGroup(savedDataActionsGroup)]
        [Button("Reset Saved Data", ButtonSizes.Medium, Icon = SdfIconType.ArrowCounterclockwise, IconAlignment = IconAlignment.LeftOfText)]
        [GUIColor(1.0f, 0.45f, 0.40f)]
        [PropertyTooltip("Delete this asset's PlayerPrefs entry and restore its factory + reserve values.")]
#endif
        private void ManualDeleteData()
        {
            ((ISOLoader)this).ManualDeleteData();
        }

#if ODIN_INSPECTOR
        [ShowIf(nameof(canShowSavedData))]
        [FoldoutGroup(savedDataPreviewGroup, expanded: false)]
        [InfoBox("$savedDataStatus", InfoMessageType.Info)]
        [ShowInInspector, DisplayAsString, LabelText("PlayerPrefs Key")]
        [JsonIgnore]
        private string SavedDataKey => prefsKeyStatic;

        [ShowIf(nameof(canShowSavedData))]
        [FoldoutGroup(savedDataPreviewGroup)]
        [OnInspectorGUI]
        private void DrawSavedDataJson()
        {
            GUIStyle style = SOLoaderGUIStyles.SavedDataJson;
            Rect widthProbe = GUILayoutUtility.GetRect(1.0f, 0.0f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                savedDataViewWidth = widthProbe.width;
            }

            float contentWidth = savedDataViewWidth > 1.0f
                ? savedDataViewWidth
                : Mathf.Max(100.0f, UnityEditor.EditorGUIUtility.currentViewWidth - 40.0f);

            string json = savedDataJson;
            float contentHeight = style.CalcHeight(new GUIContent(json), contentWidth);

            UnityEditor.EditorGUILayout.SelectableLabel(
                json,
                style,
                GUILayout.Height(contentHeight),
                GUILayout.ExpandWidth(true));
        }

        [ShowIf(nameof(canShowSavedData))]
        [FoldoutGroup(savedDataPreviewGroup)]
        [Button("Copy Saved JSON", ButtonSizes.Medium, Icon = SdfIconType.Clipboard, IconAlignment = IconAlignment.LeftOfText)]
        [GUIColor(0.45f, 0.75f, 1.0f)]
        [PropertyTooltip("Copy the complete saved PlayerPrefs JSON to the clipboard.")]
        private void CopySavedDataJson()
        {
            GUIUtility.systemCopyBuffer = savedDataJson;
        }

        [ShowIf(nameof(savable))]
        [FoldoutGroup(reserveDataGroup, expanded: false)]
        [InfoBox("$reserveStaleStatus", InfoMessageType.Error, VisibleIf = nameof(isReserveStale))]
        [InfoBox("$reserveDataStatus", InfoMessageType.Warning, VisibleIf = nameof(isReserveHealthy))]
        [DisableInPlayMode]
        [Button("Update Reserve Data", ButtonSizes.Large, Icon = SdfIconType.ShieldLock, IconAlignment = IconAlignment.LeftOfText)]
        [GUIColor(1.0f, 0.70f, 0.25f)]
        [PropertyTooltip("Overwrite the packaged reserve JSON with the current inspector values.")]
#endif
        private void SaveReserveData()
        {
            bool shouldSave = UnityEditor.EditorUtility.DisplayDialog(
                "Update Reserve Data?",
                $"This overwrites the packaged fallback for {typeof(T).Name} with the current inspector values. Use this only when the new defaults are ready.",
                "Update Reserve",
                "Cancel");

            if (shouldSave == false)
            {
                return;
            }

            ((ISOLoader)this).SaveReserveData();
        }

#if ODIN_INSPECTOR
        [ShowIf(nameof(canSelectReserveData))]
        [FoldoutGroup(reserveDataGroup)]
        [Button("Select Reserve File", ButtonSizes.Medium, Icon = SdfIconType.Folder2Open, IconAlignment = IconAlignment.LeftOfText)]
        [GUIColor(0.45f, 0.75f, 1.0f)]
        [PropertyTooltip("Select and ping the exact reserve JSON asset in the Project window.")]
#endif
        private void SelectReserveData()
        {
            fullReservePath.SelectReserveFile();
        }

        private bool hasSavedData => PlayerPrefs.HasKey(prefsKeyStatic);
        private bool canShowSavedData => savable && hasSavedData;
        private bool hasReserveData => File.Exists(fullReservePath);
        private bool canSelectReserveData => savable && hasReserveData;
        private bool isReserveStale => savable && SOReserveValidator.IsStale(this);
        private bool isReserveHealthy => isReserveStale == false;
        private string savedDataJson => hasSavedData ? SOReserveValidator.Prettify(PlayerPrefs.GetString(prefsKeyStatic)) : string.Empty;
        private string savedDataStatus => hasSavedData
            ? $"Saved PlayerPrefs data is available ({PlayerPrefs.GetString(prefsKeyStatic).Length:N0} characters)."
            : "No saved PlayerPrefs data exists yet. Use Save Current Data to create it.";
        private string reserveStaleStatus => SOReserveValidator.Describe(this);
        private string reserveDataStatus => hasReserveData
            ? "Reserve is in sync. It is the packaged fallback applied on top of the asset defaults."
            : "No reserve file exists yet. Update Reserve Data will create the packaged fallback JSON.";
#endif
    }
}
