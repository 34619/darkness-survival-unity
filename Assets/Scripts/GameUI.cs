// ============================================================
// Darkness Survival — Game UI (Prototype)
// Immediate-mode OnGUI for rapid prototyping
// Ported from game.html + level.html UI
// ============================================================
using System.Collections.Generic;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    GameManager gm;
    bool shopSellMode = false;
    GUIStyle headerStyle, logStyle, statStyle, buttonStyle, redStyle, goldStyle;
    Vector2 scrollLog, scrollShop, scrollBag, scrollCraft;
    int selectedBagIndex = -1;
    int selectedCraftIndex = -1;
    bool stylesInit = false;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null) gm = FindObjectOfType<GameManager>();
        if (gm != null) gm.OnStateChanged += () => { selectedBagIndex = -1; selectedCraftIndex = -1; };
    }

    void InitStyles()
    {
        if (stylesInit) return;
        stylesInit = true;

        headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        logStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = true };
        statStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fixedHeight = 32 };

        redStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = new Color(0.8f, 0.2f, 0.2f) } };
        goldStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = new Color(0.8f, 0.7f, 0.2f) } };
    }

    void OnGUI()
    {
        if (gm == null) { gm = FindObjectOfType<GameManager>(); if (gm == null) return; }
        InitStyles();

        switch (gm.state)
        {
            case GameState.Menu: DrawMenu(); break;
            case GameState.Play: DrawPlay(); break;
            case GameState.Dead: DrawDeath(); break;
            case GameState.Shop: DrawPlay(); DrawShop(); break;
            case GameState.Inventory: DrawPlay(); DrawInventory(); break;
            case GameState.Crafting: DrawPlay(); DrawCrafting(); break;
        }
    }

    // ── Menu ──────────────────────────────────────────────────

    void DrawMenu()
    {
        float w = 400, h = 300;
        float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
        GUI.Box(new Rect(x, y, w, h), "");

        GUI.Label(new Rect(x, y + 20, w, 40), "黑暗生存", headerStyle);
        GUI.Label(new Rect(x, y + 60, w, 20), "Darkness Survival", new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.gray } });

        if (GUI.Button(new Rect(x + 100, y + 100, 200, 40), "开始游戏", buttonStyle))
            gm.NewGame();

        if (gm.HasSave())
        {
            if (GUI.Button(new Rect(x + 100, y + 150, 200, 40), "继续游戏", buttonStyle))
                gm.LoadGame();
        }

        GUI.Label(new Rect(x + 50, y + 220, 300, 20), "WASD/方向键 移动 | I 背包 | C 制作",
            new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.gray } });
    }

    // ── Play ──────────────────────────────────────────────────

    static Texture2D _bgTex;
    static Texture2D GetBgTex()
    {
        if (_bgTex == null) { _bgTex = new Texture2D(1, 1); _bgTex.SetPixel(0, 0, new Color(0.04f, 0.04f, 0.04f, 0.92f)); _bgTex.Apply(); }
        return _bgTex;
    }

    void DrawPlay()
    {
        var p = gm.player;

        // ─ Top bar (solid bg) ─
        GUI.depth = 1;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, 36), GetBgTex());
        GUI.Label(new Rect(10, 8, 60, 20), $"F{p.floor}", redStyle);
        GUI.Label(new Rect(70, 8, 50, 20), $"Lv.{p.level}");
        GUI.Label(new Rect(120, 8, 120, 20), $"HP {p.hp}/{p.GetTotalMaxHp()}", redStyle);
        GUI.Label(new Rect(240, 8, 80, 20), $"ATK {p.GetTotalAtk()}");
        GUI.Label(new Rect(320, 8, 80, 20), $"DEF {p.GetTotalDef()}");
        GUI.Label(new Rect(410, 8, 80, 20), $"饱 {Mathf.RoundToInt(p.hunger)}", new GUIStyle(statStyle) { normal = { textColor = new Color(0.8f, 0.5f, 0.1f) } });
        GUI.Label(new Rect(490, 8, 80, 20), $"渴 {Mathf.RoundToInt(p.thirst)}", new GUIStyle(statStyle) { normal = { textColor = new Color(0.2f, 0.4f, 0.8f) } });
        GUI.Label(new Rect(570, 8, 80, 20), $"温 {p.temp:F0}°");
        GUI.Label(new Rect(660, 8, 80, 20), $"金 {p.currency}", goldStyle);

        // ─ Diary (right side, below minimap) ─
        float diaryW = 200;
        float diaryH = 140;
        float diaryX = Screen.width - diaryW - 4;
        float diaryY = 40 + gm.dungeon.height * 3 + 8; // below minimap
        GUI.DrawTexture(new Rect(diaryX, diaryY, diaryW, diaryH), GetBgTex());
        GUI.Box(new Rect(diaryX, diaryY, diaryW, diaryH), "");
        GUI.Label(new Rect(diaryX + 4, diaryY + 2, diaryW - 8, 16),
            "日志", new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.7f, 0.7f, 0.5f) } });
        scrollLog = GUILayout.BeginScrollView(scrollLog, GUILayout.Width(diaryW), GUILayout.Height(diaryH - 20));
        GUILayout.BeginArea(new Rect(diaryX + 4, diaryY + 18, diaryW - 8, diaryH - 22));
        int logStart = Mathf.Max(0, gm.diary.Count - 10);
        for (int i = logStart; i < gm.diary.Count; i++)
            GUILayout.Label(gm.diary[i], logStyle);
        GUILayout.EndArea();
        GUILayout.EndScrollView();

        // ─ D-pad (bottom left) ─
        float dpadSize = 100;
        float dpadX = 20;
        float dpadY = Screen.height - dpadSize - 50;
        float btnSz = dpadSize / 3f;
        GUI.DrawTexture(new Rect(dpadX, dpadY, dpadSize, dpadSize), GetBgTex());
        // Up
        if (GUI.Button(new Rect(dpadX + btnSz, dpadY, btnSz, btnSz), "▲", buttonStyle)) gm.MovePlayer(0, -1);
        // Down
        if (GUI.Button(new Rect(dpadX + btnSz, dpadY + btnSz * 2, btnSz, btnSz), "▼", buttonStyle)) gm.MovePlayer(0, 1);
        // Left
        if (GUI.Button(new Rect(dpadX, dpadY + btnSz, btnSz, btnSz), "◄", buttonStyle)) gm.MovePlayer(-1, 0);
        // Right
        if (GUI.Button(new Rect(dpadX + btnSz * 2, dpadY + btnSz, btnSz, btnSz), "►", buttonStyle)) gm.MovePlayer(1, 0);

        // ─ Bottom buttons (solid bg) ─
        float btnY = Screen.height - 36;
        float btnW = Screen.width / 5f;
        GUI.DrawTexture(new Rect(0, btnY, Screen.width, 36), GetBgTex());

        if (GUI.Button(new Rect(0, btnY, btnW, 36), "背包 [I]", buttonStyle))
            gm.OpenInventory();
        if (GUI.Button(new Rect(btnW, btnY, btnW, 36), "制作 [C]", buttonStyle))
            gm.OpenCrafting();
        if (GUI.Button(new Rect(btnW * 2, btnY, btnW, 36), "属性 [T]", buttonStyle))
            ShowStats = !ShowStats;
        if (GUI.Button(new Rect(btnW * 3, btnY, btnW, 36), "商店", buttonStyle))
        {
            int px = gm.playerX, py = gm.playerY;
            bool nearShop = gm.dungeon.grid[px, py] == 4;
            if (!nearShop)
            {
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = px + dx, ny = py + dy;
                        if (nx >= 0 && nx < gm.dungeon.width && ny >= 0 && ny < gm.dungeon.height)
                            if (gm.dungeon.grid[nx, ny] == 4) nearShop = true;
                    }
            }
            if (nearShop)
            {
                gm.state = GameState.Shop;
                gm.OnStateChanged?.Invoke();
            }
        }
        if (GUI.Button(new Rect(btnW * 4, btnY, btnW, 36), "保存", buttonStyle))
            gm.SaveGame();

        // Quick-use hotbar
        string[] quickItems = { "health_potion", "bread", "water" };
        string[] quickNames = { "药水", "面包", "净水" };
        float hotX = Screen.width / 2 - 130;
        float hotY = btnY - 36;
        GUI.DrawTexture(new Rect(hotX - 5, hotY - 2, 275, 34), GetBgTex());
        for (int qi = 0; qi < quickItems.Length; qi++)
        {
            int count = gm.player.CountItem(quickItems[qi]);
            GUI.enabled = count > 0;
            string label = count > 0 ? $"{quickNames[qi]} x{count}" : quickNames[qi];
            if (GUI.Button(new Rect(hotX + qi * 90, hotY, 85, 30), label, buttonStyle))
                gm.UseItem(quickItems[qi]);
            GUI.enabled = true;
        }

        // Stats popup
        if (ShowStats) DrawStats();

        // Minimap
        DrawMinimap();
    }

    bool ShowStats = false;

    void DrawMinimap()
    {
        if (gm.dungeon == null || gm.fog == null) return;

        int mapW = gm.dungeon.width, mapH = gm.dungeon.height;
        float pixelSize = 3f;
        float mmW = mapW * pixelSize, mmH = mapH * pixelSize;
        float mmX = Screen.width - mmW - 4, mmY = 40;

        // Background
        GUI.color = new Color(0.02f, 0.02f, 0.02f, 0.9f);
        GUI.DrawTexture(new Rect(mmX - 2, mmY - 2, mmW + 4, mmH + 4), Texture2D.whiteTexture);

        for (int y = 0; y < mapH; y++)
        {
            for (int x = 0; x < mapW; x++)
            {
                int vis = gm.fog[x, y];
                if (vis == 0) continue;

                int tile = gm.dungeon.grid[x, y];
                bool isCurrent = vis == 2;

                Color c;
                switch (tile)
                {
                    case 1: c = isCurrent ? new Color(0.25f, 0.15f, 0.3f) : new Color(0.12f, 0.08f, 0.15f); break;
                    case 2: c = new Color(0.2f, 0.8f, 0.3f); break;
                    case 3: c = new Color(0.8f, 0.5f, 0.2f); break;
                    case 4: c = new Color(0.6f, 0.3f, 0.8f); break;
                    case 5: c = new Color(0.8f, 0.1f, 0.1f); break;
                    default: c = isCurrent ? new Color(0.2f, 0.18f, 0.14f) : new Color(0.1f, 0.09f, 0.07f); break;
                }

                GUI.color = c;
                GUI.DrawTexture(new Rect(mmX + x * pixelSize, mmY + (mapH - 1 - y) * pixelSize, pixelSize, pixelSize), Texture2D.whiteTexture);
            }
        }

        // Monsters (visible only)
        foreach (var m in gm.monsters)
        {
            if (!m.alive || gm.fog[m.x, m.y] != 2) continue;
            GUI.color = m.tier == MonsterTier.Boss ? Color.red :
                         m.tier == MonsterTier.Elite ? new Color(1f, 0.7f, 0f) :
                                                       new Color(0.9f, 0.3f, 0.2f);
            GUI.DrawTexture(new Rect(mmX + m.x * pixelSize, mmY + (mapH - 1 - m.y) * pixelSize, pixelSize, pixelSize), Texture2D.whiteTexture);
        }

        // Player
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(mmX + gm.playerX * pixelSize - 1, mmY + (mapH - 1 - gm.playerY) * pixelSize - 1, pixelSize + 2, pixelSize + 2), Texture2D.whiteTexture);

        GUI.color = Color.white;
    }

    void DrawStats()
    {
        var p = gm.player;
        float w = 260, h = 260;
        float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
        GUI.Box(new Rect(x, y, w, h), "");

        float row = y + 10;
        void StatRow(string label, string val) { GUI.Label(new Rect(x + 10, row, 100, 20), label); GUI.Label(new Rect(x + 120, row, 120, 20), val); row += 22; }

        StatRow("等级", $"Lv.{p.level}");
        StatRow("生命", $"{p.hp}/{p.GetTotalMaxHp()}");
        StatRow("攻击", $"{p.baseAtk} (+{p.GetTotalAtk() - p.baseAtk} 装备)");
        StatRow("防御", $"{p.baseDef} (+{p.GetTotalDef() - p.baseDef} 装备)");
        StatRow("经验", $"{p.xp}/{GameDatabase.GetXPForLevel(p.level)}");
        StatRow("楼层", $"{p.floor}");
        StatRow("金币", $"{p.currency}");
        StatRow("击杀", $"{p.kills}");
        StatRow("视野", $"{p.vision}");
        StatRow("怪物倍率", $"x{GameDatabase.GetStatMultiplier(p.floor):F1}");

        if (GUI.Button(new Rect(x + 60, y + h - 36, 140, 28), "关闭"))
            ShowStats = false;
    }

    // ── Inventory ─────────────────────────────────────────────

    void DrawInventory()
    {
        float w = Screen.width * 0.5f;
        float h = Screen.height * 0.7f;
        float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
        GUI.Box(new Rect(x, y, w, h), "");

        GUI.Label(new Rect(x, y + 8, w, 28), "背包", headerStyle);

        // Equipment (8 slots, 2 rows)
        float eqY = y + 40;
        string EqName(string id) => !string.IsNullOrEmpty(id) && GameDatabase.Items.TryGetValue(id, out var d) ? d.name : "无";
        string[] eqLabels = { "武器", "护甲", "头盔", "盾牌", "靴子", "戒指", "项链", "腰带" };
        string[] eqIds = { gm.player.eqWeapon, gm.player.eqArmor, gm.player.eqHelmet, gm.player.eqShield,
                           gm.player.eqBoots, gm.player.eqRing, gm.player.eqNecklace, gm.player.eqBelt };
        for (int row = 0; row < 2; row++)
        {
            string line = "";
            for (int col = 0; col < 4; col++)
            {
                int idx = row * 4 + col;
                line += $"{eqLabels[idx]}:{EqName(eqIds[idx])}";
                if (col < 3) line += "  ";
            }
            GUI.Label(new Rect(x + 20, eqY + row * 18, w - 40, 18), line);
        }

        // Grid
        float gridY = eqY + 42;
        float cellSize = 44;
        float gridW = cellSize * 6 + 8;
        float gridX = x + 20;

        GUI.Box(new Rect(gridX, gridY, gridW, cellSize * 4 + 8), "");

        var inv = gm.player.inventory;
        for (int i = 0; i < 24; i++)
        {
            int col = i % 6, row = i / 6;
            float cx = gridX + 4 + col * cellSize;
            float cy = gridY + 4 + row * cellSize;

            if (i < inv.Count)
            {
                var slot = inv[i];
                bool sel = selectedBagIndex == i;

                // Quality border color
                Color borderColor = Color.gray;
                if (GameDatabase.Items.TryGetValue(slot.itemId, out var itemDef))
                {
                    switch (itemDef.quality)
                    {
                        case Quality.Common: borderColor = new Color(0.4f, 0.6f, 0.8f); break;
                        case Quality.Uncommon: borderColor = new Color(0.4f, 0.8f, 0.4f); break;
                        case Quality.Rare: borderColor = new Color(0.4f, 0.4f, 0.9f); break;
                        case Quality.Epic: borderColor = new Color(0.6f, 0.2f, 0.8f); break;
                        case Quality.Legendary: borderColor = new Color(0.9f, 0.6f, 0.1f); break;
                        default: borderColor = Color.gray; break;
                    }
                }

                GUI.color = sel ? new Color(0.3f, 0.2f, 0.1f) : new Color(0.12f, 0.12f, 0.12f);
                GUI.DrawTexture(new Rect(cx, cy, cellSize - 2, cellSize - 2), Texture2D.whiteTexture);
                GUI.color = borderColor;
                GUI.DrawTexture(new Rect(cx, cy, cellSize - 2, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx, cy + cellSize - 4, cellSize - 2, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx, cy, 2, cellSize - 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + cellSize - 4, cy, 2, cellSize - 2), Texture2D.whiteTexture);
                GUI.color = Color.white;

                string label = itemDef != null ? itemDef.name[0].ToString() : "?";
                GUI.Label(new Rect(cx, cy, cellSize - 2, cellSize - 2), label,
                    new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 });

                if (slot.count > 1)
                    GUI.Label(new Rect(cx + cellSize - 16, cy + cellSize - 16, 14, 14), slot.count.ToString(),
                        new GUIStyle(GUI.skin.label) { fontSize = 10, normal = { textColor = Color.white } });

                if (GUI.Button(new Rect(cx, cy, cellSize - 2, cellSize - 2), "", GUIStyle.none))
                    selectedBagIndex = i;
            }
        }

        // Detail panel
        float detailX = gridX + gridW + 10;
        float detailW = w - gridW - 50;
        float detailY = gridY;

        if (selectedBagIndex >= 0 && selectedBagIndex < inv.Count)
        {
            var slot = inv[selectedBagIndex];
            if (GameDatabase.Items.TryGetValue(slot.itemId, out var def))
            {
                GUI.Box(new Rect(detailX, detailY, detailW, 160), "");
                GUI.Label(new Rect(detailX + 8, detailY + 8, detailW - 16, 20), def.name, new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });
                GUI.Label(new Rect(detailX + 8, detailY + 30, detailW - 16, 18), $"{def.type}  x{slot.count}");

                string stats = "";
                if (def.atkBonus > 0) stats += $"ATK+{def.atkBonus} ";
                if (def.defBonus > 0) stats += $"DEF+{def.defBonus} ";
                if (def.hpBonus > 0) stats += $"HP+{def.hpBonus} ";
                if (def.healAmount > 0) stats += $"恢复HP {def.healAmount} ";
                if (def.hungerAmount > 0) stats += $"饥饿+{def.hungerAmount} ";
                if (def.thirstAmount > 0) stats += $"口渴+{def.thirstAmount} ";
                if (def.tempAmount > 0) stats += $"体温+{def.tempAmount} ";
                if (def.combatDamage > 0) stats += $"战斗伤害{def.combatDamage} ";
                if (!string.IsNullOrEmpty(stats))
                    GUI.Label(new Rect(detailX + 8, detailY + 52, detailW - 16, 20), stats,
                        new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.3f, 0.8f, 0.3f) } });

                GUI.Label(new Rect(detailX + 8, detailY + 74, detailW - 16, 40), def.desc,
                    new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.gray }, wordWrap = true });

                // Buttons
                float by = detailY + 120;
                if (def.type == ItemType.Consumable && GUI.Button(new Rect(detailX + 8, by, 70, 28), "使用"))
                {
                    gm.UseItem(slot.itemId);
                    if (selectedBagIndex >= gm.player.inventory.Count) selectedBagIndex = -1;
                }
                bool isEquip = def.type != ItemType.Consumable && def.type != ItemType.Material;
                if (isEquip && GUI.Button(new Rect(detailX + 8, by, 70, 28), "装备"))
                {
                    gm.UseItem(slot.itemId);
                    if (selectedBagIndex >= gm.player.inventory.Count) selectedBagIndex = -1;
                }
                if (GUI.Button(new Rect(detailX + 88, by, 70, 28), "丢弃"))
                {
                    gm.player.RemoveItem(slot.itemId);
                    if (selectedBagIndex >= gm.player.inventory.Count) selectedBagIndex = -1;
                }
            }
        }

        if (GUI.Button(new Rect(x + w - 80, y + h - 36, 70, 28), "关闭"))
            gm.CloseInventory();
    }

    // ── Crafting ──────────────────────────────────────────────

    void DrawCrafting()
    {
        float w = 400, h = 380;
        float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
        GUI.Box(new Rect(x, y, w, h), "");

        GUI.Label(new Rect(x, y + 8, w, 28), "制作", headerStyle);

        var recipes = GameDatabase.Recipes.FindAll(r => gm.player.unlockedRecipes.Contains(r.id));

        float listY = y + 44;
        float listH = 160;
        GUI.Box(new Rect(x + 10, listY, w - 20, listH), "");
        GUILayout.BeginArea(new Rect(x + 14, listY + 4, w - 28, listH - 8));
        scrollCraft = GUILayout.BeginScrollView(scrollCraft);
        for (int i = 0; i < recipes.Count; i++)
        {
            var r = recipes[i];
            bool can = gm.player.CanCraft(r);
            Color c = can ? Color.white : Color.gray;
            string status = can ? "✅" : "❌";
            if (GUILayout.Button($"{status} {r.name}", new GUIStyle(GUI.skin.button) { normal = { textColor = c } }))
                selectedCraftIndex = i;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // Recipe detail
        if (selectedCraftIndex >= 0 && selectedCraftIndex < recipes.Count)
        {
            var r = recipes[selectedCraftIndex];
            float dy = listY + listH + 10;
            GUI.Label(new Rect(x + 20, dy, w - 40, 22), r.name, new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });

            string mats = "";
            foreach (var m in r.materials)
            {
                int have = gm.player.CountItem(m.itemId);
                string matName = GameDatabase.Items.TryGetValue(m.itemId, out var md) ? md.name : m.itemId;
                string mark = have >= m.count ? "✅" : "❌";
                mats += $"{mark} {matName} x{m.count} (有:{have})\n";
            }
            GUI.Label(new Rect(x + 20, dy + 26, w - 40, 60), mats, logStyle);

            bool canCraft = gm.player.CanCraft(r);
            GUI.enabled = canCraft;
            if (GUI.Button(new Rect(x + 130, dy + 90, 140, 32), "制作", buttonStyle))
                gm.CraftItem(r);
            GUI.enabled = true;
        }

        if (GUI.Button(new Rect(x + w - 80, y + h - 36, 70, 28), "关闭"))
            gm.CloseCrafting();
    }

    // ── Shop ──────────────────────────────────────────────────

    void DrawShop()
    {
        float w = 420, h = 400;
        float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
        GUI.Box(new Rect(x, y, w, h), "");

        GUI.Label(new Rect(x, y + 8, w, 28), "商店", headerStyle);
        GUI.Label(new Rect(x + 20, y + 36, w - 40, 22), $"金币: {gm.player.currency}", goldStyle);

        // Buy/Sell tabs
        if (GUI.Button(new Rect(x + 20, y + 60, 80, 26), "购买"))
            shopSellMode = false;
        if (GUI.Button(new Rect(x + 110, y + 60, 80, 26), "出售"))
            shopSellMode = true;

        // Highlight active tab
        GUI.Label(new Rect(x + (shopSellMode ? 110 : 20), y + 86, 80, 2), "—",
            new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, normal = { textColor = Color.yellow } });

        float itemY = y + 96;

        if (!shopSellMode)
        {
            // Buy mode
            var shopItems = GameDatabase.GetShopInventory(gm.player.floor);
            for (int i = 0; i < shopItems.Count; i++)
            {
                string id = shopItems[i];
                if (!GameDatabase.Items.TryGetValue(id, out var def)) continue;
                int price = GameDatabase.GetShopPrice(id, gm.player.floor);
                bool canBuy = gm.player.currency >= price;

                GUI.Label(new Rect(x + 20, itemY + i * 30, 160, 26), $"{def.name} - {def.desc}");
                GUI.Label(new Rect(x + 190, itemY + i * 30, 80, 26), $"金{price}", goldStyle);

                GUI.enabled = canBuy;
                if (GUI.Button(new Rect(x + 300, itemY + i * 30, 50, 26), "购买"))
                    gm.BuyItem(id);
                GUI.enabled = true;
            }
        }
        else
        {
            // Sell mode - show player inventory
            var inv = gm.player.inventory;
            int sellCount = 0;
            for (int i = 0; i < inv.Count; i++)
            {
                var slot = inv[i];
                if (!GameDatabase.Items.TryGetValue(slot.itemId, out var def)) continue;
                int price = Mathf.Max(1, GameDatabase.GetShopPrice(slot.itemId, gm.player.floor) / 2);

                GUI.Label(new Rect(x + 20, itemY + sellCount * 30, 160, 26), $"{def.name} x{slot.count}");
                GUI.Label(new Rect(x + 190, itemY + sellCount * 30, 80, 26), $"金{price}", goldStyle);

                if (GUI.Button(new Rect(x + 300, itemY + sellCount * 30, 50, 26), "出售"))
                    gm.SellItem(slot.itemId);
                sellCount++;
            }
            if (sellCount == 0)
                GUI.Label(new Rect(x + 20, itemY, 200, 26), "背包为空");
        }

        if (GUI.Button(new Rect(x + w - 80, y + h - 36, 70, 28), "离开"))
            gm.CloseShop();
    }

    // ── Death ─────────────────────────────────────────────────

    void DrawDeath()
    {
        float w = 450, h = 380;
        float x = (Screen.width - w) / 2, y = (Screen.height - h) / 2;
        GUI.Box(new Rect(x, y, w, h), "");

        GUI.Label(new Rect(x, y + 20, w, 40), "你已死亡", new GUIStyle(headerStyle) { normal = { textColor = new Color(0.8f, 0.2f, 0.2f) } });
        GUI.Label(new Rect(x, y + 55, w, 20), "黑暗吞噬了你的灵魂...", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.gray } });

        var p = gm.player;
        string stats = $"到达层数: {p.floor}  等级: Lv.{p.level}  击杀: {p.kills}  第 {p.runCount} 次运行";
        GUI.Label(new Rect(x + 20, y + 85, w - 40, 20), stats, new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter });

        // Achievements
        float achY = y + 115;
        GUI.Label(new Rect(x + 20, achY, w - 40, 20), "成就", new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter });
        achY += 25;
        var allAch = AchievementSystem.GetAll();
        int shown = 0;
        foreach (var a in allAch)
        {
            if (shown >= 6) break;
            Color c = a.unlocked ? new Color(1f, 0.85f, 0.2f) : new Color(0.4f, 0.4f, 0.4f);
            string prefix = a.unlocked ? "★" : "☆";
            GUI.Label(new Rect(x + 30, achY + shown * 22, w - 60, 20),
                $"{prefix} {a.name} - {a.desc} ({a.reward})",
                new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = c } });
            shown++;
        }

        if (GUI.Button(new Rect(x + 125, y + h - 45, 200, 36), "再次挑战", buttonStyle))
            gm.NewGame();
    }

    // ── Keyboard Input ────────────────────────────────────────

    void Update()
    {
        if (gm == null) return;
        if (gm.state == GameState.Play)
        {
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) gm.MovePlayer(0, -1);
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) gm.MovePlayer(0, 1);
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) gm.MovePlayer(-1, 0);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) gm.MovePlayer(1, 0);
            if (Input.GetKeyDown(KeyCode.I)) gm.OpenInventory();
            if (Input.GetKeyDown(KeyCode.C)) gm.OpenCrafting();
            if (Input.GetKeyDown(KeyCode.T)) ShowStats = !ShowStats;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (gm.state == GameState.Inventory) gm.CloseInventory();
            else if (gm.state == GameState.Crafting) gm.CloseCrafting();
            else if (gm.state == GameState.Shop) gm.CloseShop();
            else ShowStats = false;
        }
    }
}
