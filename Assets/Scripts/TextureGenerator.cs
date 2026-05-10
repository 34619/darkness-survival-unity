// ============================================================
// TextureGenerator — Procedural hand-drawn style textures
// ============================================================
using UnityEngine;

public static class TextureGenerator
{
    // ── Noise Helpers ────────────────────────────────────────
    static float Hash(float x, float y)
    {
        float h = x * 127.1f + y * 311.7f;
        h = Mathf.Sin(h) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    static float Noise(float x, float y)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        float a = Hash(ix, iy);
        float b = Hash(ix + 1, iy);
        float c = Hash(ix, iy + 1);
        float d = Hash(ix + 1, iy + 1);

        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float FBM(float x, float y, int octaves = 4)
    {
        float v = 0f, amp = 0.5f;
        for (int i = 0; i < octaves; i++)
        {
            v += amp * Noise(x, y);
            x *= 2f; y *= 2f; amp *= 0.5f;
        }
        return v;
    }

    // ── Texture Creation ─────────────────────────────────────
    static Texture2D CreateTexture(int w, int h, System.Func<int, int, Color> pixelFunc)
    {
        var tex = new Texture2D(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pixelFunc(x, y));
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply();
        return tex;
    }

    static Sprite MakeSprite(Texture2D tex, float ppu = 16f)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f), ppu);
    }

    // ── Stone Floor Texture ──────────────────────────────────
    static Sprite _floor;
    public static Sprite Floor
    {
        get
        {
            if (_floor == null)
            {
                var tex = CreateTexture(64, 64, (x, y) =>
                {
                    float u = x / 64f, v = y / 64f;
                    float n = FBM(u * 8f, v * 8f);
                    float n2 = FBM(u * 16f + 100f, v * 16f + 100f);

                    // Base stone color
                    Color col = new Color(0.14f + n * 0.06f, 0.12f + n * 0.05f, 0.09f + n * 0.04f);

                    // Crack lines
                    float crackX = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f));
                    float crackY = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 4f));
                    float cracks = Mathf.Min(crackX, crackY);
                    cracks = Mathf.SmoothStep(0.95f, 1f, cracks);
                    col = Color.Lerp(col, new Color(0.06f, 0.05f, 0.04f), (1f - cracks) * 0.5f);

                    // Moss patches
                    float moss = FBM(u * 6f + 50f, v * 6f + 50f);
                    moss = Mathf.SmoothStep(0.55f, 0.7f, moss);
                    col = Color.Lerp(col, new Color(0.08f, 0.16f, 0.06f), moss * 0.25f);

                    // Grain
                    col += new Color(n2 * 0.02f, n2 * 0.02f, n2 * 0.015f);

                    return col;
                });
                _floor = MakeSprite(tex);
            }
            return _floor;
        }
    }

    // ── Stone Wall Texture ───────────────────────────────────
    static Sprite _wall;
    public static Sprite Wall
    {
        get
        {
            if (_wall == null)
            {
                var tex = CreateTexture(64, 64, (x, y) =>
                {
                    float u = x / 64f, v = y / 64f;
                    float n = FBM(u * 10f, v * 10f);

                    // Brick pattern
                    float brickY = Mathf.Repeat(v * 3f, 1f);
                    float brickX = Mathf.Repeat(u * 3f + (Mathf.Floor(v * 3f) % 2) * 0.5f, 1f);
                    float mortar = Mathf.Max(
                        Mathf.SmoothStep(0.0f, 0.06f, brickY) * Mathf.SmoothStep(1f, 0.94f, brickY),
                        Mathf.SmoothStep(0.0f, 0.06f, brickX) * Mathf.SmoothStep(1f, 0.94f, brickX)
                    );

                    // Wall colors
                    Color brickDark = new Color(0.15f + n * 0.08f, 0.08f + n * 0.04f, 0.20f + n * 0.1f);
                    Color brickLight = new Color(0.22f + n * 0.08f, 0.15f + n * 0.06f, 0.28f + n * 0.08f);
                    Color mortarCol = new Color(0.10f, 0.06f, 0.14f);

                    Color col = Color.Lerp(brickLight, brickDark, n * 0.5f);
                    col = Color.Lerp(mortarCol, col, mortar);

                    // Depth shading (top lighter, bottom darker)
                    float depth = v;
                    col *= 0.85f + depth * 0.3f;

                    // Moisture stains
                    float drip = FBM(u * 8f, v * 3f + 200f);
                    drip = Mathf.SmoothStep(0.65f, 0.8f, drip);
                    col = Color.Lerp(col, new Color(0.05f, 0.03f, 0.08f), drip * 0.35f);

                    return col;
                });
                _wall = MakeSprite(tex);
            }
            return _wall;
        }
    }

    // ── Stairs Texture ───────────────────────────────────────
    static Sprite _stairs;
    public static Sprite Stairs
    {
        get
        {
            if (_stairs == null)
            {
                var tex = CreateTexture(64, 64, (x, y) =>
                {
                    float u = x / 64f, v = y / 64f;
                    float n = FBM(u * 8f, v * 8f);

                    // Base stone
                    Color col = new Color(0.12f + n * 0.04f, 0.10f + n * 0.03f, 0.08f + n * 0.02f);

                    // Steps
                    float steps = Mathf.Repeat(v * 6f, 1f);
                    steps = Mathf.SmoothStep(0.45f, 0.55f, steps);
                    col *= 0.85f + steps * 0.3f;

                    // Green glow center
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float glow = 1f - Mathf.SmoothStep(0f, 0.35f, dist);
                    float pulse = Mathf.Sin(Time.time * 3f) * 0.3f + 0.7f;
                    col += new Color(0.05f, 0.25f, 0.04f) * glow * pulse;

                    return col;
                });
                _stairs = MakeSprite(tex);
            }
            return _stairs;
        }
    }

    // ── Resource Texture ─────────────────────────────────────
    static Sprite _resource;
    public static Sprite Resource
    {
        get
        {
            if (_resource == null)
            {
                var tex = CreateTexture(64, 64, (x, y) =>
                {
                    float u = x / 64f, v = y / 64f;
                    float n = FBM(u * 8f, v * 8f);

                    Color col = new Color(0.12f + n * 0.04f, 0.10f + n * 0.03f, 0.08f + n * 0.02f);

                    // Ore veins
                    float vein = FBM(u * 12f + 300f, v * 12f + 300f);
                    vein = Mathf.SmoothStep(0.5f, 0.65f, vein);
                    Color oreColor = new Color(0.50f, 0.35f, 0.15f);
                    col = Color.Lerp(col, oreColor, vein * 0.7f);

                    // Sparkle
                    float sparkle = Mathf.Pow(Noise(u * 40f + Time.time * 0.5f, v * 40f), 8f);
                    col += new Color(sparkle * 0.3f, sparkle * 0.25f, sparkle * 0.1f);

                    return col;
                });
                _resource = MakeSprite(tex);
            }
            return _resource;
        }
    }

    // ── Shop Texture ─────────────────────────────────────────
    static Sprite _shop;
    public static Sprite Shop
    {
        get
        {
            if (_shop == null)
            {
                var tex = CreateTexture(64, 64, (x, y) =>
                {
                    float u = x / 64f, v = y / 64f;
                    float n = FBM(u * 8f, v * 8f);

                    Color col = new Color(0.18f + n * 0.06f, 0.10f + n * 0.04f, 0.28f + n * 0.08f);

                    // Rune circle
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float circle = 1f - Mathf.Abs(dist - 0.25f) * 12f;
                    circle = Mathf.Max(0f, circle);
                    float pulse = Mathf.Sin(Time.time * 2f) * 0.3f + 0.7f;
                    col += new Color(0.2f, 0.1f, 0.35f) * circle * pulse * 0.5f;

                    // Border glow
                    float border = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    border = Mathf.SmoothStep(0f, 0.08f, border);
                    col *= 0.7f + border * 0.4f;

                    return col;
                });
                _shop = MakeSprite(tex);
            }
            return _shop;
        }
    }

    // ── Boss Texture ─────────────────────────────────────────
    static Sprite _boss;
    public static Sprite Boss
    {
        get
        {
            if (_boss == null)
            {
                var tex = CreateTexture(64, 64, (x, y) =>
                {
                    float u = x / 64f, v = y / 64f;
                    float n = FBM(u * 8f, v * 8f);

                    Color col = new Color(0.25f + n * 0.08f, 0.06f + n * 0.03f, 0.06f + n * 0.02f);

                    // Blood pools
                    float blood = FBM(u * 6f + 400f, v * 6f + 400f);
                    blood = Mathf.SmoothStep(0.55f, 0.7f, blood);
                    col = Color.Lerp(col, new Color(0.4f, 0.02f, 0.02f), blood * 0.6f);

                    // Danger aura
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float aura = 1f - Mathf.SmoothStep(0f, 0.4f, dist);
                    float pulse = Mathf.Sin(Time.time * 4f) * 0.3f + 0.7f;
                    col += new Color(0.2f, 0f, 0f) * aura * pulse * 0.5f;

                    return col;
                });
                _boss = MakeSprite(tex);
            }
            return _boss;
        }
    }

    // ── Simple colored sprites (no textures needed) ──────────
    static Texture2D MakeSolidTexture(int w, int h, Color col)
    {
        return CreateTexture(w, h, (x, y) => col);
    }

    static Sprite _player;
    public static Sprite Player
    {
        get
        {
            if (_player == null)
            {
                var tex = CreateTexture(32, 32, (x, y) =>
                {
                    float u = x / 32f, v = y / 32f;
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float circle = Mathf.SmoothStep(0.45f, 0.40f, dist);
                    float highlight = 1f - Mathf.SmoothStep(0f, 0.3f,
                        Vector2.Distance(new Vector2(u, v), new Vector2(0.4f, 0.35f)));
                    Color col = Color.Lerp(new Color(0.6f, 0.55f, 0.5f), Color.white, highlight * 0.5f);
                    return new Color(col.r, col.g, col.b, circle);
                });
                _player = MakeSprite(tex);
            }
            return _player;
        }
    }

    static Sprite _fog;
    public static Sprite Fog
    {
        get
        {
            if (_fog == null) _fog = MakeSprite(MakeSolidTexture(16, 16, Color.black));
            return _fog;
        }
    }

    static Sprite _item;
    public static Sprite Item
    {
        get
        {
            if (_item == null)
            {
                var tex = CreateTexture(16, 16, (x, y) =>
                {
                    float u = x / 16f, v = y / 16f;
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float glow = 1f - Mathf.SmoothStep(0f, 0.5f, dist);
                    return new Color(0.3f, 0.55f, 1f, glow * 0.9f);
                });
                _item = MakeSprite(tex);
            }
            return _item;
        }
    }

    static Sprite _monster;
    public static Sprite Monster
    {
        get
        {
            if (_monster == null)
            {
                var tex = CreateTexture(24, 24, (x, y) =>
                {
                    float u = x / 24f, v = y / 24f;
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.55f));
                    float body = Mathf.SmoothStep(0.5f, 0.42f, dist);
                    // Eyes
                    float eye1 = 1f - Mathf.SmoothStep(0f, 0.08f,
                        Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.6f)));
                    float eye2 = 1f - Mathf.SmoothStep(0f, 0.08f,
                        Vector2.Distance(new Vector2(u, v), new Vector2(0.62f, 0.6f)));
                    Color col = new Color(0.8f, 0.25f, 0.2f, body);
                    if (eye1 > 0.5f || eye2 > 0.5f) col = new Color(1f, 0.8f, 0.2f, body);
                    return col;
                });
                _monster = MakeSprite(tex);
            }
            return _monster;
        }
    }

    static Sprite _elite;
    public static Sprite Elite
    {
        get
        {
            if (_elite == null)
            {
                var tex = CreateTexture(28, 28, (x, y) =>
                {
                    float u = x / 28f, v = y / 28f;
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float body = Mathf.SmoothStep(0.5f, 0.40f, dist);
                    // Crown
                    float crown = Mathf.SmoothStep(0.85f, 0.95f, v) *
                                  Mathf.SmoothStep(0.3f, 0.5f, u) * Mathf.SmoothStep(0.7f, 0.5f, u);
                    Color col = new Color(0.9f, 0.65f, 0.15f, body);
                    if (crown > 0.3f) col = new Color(1f, 0.85f, 0.2f, body);
                    return col;
                });
                _elite = MakeSprite(tex);
            }
            return _elite;
        }
    }

    static Sprite _bossMon;
    public static Sprite BossMonster
    {
        get
        {
            if (_bossMon == null)
            {
                var tex = CreateTexture(32, 32, (x, y) =>
                {
                    float u = x / 32f, v = y / 32f;
                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.45f));
                    float body = Mathf.SmoothStep(0.55f, 0.38f, dist);
                    // Horns
                    float horn1 = Mathf.SmoothStep(0.9f, 1f, v + u * 0.5f) * Mathf.SmoothStep(0.15f, 0.25f, u);
                    float horn2 = Mathf.SmoothStep(0.9f, 1f, v + (1f - u) * 0.5f) * Mathf.SmoothStep(0.85f, 0.75f, u);
                    float horns = Mathf.Max(horn1, horn2);
                    // Eyes
                    float eye1 = 1f - Mathf.SmoothStep(0f, 0.06f,
                        Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.5f)));
                    float eye2 = 1f - Mathf.SmoothStep(0f, 0.06f,
                        Vector2.Distance(new Vector2(u, v), new Vector2(0.62f, 0.5f)));
                    Color col = new Color(0.85f, 0.15f, 0.12f, body);
                    if (horns > 0.3f) col = new Color(0.5f, 0.05f, 0.05f, body);
                    if (eye1 > 0.5f || eye2 > 0.5f) col = new Color(1f, 0.3f, 0.1f, body);
                    return col;
                });
                _bossMon = MakeSprite(tex);
            }
            return _bossMon;
        }
    }
}
