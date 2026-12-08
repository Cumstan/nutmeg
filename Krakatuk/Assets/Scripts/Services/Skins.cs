using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// Nutcracker skins: one free, three for coins. A skin is a tint over the base head/jaw art,
    /// or its own sprites when nutcracker_head_{id} / nutcracker_jaw_{id} exist in Resources/Sprites.
    /// </summary>
    public static class Skins
    {
        const string CurrentKey = "skin";

        /// <summary>Shop order. Ids are loc keys ("skin_" + id).</summary>
        /// mouth: the skin art's jaw width at the mouth line relative to the classic jaw (352 px of 568),
        /// so the dark mouth between head and jaw matches the painted jaw.
        public static readonly (string id, int price, Color tint, float mouth)[] All =
        {
            ("classic", 0, Color.white, 1f),
            ("ice", 40, new Color(0.74f, 0.88f, 1f), 0.62f),
            ("gingerbread", 60, new Color(0.93f, 0.74f, 0.55f), 0.73f),
            ("gold", 90, new Color(1f, 0.87f, 0.5f), 0.68f),
        };

        /// <summary>Mouth width factor for the skin (1 when it is only a tint over the classic art).</summary>
        public static float Mouth(string id)
        {
            if (Art.Get("nutcracker_jaw_" + id) == null) return 1f;
            foreach (var s in All) if (s.id == id) return s.mouth;
            return 1f;
        }

        public static event System.Action Changed;

        public static string Current
        {
            get
            {
                string id = PlayerPrefs.GetString(CurrentKey, "classic");
                return Owns(id) ? id : "classic";
            }
        }

        public static bool Owns(string id) => id == "classic" || PlayerPrefs.GetInt("skin_" + id, 0) == 1;

        public static int Price(string id)
        {
            foreach (var s in All) if (s.id == id) return s.price;
            return int.MaxValue;
        }

        public static bool TryBuy(string id)
        {
            if (Owns(id) || !Wallet.TrySpend(Price(id))) return false;
            PlayerPrefs.SetInt("skin_" + id, 1);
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

        public static Sprite Head(string id) => Art.Get("nutcracker_head_" + id) ?? Art.Get("nutcracker_head");
        public static Sprite Jaw(string id) => Art.Get("nutcracker_jaw_" + id) ?? Art.Get("nutcracker_jaw");

        /// <summary>Tint for the skin; white when the skin has its own art.</summary>
        public static Color Tint(string id)
        {
            if (Art.Get("nutcracker_head_" + id) != null) return Color.white;
            foreach (var s in All) if (s.id == id) return s.tint;
            return Color.white;
        }
    }
}
