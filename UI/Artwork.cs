using S1API.Rendering;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SamsonAI;

internal static class Artwork
{
    private static Sprite? icon, orb, veil;
    internal static Sprite Icon => Load(ref icon, "icon");
    internal static Sprite Orb => Load(ref orb, "orb");
    internal static Sprite Veil => Load(ref veil, "veil");

    private static Sprite Load(ref Sprite? sprite, string key)
    {
        if (sprite != null) return sprite;
        var texture = TextureUtils.LoadTextureFromResource(typeof(Core).Assembly, $"SamsonAI.Resources.{key}.png");
        if (texture == null) throw new InvalidOperationException($"Could not load {key}");
        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
        return sprite;
    }

    internal static void Clear()
    {
        foreach (var sprite in new[] { icon, orb, veil })
        {
            if (sprite == null) continue;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
        icon = orb = veil = null;
    }
}
