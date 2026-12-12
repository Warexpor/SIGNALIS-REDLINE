using UnityEngine;

namespace Redline;

internal static class BloodMaterial
{
    private const int Tones = 32;
    private const string SpriteShader = "Sprites/Default";
    private static readonly string[] MultiplyShaders =
    [
        "Legacy Shaders/Particles/Multiply",
        "Mobile/Particles/Multiply",
        "Easy Decal/Unlit/ED Multiply"
    ];
    // The floor already contains its real-time shadows when the transparent queue starts.
    private const int DecalQueue = (int)UnityEngine.Rendering.RenderQueue.GeometryLast + 1;
    private static Texture2D palette;
    private static Texture2D surface;

    public static Material CreateCutSurface()
    {
        var shader = Shader.Find(SpriteShader);
        if (!shader)
            return null;
        if (!palette)
        {
            var pixels = new Color32[Tones];
            for (int x = 0; x < Tones; x++)
            {
                float tone = x / (Tones - 1f);
                var (r, g, b) = BloodTexture.Crimson(1f - 0.46f * tone, 0.14f * (1f - tone), true);
                pixels[x] = new Color32(r, g, b, 255);
            }
            palette = new Texture2D(Tones, 1, TextureFormat.RGBA32, false)
            {
                name = "REDLINE Blood Palette", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            palette.SetPixels32(pixels);
            palette.Apply(false, true);
        }
        return new Material(shader) { name = "REDLINE Cut Surface", mainTexture = palette, renderQueue = 2450 };
    }

    public static Material CreateSpray()
    {
        var shader = Shader.Find(SpriteShader);
        if (!shader)
            return null;
        return new Material(shader) { name = "REDLINE Spray", mainTexture = SurfaceAtlas(), renderQueue = 2450 };
    }

    public static Material CreateDecals(out bool shaderFog)
    {
        var shader = FindMultiplyShader();
        shaderFog = shader && shader.isSupported && shader.name != "Easy Decal/Unlit/ED Multiply";
        return shader && shader.isSupported
            ? new Material(shader) { name = "REDLINE Blood Decals", mainTexture = SurfaceAtlas(), renderQueue = DecalQueue }
            : null;
    }

    private static Shader FindMultiplyShader()
    {
        foreach (string name in MultiplyShaders)
        {
            var shader = Shader.Find(name);
            if (shader && shader.isSupported)
                return shader;
        }
        var loaded = Resources.FindObjectsOfTypeAll<Shader>();
        foreach (string name in MultiplyShaders)
            foreach (var shader in loaded)
                if (shader && shader.isSupported && shader.name == name)
                    return shader;
        return null;
    }

    private static Texture2D SurfaceAtlas()
    {
        if (!surface)
        {
            const int cell = BloodTexture.Cell;
            const int width = cell * BloodTexture.AtlasColumns;
            const int height = cell * BloodTexture.AtlasRows;
            var pixels = new Color32[width * height];
            const int impactStart = 2 * BloodTexture.Variants;
            for (int tile = 0; tile < impactStart + BloodTexture.ImpactVariants; tile++)
            {
                int row = tile / BloodTexture.AtlasColumns * cell;
                int column = tile % BloodTexture.AtlasColumns * cell;
                for (int y = 0; y < cell; y++)
                    for (int x = 0; x < cell; x++)
                    {
                        var (r, g, b, a) = tile >= impactStart ? BloodTexture.ImpactPixel(x, y, tile - impactStart)
                            : BloodTexture.Pixel(x, y, tile % BloodTexture.Variants, tile >= BloodTexture.Variants);
                        pixels[(row + y) * width + column + x] = new Color32(r, g, b, a);
                    }
            }
            surface = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "REDLINE Blood Surface", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            surface.SetPixels32(pixels);
            surface.Apply(false, true);
        }
        return surface;
    }

    public static Vector2 SurfaceUv(float x, float y, int variant, BloodSurface surface)
    {
        const float padding = 0.5f / BloodTexture.Cell;
        const float span = 1f - 2f * padding;
        int tile = BloodTexture.Tile(surface, variant);
        return new Vector2((tile % BloodTexture.AtlasColumns + padding + x * span) / BloodTexture.AtlasColumns,
            (tile / BloodTexture.AtlasColumns + padding + y * span) / BloodTexture.AtlasRows);
    }

    public static Vector2 CutUv(float tone) => new((0.5f + tone * (Tones - 1)) / Tones, 0.5f);

    public static void Dispose()
    {
        if (palette) Object.Destroy(palette);
        if (surface) Object.Destroy(surface);
        palette = null;
        surface = null;
    }
}
