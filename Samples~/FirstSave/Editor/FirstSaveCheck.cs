using System;
using Project.Tools.SOHelp;
using UnityEditor;
using UnityEngine;

namespace SavableSamples.Editor
{
    public static class FirstSaveCheck
    {
        [MenuItem("Tools/ProjectLibrary/ScriptableObject/Samples/Run First Save Check")]
        private static void Check()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            SOCreator.Create(typeof(CoinWallet));
            string key = SOProps.PrefsKey(typeof(CoinWallet).FullName);
            bool hadSave = PlayerPrefs.HasKey(key);
            string original = PlayerPrefs.GetString(key);
            CoinWallet wallet = Resources.Load<CoinWallet>(SOProps.AssetResourcePath(typeof(CoinWallet).FullName));
            string inspectorValues = EditorJsonUtility.ToJson(wallet);
            try
            {
                PlayerPrefs.DeleteKey(key);
                wallet = CoinWallet.Reload();
                int start = wallet.Coins;
                wallet.AddCoins(7);
                if (wallet.TrySaveData() == false || PlayerPrefs.HasKey(key) == false)
                {
                    throw new InvalidOperationException("Enable Saving on the sample CoinWallet asset and run the check again.");
                }

                wallet.AddCoins(100);
                int reloaded = CoinWallet.Reload().Coins;
                if (reloaded != start + 7)
                {
                    throw new InvalidOperationException($"Expected {start + 7} coins after reload, got {reloaded}.");
                }

                wallet.DeleteData();
                if (PlayerPrefs.HasKey(key) || wallet.Coins != start)
                {
                    throw new InvalidOperationException("Reset failed to restore the packaged balance.");
                }

                return $"[SOLoader] PASS. Started with {start}, saved {start + 7}, reloaded {reloaded}, reset to {start}.";
            }
            finally
            {
                if (hadSave)
                {
                    PlayerPrefs.SetString(key, original);
                }
                else
                {
                    PlayerPrefs.DeleteKey(key);
                }

                PlayerPrefs.Save();
                CoinWallet.Reload();
                EditorJsonUtility.FromJsonOverwrite(inspectorValues, wallet);
            }
        }
    }
}
