using System.IO;
using UnityEngine;

namespace TutorialTweaks.Client;

internal static class Textures
{
    public static Sprite Load(string file)
    {
        using Stream resource = typeof(Textures).Assembly.GetManifestResourceStream("TutorialTweaks." + file);
        using var bytes = new MemoryStream();
        resource.CopyTo(bytes);

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        texture.LoadImage(bytes.ToArray());
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
    }
}
