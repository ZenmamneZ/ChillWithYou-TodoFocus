using UnityEngine;

namespace ChillWithYou.TodoFocus;

internal static class RoundedUiSprite
{
    private const int SpriteSize = 64;
    private const int CornerRadius = 18;
    private static Sprite _sprite;

    public static Sprite Get()
    {
        if (_sprite != null)
        {
            return _sprite;
        }

        var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false)
        {
            name = "TodoFocusRoundedRect",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var center = SpriteSize * 0.5f;
        var inner = center - CornerRadius;
        var pixels = new Color32[SpriteSize * SpriteSize];
        for (var y = 0; y < SpriteSize; y++)
        {
            for (var x = 0; x < SpriteSize; x++)
            {
                var dx = Mathf.Abs(x + 0.5f - center) - inner;
                var dy = Mathf.Abs(y + 0.5f - center) - inner;
                var outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
                var distance = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - CornerRadius;
                var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - distance) * 255f);
                pixels[y * SpriteSize + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        _sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, SpriteSize, SpriteSize),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(CornerRadius + 1f, CornerRadius + 1f, CornerRadius + 1f, CornerRadius + 1f));
        _sprite.name = "TodoFocusRoundedRect";
        return _sprite;
    }
}
