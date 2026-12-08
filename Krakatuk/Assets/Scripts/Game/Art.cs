using System.Collections.Generic;
using UnityEngine;

namespace Krakatuk
{
    /// <summary>
    /// Sprites from Resources/Sprites, plus how each nut id is drawn. Nuts without their own
    /// art reuse a base sprite with a tint and scale; missing art falls back to a disc.
    /// </summary>
    public static class Art
    {
        public readonly struct NutLook
        {
            public readonly string Sprite;
            public readonly Color Tint;
            public readonly float Scale;
            public readonly Color Debris;

            public NutLook(string sprite, Color tint, float scale, Color debris)
            {
                Sprite = sprite; Tint = tint; Scale = scale; Debris = debris;
            }
        }

        static readonly Color Shell = new(0.62f, 0.42f, 0.24f);
        static readonly Color CoalTint = new(0.25f, 0.25f, 0.28f);

        static readonly Dictionary<string, NutLook> Looks = new()
        {
            ["hazel"] = new("nut_hazel", Color.white, 1f, Shell),
            ["walnut"] = new("nut_walnut", Color.white, 1f, Shell),
            ["almond"] = new("nut_almond", Color.white, 1f, new Color(0.85f, 0.72f, 0.5f)),
            ["coconut"] = new("nut_coconut", Color.white, 1.05f, new Color(0.4f, 0.27f, 0.18f)),
            ["pistachio"] = new("nut_almond", new Color(0.8f, 1f, 0.65f), 0.9f, new Color(0.7f, 0.8f, 0.45f)),
            ["cedar"] = new("nut_hazel", new Color(0.8f, 0.62f, 0.48f), 0.7f, Shell),
            ["coal"] = new("nut_walnut", CoalTint, 0.95f, CoalTint),
            ["giant_coconut"] = new("nut_coconut", Color.white, 1.5f, new Color(0.4f, 0.27f, 0.18f)),
            ["mouseking"] = new("nut_walnut", new Color(0.78f, 0.78f, 0.9f), 1.45f, new Color(0.6f, 0.6f, 0.7f)),
            ["krakatuk"] = new("nut_walnut", new Color(1f, 0.82f, 0.3f), 1.55f, new Color(1f, 0.8f, 0.25f)),
        };

        static readonly Dictionary<string, Sprite> cache = new();

        public static NutLook Look(string id)
        {
            // Real coal art replaces the darkened walnut when it is present.
            if (id == "coal" && Get("nut_coal") != null) return new NutLook("nut_coal", Color.white, 0.95f, CoalTint);
            return Looks.TryGetValue(id, out var look) ? look : new NutLook("nut_hazel", Color.white, 1f, Shell);
        }

        /// <summary>Sprite by file name, or null if the art is missing.</summary>
        public static Sprite Get(string name)
        {
            if (!cache.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>("Sprites/" + name);
                cache[name] = sprite;
            }
            return sprite;
        }

        public static Sprite NutSprite(string id) => Get(Look(id).Sprite) ?? Shapes.Circle;

        public static Sprite CrackedSprite(string id) =>
            Get(Look(id).Sprite + "_cracked") ?? NutSprite(id);
    }
}
