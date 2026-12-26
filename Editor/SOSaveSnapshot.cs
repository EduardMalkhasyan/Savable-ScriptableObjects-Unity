using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOSaveSnapshot
    {
        private const string hubFolder = "Assets/Resources/";
        private const string heldPath = "Library/SOLoaderHeldSaves.json";
        private const string heldKey = "SOLoader_HeldSaves";

        public static string Hold()
        {
            string snapshot = Capture();
            File.WriteAllText(heldPath, snapshot);
            SessionState.SetBool(heldKey, true);
            return snapshot;
        }

        public static void Release()
        {
            File.Delete(heldPath);
            SessionState.EraseBool(heldKey);
        }

        public static string Capture()
        {
            JObject snapshot = new JObject();

            foreach (string key in PrefsKeys())
            {
                snapshot[key] = PlayerPrefs.HasKey(key) == true ? PlayerPrefs.GetString(key) : null;
            }

            return snapshot.ToString(Formatting.None);
        }

        public static int Restore(string json)
        {
            if (string.IsNullOrEmpty(json) == true)
            {
                return 0;
            }

            JObject snapshot = JObject.Parse(json);
            HashSet<string> known = new HashSet<string>(PrefsKeys());
            int restored = 0;

            foreach (KeyValuePair<string, JToken> entry in snapshot)
            {
                if (known.Contains(entry.Key) == false)
                {
                    continue;
                }

                if (entry.Value == null || entry.Value.Type == JTokenType.Null)
                {
                    PlayerPrefs.DeleteKey(entry.Key);
                }
                else
                {
                    PlayerPrefs.SetString(entry.Key, entry.Value.Value<string>());
                }

                restored++;
            }

            PlayerPrefs.Save();
            return restored;
        }

        public static int Clear()
        {
            int cleared = 0;

            foreach (string key in PrefsKeys())
            {
                if (PlayerPrefs.HasKey(key) == true)
                {
                    PlayerPrefs.DeleteKey(key);
                    cleared++;
                }
            }

            PlayerPrefs.Save();
            return cleared;
        }

        public static JObject Read(string prefsKey)
        {
            string json = PlayerPrefs.GetString(prefsKey, string.Empty);
            return string.IsNullOrEmpty(json) == true ? new JObject() : JObject.Parse(json);
        }

        public static JObject Unpack(string json)
        {
            JObject unpacked = new JObject();

            foreach (KeyValuePair<string, JToken> entry in string.IsNullOrEmpty(json) == true ? new JObject() : JObject.Parse(json))
            {
                if (entry.Value != null && entry.Value.Type == JTokenType.String)
                {
                    unpacked[entry.Key] = JObject.Parse(entry.Value.Value<string>());
                }
            }

            return unpacked;
        }

        [InitializeOnLoadMethod]
        private static void ScheduleRestore()
        {
            EditorApplication.delayCall += PutBackHeld;
        }

        private static void PutBackHeld()
        {
            if (File.Exists(heldPath) == false || SessionState.GetBool(heldKey, false) == true || AssetDatabase.IsAssetImportWorkerProcess() == true)
            {
                return;
            }

            int restored = Restore(File.ReadAllText(heldPath));
            SOLoaderRegistry.Invalidate();
            File.Delete(heldPath);
            Debug.LogWarning($"[SOLoader] The editor closed in the middle of a save test. {restored} save key(s) are back as they were before it.");
        }

        private static List<string> PrefsKeys()
        {
            List<string> keys = new List<string>();
            string folder = hubFolder + SOProps.folderName;

            if (Directory.Exists(folder) == false)
            {
                return keys;
            }

            foreach (string file in Directory.GetFiles(folder, "*.asset"))
            {
                if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(file) is ISOLoaderState loader && loader.Savable)
                {
                    keys.Add(loader.PrefsKey);
                    if (string.IsNullOrEmpty(loader.LegacyPrefsKey) == false)
                    {
                        keys.Add(loader.LegacyPrefsKey);
                    }
                }
            }

            return keys;
        }
    }
}
