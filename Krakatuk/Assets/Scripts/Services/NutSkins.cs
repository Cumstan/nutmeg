using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// Skins for the runaway nut (level 3): the walnut is free, the rest cost coins.
    /// Art: nut_walnut for the default, nutskin_{id} for the others (a tinted walnut until the art exists).
    /// </summary>
    public static class NutSkins
    {
        const string CurrentKey = "nutskin", Default = "walnut";

        public static readonly (string id, int price, Color tint)[] All =
        {
            ("walnut", 0, Color.white),
            ("snowball", 50, new Color(0.85f, 0.93f, 1f)),
            ("gold", 100, new Color(1f, 0.84f, 0.35f)),
        };

        public static event System.Action Changed;

        public static string Current
        {
            get
            {
                string id = PlayerPrefs.GetString(CurrentKey, Default);
                return Owns(id) ? id : Default;
            }
        }

        public static bool Owns(string id) => id == Default || PlayerPrefs.GetInt("nutskin_" + id, 0) == 1;

        public static int Price(string id)
        {
            foreach (var s in All) if (s.id == id) return s.price;
            return int.MaxValue;
        }

        public static bool TryBuy(string id)
        {
            if (Owns(id) || !Wallet.TrySpend(Price(id))) return false;
            PlayerPrefs.SetInt("nutskin_" + id, 1);
            Select(id);
            return true;
        }

        public static void Select(string id)
        {
            if (!Owns(id)) return;
            PlayerPrefs.SetString(CurrentKey, id);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static Sprite Sprite(string id) => (id == Default ? null : Art.Get("nutskin_" + id)) ?? Art.NutSprite("walnut");

        /// <summary>White when the skin has its own art, else a tint over the walnut.</summary>
        public static Color Tint(string id)
        {
            if (id == Default || Art.Get("nutskin_" + id) != null) return Color.white;
            foreach (var s in All) if (s.id == id) return s.tint;
            return Color.white;
        }
    }
}
