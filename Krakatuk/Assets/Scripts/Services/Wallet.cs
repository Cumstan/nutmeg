using UnityEngine;

namespace Krakatuk
{
    /// <summary>Coins and the Nutcracker's room decorations, saved in PlayerPrefs.</summary>
    public static class Wallet
    {
        const string CoinsKey = "coins";

        /// <summary>Shop order = unlock order of prices. Ids are also loc keys ("room_" + id).</summary>
        public static readonly (string id, int price)[] Items =
        {
            ("garland", 10), ("rug", 15), ("window", 20), ("gifts", 25),
            ("clock", 30), ("fireplace", 40), ("tree", 50), ("star", 60),
        };

        public static event System.Action Changed;

        public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

        public static void Add(int coins)
        {
            if (coins <= 0) return;
            PlayerPrefs.SetInt(CoinsKey, Coins + coins);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static bool Owns(string id) => PlayerPrefs.GetInt("room_" + id, 0) == 1;

        public static int Price(string id)
        {
            foreach (var (itemId, price) in Items) if (itemId == id) return price;
            return int.MaxValue;
        }

        /// <summary>Spend coins on something outside the room shop (skins).</summary>
        public static bool TrySpend(int price)
        {
            if (price < 0 || Coins < price) return false;
            PlayerPrefs.SetInt(CoinsKey, Coins - price);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public static bool TryBuy(string id)
        {
            int price = Price(id);
            if (Owns(id) || Coins < price) return false;
            PlayerPrefs.SetInt(CoinsKey, Coins - price);
            PlayerPrefs.SetInt("room_" + id, 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }
    }
}
