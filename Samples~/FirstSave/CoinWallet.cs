using Newtonsoft.Json;
using UnityEngine;
using Project.Tools.SOHelp;

namespace SavableSamples
{
    public sealed class CoinWallet : SOLoader<CoinWallet>
    {
        [SerializeField, JsonProperty] private int coins;

        [JsonIgnore] public int Coins => coins;

        public void AddCoins(int count)
        {
            coins += count;
        }
    }
}
