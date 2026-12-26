using System.Collections.Generic;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOLoaderRegistry
    {
        private static readonly List<ISOLoaderState> loaders = new List<ISOLoaderState>();
        private static readonly HashSet<ISOLoaderState> dirty = new HashSet<ISOLoaderState>();
        private static readonly List<ISOLoaderState> flushBuffer = new List<ISOLoaderState>();
        private static bool isFlushing;
        private static int generation;

        public static IReadOnlyList<ISOLoaderState> Loaders => loaders;
        public static int DirtyCount => dirty.Count;
        public static int Generation => generation;

        public static void Register(ISOLoaderState loader)
        {
            if (loader == null)
            {
                return;
            }

            if (loaders.Contains(loader) == false)
            {
                loaders.Add(loader);
            }
        }

        public static void MarkDirty(ISOLoaderState loader)
        {
            if (loader == null || isFlushing)
            {
                return;
            }

            if (loader.Savable == false)
            {
                return;
            }

            dirty.Add(loader);
        }

        public static int Flush()
        {
            if (isFlushing || dirty.Count == 0)
            {
                return 0;
            }

            isFlushing = true;
            int written = 0;

            try
            {
                flushBuffer.Clear();
                flushBuffer.AddRange(dirty);
                dirty.Clear();

                for (int i = 0; i < flushBuffer.Count; i++)
                {
                    if (flushBuffer[i] != null && flushBuffer[i].FlushIfChanged())
                    {
                        written++;
                    }
                }

                if (written > 0)
                {
                    TrySavePrefs();
                }

                return written;
            }
            finally
            {
                flushBuffer.Clear();
                isFlushing = false;
            }
        }

        public static void FlushAll()
        {
            for (int i = 0; i < loaders.Count; i++)
            {
                MarkDirty(loaders[i]);
            }

            Flush();
        }

        public static void RestoreAllFactoryDefaults()
        {
            dirty.Clear();

            for (int i = 0; i < loaders.Count; i++)
            {
                if (loaders[i] == null || loaders[i].Savable == false)
                {
                    continue;
                }

                loaders[i].RestoreFactoryDefaults();
            }
        }

        public static void Clear()
        {
            loaders.Clear();
            dirty.Clear();
            flushBuffer.Clear();
            isFlushing = false;
            generation++;
        }

        public static void Invalidate()
        {
            dirty.Clear();
            generation++;
        }

        public static void WipeAllSaveData()
        {
            DeleteSaveDataForAllLoaders();
        }

        public static void DeleteSaveDataForAllLoaders()
        {
            Object[] all = Resources.LoadAll(SOProps.folderName, typeof(ScriptableObject));

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is ISOLoaderState loader && loader.Savable)
                {
                    try
                    {
                        PlayerPrefs.DeleteKey(loader.PrefsKey);

                        if (string.IsNullOrEmpty(loader.LegacyPrefsKey) == false)
                        {
                            PlayerPrefs.DeleteKey(loader.LegacyPrefsKey);
                        }
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogError($"[SOLoader] Could not delete key {loader.PrefsKey}: {exception.Message}");
                    }
                }
            }

            TrySavePrefs();
            RestoreAllFactoryDefaults();
            Invalidate();
        }

        public static int TotalSavedDataBytes()
        {
            int total = 0;
            Object[] all = Resources.LoadAll(SOProps.folderName, typeof(ScriptableObject));

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is ISOLoaderState loader && loader.Savable)
                {
                    total += SavedDataBytes(loader);
                }
            }

            return total;
        }

        public static int SavedDataBytes(ISOLoaderState loader)
        {
            if (loader == null)
            {
                return 0;
            }

            try
            {
                if (PlayerPrefs.HasKey(loader.PrefsKey) == false)
                {
                    return 0;
                }

                return System.Text.Encoding.UTF8.GetByteCount(loader.PrefsKey) + System.Text.Encoding.UTF8.GetByteCount(PlayerPrefs.GetString(loader.PrefsKey));
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] Could not read key {loader.PrefsKey}: {exception.Message}");
                return 0;
            }
        }

        private static void TrySavePrefs()
        {
            try
            {
                PlayerPrefs.Save();
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] PlayerPrefs.Save failed: {exception.Message}");
            }
        }
    }
}
