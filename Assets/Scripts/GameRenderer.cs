// ============================================================
// GameRenderer — Darkness Survival: Isometric 2D with original tiles
// Uses actual tile sprites from the original Cocos2d-x game
// ============================================================
using System.Collections.Generic;
using UnityEngine;

public class GameRenderer : MonoBehaviour
{
    GameManager gm;

    // Isometric constants — original tile size 238x160
    const float OTW = 238f, OTH = 160f;
    const float OHW = OTW / 2f, OHH = OTH / 2f;

    // Tile atlas sources
    Texture2D tileAtlas1, tileAtlas2;
    Dictionary<string, Rect> atlas1Regions, atlas2Regions;

    // Helper textures
    Texture2D texBlack, texFogDark, texGlow, texWhite;
    Texture2D texPlayer, texMonster, texElite, texBossMon;
    Texture2D texItem, texEye, texRed, texGreen, texYellow;
    Texture2D texBarrel, texCrate;

    float time;
    float zoom = 0.5f;
    Matrix4x4 guiMatrixBackup;
    Material tintMat;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null) gm = FindObjectOfType<GameManager>();

        Camera.main.orthographic = true;
        Camera.main.orthographicSize = 5f;
        Camera.main.backgroundColor = new Color(0.02f, 0.02f, 0.02f);
        Camera.main.clearFlags = CameraClearFlags.SolidColor;

        InitAtlas();
        InitTextures();
        tintMat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color"));
    }

    // ═══════════════════════════════════════════════════════════
    //  ATLAS INITIALIZATION
    // ═══════════════════════════════════════════════════════════

    void InitAtlas()
    {
        string basePath = Application.streamingAssetsPath + "/tiles/";

        tileAtlas1 = LoadPNG(basePath + "maptile1.png");
        tileAtlas2 = LoadPNG(basePath + "maptile2.png");
        if (tileAtlas1 != null) tileAtlas1.filterMode = FilterMode.Bilinear;
        if (tileAtlas2 != null) tileAtlas2.filterMode = FilterMode.Bilinear;

        atlas1Regions = PlistParser.Parse(basePath + "maptile1.plist");
        atlas2Regions = PlistParser.Parse(basePath + "maptile2.plist");
    }

    void InitTextures()
    {
        texBlack = MakeTex(2, 2, new Color(0.02f, 0.02f, 0.02f));
        texFogDark = MakeTex(2, 2, new Color(0f, 0f, 0f, 0.45f));
        texWhite = MakeTex(2, 2, Color.white);
        texGlow = MakeGlowTex(256, 256);

        texPlayer = MakeTex(6, 10, Hex("#d4c8a8"));
        texMonster = MakeTex(6, 8, Hex("#b83830"));
        texElite = MakeTex(6, 8, Hex("#e0a020"));
        texBossMon = MakeTex(8, 12, Hex("#a01818"));
        texItem = MakeTex(4, 4, Hex("#5090ff"));
        texEye = MakeTex(2, 2, Hex("#ffe850"));
        texRed = MakeTex(2, 2, Hex("#ff3333"));
        texGreen = MakeTex(2, 2, Hex("#33cc33"));
        texYellow = MakeTex(2, 2, Hex("#ffcc22"));
        texBarrel = MakeTex(4, 6, Hex("#6a4828"));
        texCrate = MakeTex(4, 4, Hex("#5a4030"));
    }

    // ═══════════════════════════════════════════════════════════
    //  HELPERS
    // ═══════════════════════════════════════════════════════════

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out var c); return c;
    }

    Texture2D MakeTex(int w, int h, Color col)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = col;
        t.SetPixels(px); t.Apply(); return t;
    }

    Texture2D MakeGlowTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float cx = w * 0.5f, cy = h * 0.5f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / cx, dy = (y - cy) / cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Max(0, 1f - dist);
                t.SetPixel(x, y, new Color(1f, 0.85f, 0.5f, a * a * 0.3f));
            }
        t.Apply(); return t;
    }

    Texture2D LoadPNG(string path)
    {
        if (!System.IO.File.Exists(path)) return null;
        byte[] data = System.IO.File.ReadAllBytes(path);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(data);
        return tex;
    }

    // Convert atlas pixel rect to UV rect (flip Y for Unity bottom-left origin)
    Rect AtlasToUV(Rect r, float atlasW, float atlasH)
    {
        return new Rect(
            r.x / atlasW,
            (atlasH - r.y - r.height) / atlasH,
            r.width / atlasW,
            r.height / atlasH
        );
    }

    // ═══════════════════════════════════════════════════════════
    //  ISOMETRIC HELPERS
    // ═══════════════════════════════════════════════════════════

    Vector2 IsoToScreen(float gx, float gy)
    {
        return new Vector2(
            (gx - gy) * OHW * zoom,
            (gx + gy) * OHH * zoom
        );
    }

    // ═══════════════════════════════════════════════════════════
    //  TILE SPRITE HELPERS
    // ═══════════════════════════════════════════════════════════

    int GetEnvSet()
    {
        if (gm == null) return 1;
        int floor = gm.player.floor;
        if (floor <= 3) return 1;
        if (floor <= 6) return 2;
        if (floor <= 9) return 3;
        if (floor <= 12) return 4;
        if (floor <= 15) return 5;
        return 6;
    }

    int GroundVariant(int gx, int gy)
    {
        int h = (gx * 73856093 ^ gy * 19349663) & 0x7FFFFFFF;
        return h % 4;
    }

    int WallVariant(int gx, int gy)
    {
        int h = (gx * 83492791 ^ gy * 3726279) & 0x7FFFFFFF;
        return h % 3;
    }

    int WallSubVariant(int gx, int gy)
    {
        int h = (gx * 473829 ^ gy * 826341) & 0x7FFFFFFF;
        return h % 2;
    }

    float Hash(float x, float y)
    {
        float h = x * 127.1f + y * 311.7f;
        h = Mathf.Sin(h) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    // ═══════════════════════════════════════════════════════════
    //  DRAW TILE FROM ATLAS (using Graphics.DrawTexture with UVs)
    // ═══════════════════════════════════════════════════════════

    void DrawAtlasSprite(string spriteName, float cx, float cy, Color? tint = null)
    {
        Rect region;
        Texture2D atlas = null;

        if (atlas1Regions != null && atlas1Regions.TryGetValue(spriteName, out region))
            atlas = tileAtlas1;
        else if (atlas2Regions != null && atlas2Regions.TryGetValue(spriteName, out region))
            atlas = tileAtlas2;
        else
            return;

        if (atlas == null) return;

        Rect uv = AtlasToUV(region, atlas.width, atlas.height);
        float sw = region.width * zoom;
        float sh = region.height * zoom;

        if (tint.HasValue)
        {
            tintMat.color = tint.Value;
            Graphics.DrawTexture(
                new Rect(cx - sw * 0.5f, cy - sh * 0.5f, sw, sh),
                atlas, uv, 0, 0, 0, 0, tintMat
            );
        }
        else
        {
            Graphics.DrawTexture(
                new Rect(cx - sw * 0.5f, cy - sh * 0.5f, sw, sh),
                atlas, uv, 0, 0, 0, 0
            );
        }
    }

    // Ground tile: sprite centered at cx, cy
    void DrawGround(string spriteName, float cx, float cy, Color? tint = null)
    {
        DrawAtlasSprite(spriteName, cx, cy, tint);
    }

    // Wall tile: bottom of sprite at cy, extends upward
    void DrawWall(string spriteName, float cx, float cy, Color? tint = null)
    {
        Rect region;
        Texture2D atlas = null;

        if (atlas1Regions != null && atlas1Regions.TryGetValue(spriteName, out region))
            atlas = tileAtlas1;
        else if (atlas2Regions != null && atlas2Regions.TryGetValue(spriteName, out region))
            atlas = tileAtlas2;
        else
            return;

        if (atlas == null) return;

        Rect uv = AtlasToUV(region, atlas.width, atlas.height);
        float sw = region.width * zoom;
        float sh = region.height * zoom;

        // Bottom of wall sprite at cy, wall extends upward
        Rect pos = new Rect(cx - sw * 0.5f, cy - sh, sw, sh);

        if (tint.HasValue)
        {
            tintMat.color = tint.Value;
            Graphics.DrawTexture(pos, atlas, uv, 0, 0, 0, 0, tintMat);
        }
        else
        {
            Graphics.DrawTexture(pos, atlas, uv, 0, 0, 0, 0);
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  MAIN RENDER
    // ═══════════════════════════════════════════════════════════

    void Update()
    {
        time += Time.deltaTime * 60f;
    }

    void OnGUI()
    {
        if (gm == null || gm.dungeon == null || gm.fog == null) return;
        if (gm.state == GameState.Menu || gm.state == GameState.Dead) return;

        GUI.depth = 0;

        int pw = Screen.width, ph = Screen.height;
        var pScreen = IsoToScreen(gm.playerX, gm.playerY);
        float camX = pw / 2f - pScreen.x;
        float camY = ph / 2f - pScreen.y + 20f;

        int env = GetEnvSet();
        int vr = gm.player.vision + 2;

        // Set up screen-to-clip matrix for Graphics.DrawTexture
        guiMatrixBackup = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3(-1f, 1f, 0f),
            Quaternion.identity,
            new Vector3(2f / pw, -2f / ph, 1f)
        );

        // Render tiles back-to-front
        int viewR = 14;
        int minGX = Mathf.Max(0, gm.playerX - viewR);
        int maxGX = Mathf.Min(gm.dungeon.width - 1, gm.playerX + viewR);
        int minGY = Mathf.Max(0, gm.playerY - viewR);
        int maxGY = Mathf.Min(gm.dungeon.height - 1, gm.playerY + viewR);

        for (int sum = minGX + minGY; sum <= maxGX + maxGY; sum++)
        {
            for (int gx = minGX; gx <= maxGX; gx++)
            {
                int gy = sum - gx;
                if (gy < minGY || gy > maxGY) continue;
                DrawTile(gx, gy, camX, camY, env, vr);
            }
        }

        // Player torch glow (drawn via GUI.DrawTexture, needs separate pass)
        GUI.matrix = guiMatrixBackup;

        float psx = pScreen.x + camX, psy = pScreen.y + camY;
        float glowSize = OTW * zoom * 2.0f;
        float glowFlicker = Mathf.Sin(time * 0.06f) * 0.04f + Mathf.Sin(time * 0.13f) * 0.02f;
        GUI.color = new Color(1f, 0.85f, 0.5f, 0.22f + glowFlicker);
        GUI.DrawTexture(new Rect(psx - glowSize, psy - glowSize, glowSize * 2, glowSize * 2), texGlow);
        float coreSize = OTW * zoom * 0.8f;
        GUI.color = new Color(1f, 0.92f, 0.7f, 0.12f + glowFlicker * 0.5f);
        GUI.DrawTexture(new Rect(psx - coreSize, psy - 8 * zoom - coreSize, coreSize * 2, coreSize * 2), texGlow);
        GUI.color = Color.white;

        // Items
        if (gm.groundItems != null)
        {
            for (int i = 0; i < gm.groundItems.Count; i++)
            {
                var item = gm.groundItems[i];
                if (gm.fog[item.x, item.y] != 2) continue;
                var sp = IsoToScreen(item.x, item.y);
                float ix = sp.x + camX, iy = sp.y + camY;
                float bounce = Mathf.Sin(time * 0.05f + i * 1.5f) * 4f * zoom;
                GUI.DrawTexture(new Rect(ix - 5 * zoom, iy - 16 * zoom + bounce, 10 * zoom, 10 * zoom), texItem);
            }
        }

        // Monsters
        for (int i = 0; i < gm.monsters.Count; i++)
        {
            var mon = gm.monsters[i];
            if (!mon.alive || gm.fog[mon.x, mon.y] != 2) continue;
            var sp = IsoToScreen(mon.x, mon.y);
            DrawMonster(sp.x + camX, sp.y + camY, mon);
        }

        // Player
        DrawPlayer(psx, psy);
    }

    // ═══════════════════════════════════════════════════════════
    //  TILE RENDERING
    // ═══════════════════════════════════════════════════════════

    void DrawTile(int gx, int gy, float camX, float camY, int env, int vr)
    {
        var sp = IsoToScreen(gx, gy);
        float sx = sp.x + camX, sy = sp.y + camY;
        int vis = gm.fog[gx, gy];

        if (vis == 0)
        {
            // Unexplored — draw black diamond
            float tw = OTW * zoom, th = OTH * zoom;
            Graphics.DrawTexture(
                new Rect(sx - tw * 0.5f, sy - th * 0.5f, tw, th),
                texBlack, new Rect(0, 0, 1, 1), 0, 0, 0, 0
            );
            return;
        }

        int tile = gm.dungeon.grid[gx, gy];
        bool visible = vis == 2;
        float dist = Mathf.Sqrt((gx - gm.playerX) * (gx - gm.playerX) + (gy - gm.playerY) * (gy - gm.playerY));
        bool explored = !visible;
        Color dimTint = new Color(0.25f, 0.25f, 0.25f, 1f);

        int gv = GroundVariant(gx, gy);
        int wv = WallVariant(gx, gy);
        int sv = WallSubVariant(gx, gy);
        string envStr = "E" + env;

        switch (tile)
        {
            case 1: // Wall
            {
                string groundSprite = $"{envStr}_tile_ground_{gv}.png";
                string wallL = $"{envStr}_tile_wall_{wv}_{sv}_L_0.png";
                string wallR = $"{envStr}_tile_wall_{wv}_{sv}_R_0.png";

                if (visible)
                {
                    DrawGround(groundSprite, sx, sy);
                    DrawWall(wallL, sx, sy);
                    DrawWall(wallR, sx, sy);

                    if (dist < 3f)
                    {
                        float warmth = Mathf.Max(0, (3f - dist) / 3f) * 0.10f;
                        DrawGround(groundSprite, sx, sy, new Color(1f, 0.7f, 0.3f, warmth));
                    }
                }
                else
                {
                    DrawGround(groundSprite, sx, sy, dimTint);
                    DrawWall(wallL, sx, sy, dimTint);
                    DrawWall(wallR, sx, sy, dimTint);
                }
                break;
            }

            case 2: // Stairs
            {
                string groundSprite = $"{envStr}_tile_ground_{gv}.png";
                if (visible)
                {
                    DrawGround(groundSprite, sx, sy);
                    DrawWall("tile_stairsDown_0.png", sx, sy);
                }
                else
                    DrawGround(groundSprite, sx, sy, dimTint);
                break;
            }

            case 3: // Resource
            {
                string groundSprite = $"{envStr}_tile_ground_{gv}.png";
                if (visible)
                {
                    DrawGround(groundSprite, sx, sy);
                    Graphics.DrawTexture(new Rect(sx - 4 * zoom, sy - 8 * zoom, 8 * zoom, 8 * zoom), texItem, new Rect(0,0,1,1), 0,0,0,0);
                }
                else
                    DrawGround(groundSprite, sx, sy, dimTint);
                break;
            }

            case 4: // Shop
            case 5: // Boss
            {
                string groundSprite = $"{envStr}_tile_ground_{gv}.png";
                if (visible)
                    DrawGround(groundSprite, sx, sy);
                else
                    DrawGround(groundSprite, sx, sy, dimTint);
                break;
            }

            default: // Floor
            {
                string groundSprite = $"{envStr}_tile_ground_{gv}.png";
                if (visible)
                {
                    DrawGround(groundSprite, sx, sy);

                    if (dist < vr * 0.6f)
                    {
                        float warmth = (1f - dist / (vr * 0.6f)) * 0.08f;
                        float tw = OTW * zoom, th = OTH * zoom;
                        Graphics.DrawTexture(
                            new Rect(sx - tw * 0.5f, sy - th * 0.5f, tw, th),
                            texWhite, new Rect(0, 0, 1, 1), 0, 0, 0, 0
                        );
                    }

                    float r = Hash(gx, gy);
                    if (r > 0.97f)
                        Graphics.DrawTexture(new Rect(sx - 4 * zoom, sy - 10 * zoom, 8 * zoom, 10 * zoom), texBarrel, new Rect(0,0,1,1), 0,0,0,0);
                    else if (r > 0.95f)
                        Graphics.DrawTexture(new Rect(sx - 5 * zoom, sy - 7 * zoom, 10 * zoom, 7 * zoom), texCrate, new Rect(0,0,1,1), 0,0,0,0);
                }
                else
                    DrawGround(groundSprite, sx, sy, dimTint);
                break;
            }
        }

        // Fog overlay
        if (explored)
        {
            float tw = OTW * zoom, th = OTH * zoom;
            Graphics.DrawTexture(
                new Rect(sx - tw * 0.5f, sy - th * 0.5f, tw, th),
                texFogDark, new Rect(0, 0, 1, 1), 0, 0, 0, 0
            );
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  PLAYER DRAWING
    // ═══════════════════════════════════════════════════════════

    void DrawPlayer(float sx, float sy)
    {
        float z = zoom;
        GUI.color = new Color(0, 0, 0, 0.4f);
        GUI.DrawTexture(new Rect(sx - 10 * z, sy + 2 * z, 20 * z, 6 * z), texBlack);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(sx - 6 * z, sy - 22 * z, 12 * z, 16 * z), texPlayer);
        GUI.DrawTexture(new Rect(sx - 5 * z, sy - 32 * z, 10 * z, 10 * z), texPlayer);
        GUI.DrawTexture(new Rect(sx - 3 * z, sy - 29 * z, 2 * z, 2 * z), texEye);
        GUI.DrawTexture(new Rect(sx + 1 * z, sy - 29 * z, 2 * z, 2 * z), texEye);
    }

    // ═══════════════════════════════════════════════════════════
    //  MONSTER DRAWING
    // ═══════════════════════════════════════════════════════════

    void DrawMonster(float sx, float sy, MonsterInstance mon)
    {
        float z = zoom;
        Texture2D mat = mon.tier == MonsterTier.Boss ? texBossMon : mon.tier == MonsterTier.Elite ? texElite : texMonster;
        float s = mon.tier == MonsterTier.Boss ? 1.3f : mon.tier == MonsterTier.Elite ? 1.0f : 0.8f;
        float baseY = sy + 4 * z;

        GUI.color = new Color(0, 0, 0, 0.4f);
        GUI.DrawTexture(new Rect(sx - 8 * s * z, baseY + 2 * z, 16 * s * z, 5 * z), texBlack);
        GUI.color = Color.white;

        if (mon.tier == MonsterTier.Elite)
        {
            float glowA = 0.15f + Mathf.Sin(time * 0.015f) * 0.08f;
            GUI.color = new Color(1f, 0.67f, 0.2f, glowA);
            GUI.DrawTexture(new Rect(sx - 12 * s * z, baseY - 12 * s * z, 24 * s * z, 16 * s * z), texElite);
            GUI.color = Color.white;
        }

        string name = mon.name;

        if (name.Contains("史莱姆"))
        {
            float squish = Mathf.Sin(time * 0.015f) * 2f * z;
            GUI.DrawTexture(new Rect(sx - 8 * s * z + squish, baseY - 8 * s * z, 16 * s * z - squish * 2, 10 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 4 * z, baseY - 5 * z, 2 * z, 2 * z), texWhite);
            GUI.DrawTexture(new Rect(sx + 2 * z, baseY - 5 * z, 2 * z, 2 * z), texWhite);
        }
        else if (name.Contains("蝙蝠") || name.Contains("哥布林"))
        {
            GUI.DrawTexture(new Rect(sx - 5 * s * z, baseY - 12 * s * z, 10 * s * z, 10 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 10 * s * z, baseY - 10 * s * z, 5 * s * z, 5 * s * z), mat);
            GUI.DrawTexture(new Rect(sx + 5 * s * z, baseY - 10 * s * z, 5 * s * z, 5 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 10 * s * z, 2 * z, 2 * z), texRed);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 10 * s * z, 2 * z, 2 * z), texRed);
        }
        else if (name.Contains("骷髅") || name.Contains("僵尸"))
        {
            GUI.DrawTexture(new Rect(sx - 5 * s * z, baseY - 22 * s * z, 10 * s * z, 7 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 4 * s * z, baseY - 15 * s * z, 8 * s * z, 12 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 19 * s * z, 2 * z, 2 * z), texRed);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 19 * s * z, 2 * z, 2 * z), texRed);
        }
        else if (name.Contains("毒蛛"))
        {
            GUI.DrawTexture(new Rect(sx - 6 * s * z, baseY - 8 * s * z, 12 * s * z, 8 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 6 * s * z, 2 * z, 2 * z), texRed);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 6 * s * z, 2 * z, 2 * z), texRed);
        }
        else if (name.Contains("怨灵") || name.Contains("幽魂"))
        {
            float bobY = Mathf.Sin(time * 0.008f) * 4f * z;
            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.DrawTexture(new Rect(sx - 6 * s * z, baseY - 20 * s * z + bobY, 12 * s * z, 18 * s * z), mat);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 15 * s * z + bobY, 3 * z, 3 * z), texWhite);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 15 * s * z + bobY, 3 * z, 3 * z), texWhite);
        }
        else if (name.Contains("法师") || name.Contains("巫妖"))
        {
            GUI.DrawTexture(new Rect(sx - 6 * s * z, baseY - 26 * s * z, 12 * s * z, 5 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 5 * s * z, baseY - 21 * s * z, 10 * s * z, 7 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 6 * s * z, baseY - 14 * s * z, 12 * s * z, 14 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 19 * s * z, 2 * z, 2 * z), texRed);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 19 * s * z, 2 * z, 2 * z), texRed);
        }
        else if (name.Contains("宝箱怪"))
        {
            GUI.DrawTexture(new Rect(sx - 7 * s * z, baseY - 12 * s * z, 14 * s * z, 10 * s * z), texCrate);
            GUI.DrawTexture(new Rect(sx - 7 * s * z, baseY - 14 * s * z, 14 * s * z, 4 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 2 * z, baseY - 10 * s * z, 3 * z, 3 * z), texYellow);
        }
        else if (name.Contains("恶魔") || name.Contains("死神"))
        {
            GUI.DrawTexture(new Rect(sx - 6 * s * z, baseY - 24 * s * z, 12 * s * z, 7 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 7 * s * z, baseY - 17 * s * z, 14 * s * z, 17 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 7 * s * z, baseY - 30 * s * z, 4 * s * z, 7 * s * z), texBlack);
            GUI.DrawTexture(new Rect(sx + 3 * s * z, baseY - 30 * s * z, 4 * s * z, 7 * s * z), texBlack);
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 21 * s * z, 3 * z, 2 * z), texRed);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 21 * s * z, 3 * z, 2 * z), texRed);
        }
        else
        {
            GUI.DrawTexture(new Rect(sx - 5 * s * z, baseY - 20 * s * z, 10 * s * z, 7 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 6 * s * z, baseY - 13 * s * z, 12 * s * z, 14 * s * z), mat);
            GUI.DrawTexture(new Rect(sx - 3 * z, baseY - 17 * s * z, 2 * z, 2 * z), texRed);
            GUI.DrawTexture(new Rect(sx + 1 * z, baseY - 17 * s * z, 2 * z, 2 * z), texRed);
        }

        if (mon.tier == MonsterTier.Boss)
        {
            int bfs = Mathf.RoundToInt(12 * z);
            GUI.Label(new Rect(sx - 16 * z, baseY - 36 * s * z, 40 * z, 16 * z), "BOSS",
                new GUIStyle(GUI.skin.label) { fontSize = bfs, fontStyle = FontStyle.Bold, normal = { textColor = Color.red } });
        }

        float barW = 36 * s * z;
        float pct = (float)mon.hp / mon.maxHp;
        Color hpCol = pct > 0.5f ? Color.green : pct > 0.25f ? Color.yellow : Color.red;
        GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
        GUI.DrawTexture(new Rect(sx - barW / 2, baseY - 26 * s * z, barW, 4 * z), texBlack);
        GUI.color = hpCol;
        GUI.DrawTexture(new Rect(sx - barW / 2, baseY - 26 * s * z, barW * pct, 4 * z), texGreen);
        GUI.color = Color.white;
    }
}
