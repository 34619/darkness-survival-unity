// ============================================================
// Darkness Survival — Game Manager
// Central orchestrator, ported from game.js main loop
// ============================================================
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Tile Sprites (assign in Inspector)")]
    public Sprite floorSprite;
    public Sprite wallSprite;
    public Sprite stairsSprite;
    public Sprite resourceSprite;
    public Sprite shopSprite;
    public Sprite bossSprite;
    public Sprite playerSprite;

    [Header("Config")]
    public int tileSize = 1;

    // ── State ─────────────────────────────────────────────────
    public GameState state = GameState.Menu;
    public PlayerState player = new PlayerState();
    public DungeonData dungeon;
    public List<MonsterInstance> monsters = new List<MonsterInstance>();
    public List<Vector2Int> groundItems = new List<Vector2Int>();
    public List<string> groundItemIds = new List<string>();
    public int[,] fog; // 0=hidden, 1=seen, 2=visible
    public List<string> diary = new List<string>();

    public string pendingAction; // "shop", "inventory", "crafting"

    // ── Events (UI subscribes) ────────────────────────────────
    public System.Action OnStateChanged;
    public System.Action<string> OnDiaryEntry;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        GameDatabase.Init();
    }

    void Start()
    {
        // Auto-create renderer if missing
        if (FindObjectOfType<GameRenderer>() == null)
        {
            var rendObj = new GameObject("GameRenderer");
            rendObj.AddComponent<GameRenderer>();
        }
        // Auto-attach screen shake to camera
        if (Camera.main != null && Camera.main.GetComponent<ScreenShake>() == null)
            Camera.main.gameObject.AddComponent<ScreenShake>();
        // Auto-attach floating text
        if (FindObjectOfType<FloatingText>() == null)
            gameObject.AddComponent<FloatingText>();
        // Auto-attach audio manager
        if (FindObjectOfType<AudioManager>() == null)
            gameObject.AddComponent<AudioManager>();
        // Auto-start game
        NewGame();
    }

    // ── Game Flow ─────────────────────────────────────────────

    public void NewGame()
    {
        player = new PlayerState();
        player.runCount++;
        player.InitStarterKit();
        state = GameState.Play;
        InitFloor();
        OnStateChanged?.Invoke();
    }

    public void InitFloor()
    {
        var config = GameDatabase.GetFloorConfig(player.floor);
        dungeon = DungeonGenerator.Generate(config.width, config.height, config);

        // Init fog
        fog = new int[dungeon.width, dungeon.height];
        player.vision = 3 + GetVisionBonus();
        RevealFog(1, 1, player.vision);

        // Spawn monsters
        monsters = DungeonGenerator.SpawnMonsters(config, player.floor);

        // Place monsters on map
        var freeTiles = GetPlaceableTiles();
        int mi = 0;
        for (int i = 0; i < monsters.Count && mi < freeTiles.Count; i++, mi++)
        {
            monsters[i].x = freeTiles[mi].x;
            monsters[i].y = freeTiles[mi].y;
        }

        // Place ground items
        groundItems.Clear();
        groundItemIds.Clear();
        string[] itemPool = { "health_potion", "bread", "torch", "herb", "wood", "ore", "crystal_shard" };
        int itemCount = 2 + Random.Range(0, 3);
        for (int i = 0; i < itemCount && mi < freeTiles.Count; i++, mi++)
        {
            groundItems.Add(freeTiles[mi]);
            groundItemIds.Add(itemPool[Random.Range(0, itemPool.Length)]);
        }

        diary.Clear();
        AddDiary($"第 {player.floor} 层 — {config.desc}");
    }

    List<Vector2Int> GetPlaceableTiles()
    {
        var list = new List<Vector2Int>();
        for (int y = 1; y < dungeon.height - 1; y++)
            for (int x = 1; x < dungeon.width - 1; x++)
                if (dungeon.grid[x, y] == 0 && !(x == 1 && y == 1))
                    list.Add(new Vector2Int(x, y));

        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    // ── Movement ──────────────────────────────────────────────

    public bool TryMove(int dx, int dy)
    {
        if (state != GameState.Play) return false;
        return MovePlayer(dx, dy);
    }

    // Track player position
    [HideInInspector] public int playerX = 1, playerY = 1;

    public bool MovePlayer(int dx, int dy)
    {
        if (state != GameState.Play) return false;

        int nx = playerX + dx, ny = playerY + dy;
        if (nx < 0 || nx >= dungeon.width || ny < 0 || ny >= dungeon.height) return false;
        if (dungeon.grid[nx, ny] == 1) return false;

        // Monster collision — bump attack, don't move onto monster
        foreach (var m in monsters)
        {
            if (m.alive && m.x == nx && m.y == ny)
            {
                BumpAttack(m);
                // Still tick survival and monster AI as a turn
                TickSurvival();
                if (state != GameState.Dead) MoveMonsters();
                player.turns++;
                if (player.turns == 100) AchievementSystem.Check("survive_100");
                OnStateChanged?.Invoke();
                return true;
            }
        }

        // Move player
        playerX = nx;
        playerY = ny;
        RevealFog(nx, ny, player.vision);

        int tile = dungeon.grid[nx, ny];

        // Trap check
        if (dungeon.traps != null && dungeon.traps[nx, ny])
        {
            dungeon.traps[nx, ny] = false;
            int trapDmg = Mathf.Max(3, 5 + player.floor * 2);
            player.hp -= trapDmg;
            AddDiary($"踩到陷阱！HP-{trapDmg}");
            ScreenShake.Shake(0.2f, 0.4f);
            FloatingText.Show(new Vector3(playerX, playerY, 0), $"-{trapDmg}", new Color(1f, 0.3f, 0.2f));
            if (player.hp <= 0) { player.hp = 0; Die(); return true; }
        }

        // Stairs
        if (tile == 2)
        {
            player.floor++;
            playerX = 1; playerY = 1;
            InitFloor();
            AddDiary($"进入第 {player.floor} 层");
            if (player.floor >= 3) AchievementSystem.Check("floor_3");
            if (player.floor >= 5) AchievementSystem.Check("floor_5");
            OnStateChanged?.Invoke();
            return true;
        }

        // Resource
        if (tile == 3)
        {
            string[] res = { "wood", "ore", "herb" };
            string r = res[Random.Range(0, res.Length)];
            player.AddItem(r);
            dungeon.grid[nx, ny] = 0;
            AddDiary($"采集了 {GameDatabase.Items[r].name}");
        }

        // Shop
        if (tile == 4)
        {
            state = GameState.Shop;
            AudioManager.PlayShop();
            OnStateChanged?.Invoke();
            return true;
        }

        // Pick up ground items
        for (int i = groundItems.Count - 1; i >= 0; i--)
        {
            if (groundItems[i].x == nx && groundItems[i].y == ny)
            {
                string id = groundItemIds[i];
                player.AddItem(id);
                AddDiary($"拾取了 {GameDatabase.Items[id].name}");
                AudioManager.PlayPickup();
                player.itemsCollected++;
                if (player.itemsCollected >= 30) AchievementSystem.Check("collect_30");
                groundItems.RemoveAt(i);
                groundItemIds.RemoveAt(i);
                break;
            }
        }

        // Survival costs
        TickSurvival();
        if (state == GameState.Dead) { OnStateChanged?.Invoke(); return true; }

        // Monster AI: move monsters toward player
        MoveMonsters();

        // Turn counting
        player.turns++;
        if (player.turns == 100) AchievementSystem.Check("survive_100");

        OnStateChanged?.Invoke();
        return true;
    }

    // ── Bump Combat ─────────────────────────────────────────────
    // Walk into monster → instant damage exchange, no modal

    void BumpAttack(MonsterInstance mon)
    {
        // Player hits monster
        int pAtk = player.GetTotalAtk();
        int pDmg = Mathf.Max(1, pAtk - mon.def);
        mon.hp -= pDmg;
        AudioManager.PlayHit();
        ScreenShake.Shake(0.15f, 0.3f);
        FloatingText.Show(new Vector3(mon.x, mon.y, 0), $"-{pDmg}", new Color(1f, 0.9f, 0.3f));
        AddDiary($"攻击 {mon.name} 造成 {pDmg} 伤害");

        if (mon.hp <= 0)
        {
            mon.alive = false;
            OnMonsterKilled(mon);
            return;
        }

        // Monster retaliates
        int mAtk = mon.atk;
        int mDmg = Mathf.Max(1, mAtk - player.GetTotalDef());
        player.hp -= mDmg;
        ScreenShake.Shake(0.2f, 0.4f);
        FloatingText.Show(new Vector3(playerX, playerY, 0), $"-{mDmg}", Color.red);
        AudioManager.PlayHurt();
        AddDiary($"{mon.name} 反击造成 {mDmg} 伤害");

        if (player.hp <= 0)
        {
            player.hp = 0;
            Die();
        }
    }

    void OnMonsterKilled(MonsterInstance mon)
    {
        player.xp += mon.xp;
        player.kills++;
        player.CheckLevelUp();
        if (player.kills == 1) AchievementSystem.Check("first_kill");
        if (player.level >= 5) AchievementSystem.Check("level_5");

        // Gold drop
        int gold = Mathf.FloorToInt((3 + player.floor * 2 + Random.Range(0, 5)) * AchievementSystem.GetGoldMultiplier());
        player.currency += gold;
        AddDiary($"击败 {mon.name}！+{gold} 金币 +{mon.xp} EXP");
        FloatingText.Show(new Vector3(mon.x, mon.y + 0.5f, 0), $"+{mon.xp}XP", new Color(0.3f, 0.8f, 1f));
        FloatingText.Show(new Vector3(mon.x, mon.y + 0.8f, 0), $"+{gold}G", new Color(1f, 0.85f, 0.2f));

        // Item drop (40%)
        if (Random.value < 0.4f)
        {
            string[] drops = { "health_potion", "bread", "herb", "wood", "ore", "crystal_shard", "beast_hide", "monster_bone" };
            string dr = drops[Random.Range(0, drops.Length)];
            player.AddItem(dr);
            AddDiary($"掉落: {GameDatabase.Items[dr].name}");
        }

        // Boss drops legendary
        if (mon.tier == MonsterTier.Boss)
        {
            AchievementSystem.Check("boss_kill");
            string[] bossDrops = { "crimson_blade", "bone_armor", "void_scythe" };
            string bd = bossDrops[Random.Range(0, bossDrops.Length)];
            player.AddItem(bd);
            AddDiary($"Boss掉落: {GameDatabase.Items[bd].name}！");

            // Unlock recipe
            var locked = GameDatabase.Recipes.FindAll(r => !player.unlockedRecipes.Contains(r.id));
            if (locked.Count > 0)
            {
                var r = locked[Random.Range(0, locked.Count)];
                player.unlockedRecipes.Add(r.id);
                AddDiary($"解锁配方: {r.name}！");
            }
        }

        monsters.RemoveAll(m => !m.alive);
    }

    void TickSurvival()
    {
        player.hunger = Mathf.Max(0, player.hunger - 2);
        player.thirst = Mathf.Max(0, player.thirst - 3);
        player.temp = Mathf.Max(0, player.temp - 0.5f);

        if (player.hunger <= 0) { player.hp -= 3; AddDiary("饥饿！HP-3"); ScreenShake.Shake(); FloatingText.Show(new Vector3(playerX, playerY, 0), "-3", Color.red); }
        if (player.thirst <= 0) { player.hp -= 5; AddDiary("口渴！HP-5"); ScreenShake.Shake(); FloatingText.Show(new Vector3(playerX, playerY, 0), "-5", Color.red); }
        if (player.temp <= 0) { player.hp -= 4; AddDiary("失温！HP-4"); ScreenShake.Shake(); FloatingText.Show(new Vector3(playerX, playerY, 0), "-4", Color.red); }

        if (player.hp <= 0) { player.hp = 0; Die(); }
    }

    // ── Item Usage ────────────────────────────────────────────

    string GetEquipSlot(ItemType type)
    {
        switch (type)
        {
            case ItemType.Weapon: return player.eqWeapon;
            case ItemType.Armor: return player.eqArmor;
            case ItemType.Helmet: return player.eqHelmet;
            case ItemType.Shield: return player.eqShield;
            case ItemType.Boots: return player.eqBoots;
            case ItemType.Ring: return player.eqRing;
            case ItemType.Necklace: return player.eqNecklace;
            case ItemType.Belt: return player.eqBelt;
            default: return null;
        }
    }

    void SetEquipSlot(ItemType type, string itemId)
    {
        switch (type)
        {
            case ItemType.Weapon: player.eqWeapon = itemId; break;
            case ItemType.Armor: player.eqArmor = itemId; break;
            case ItemType.Helmet: player.eqHelmet = itemId; break;
            case ItemType.Shield: player.eqShield = itemId; break;
            case ItemType.Boots: player.eqBoots = itemId; break;
            case ItemType.Ring: player.eqRing = itemId; break;
            case ItemType.Necklace: player.eqNecklace = itemId; break;
            case ItemType.Belt: player.eqBelt = itemId; break;
        }
    }

    public void UseItem(string itemId)
    {
        if (!GameDatabase.Items.TryGetValue(itemId, out var def)) return;

        if (def.type == ItemType.Consumable)
        {
            if (def.healAmount > 0) player.hp = Mathf.Min(player.GetTotalMaxHp(), player.hp + def.healAmount);
            if (def.hungerAmount > 0) player.hunger = Mathf.Min(100, player.hunger + def.hungerAmount);
            if (def.thirstAmount > 0) player.thirst = Mathf.Min(100, player.thirst + def.thirstAmount);
            if (def.tempAmount > 0) player.temp = Mathf.Min(50, player.temp + def.tempAmount);
            if (def.visionBonus > 0) player.vision += def.visionBonus;
            player.RemoveItem(itemId);
            AddDiary($"使用了 {def.name}");
        }
        else if (IsEquipment(def.type))
        {
            string current = GetEquipSlot(def.type);
            if (!string.IsNullOrEmpty(current))
                player.AddItem(current);
            SetEquipSlot(def.type, itemId);
            player.RemoveItem(itemId);
            player.hp = Mathf.Min(player.hp, player.GetTotalMaxHp());
            AddDiary($"装备了 {def.name}");
        }

        OnStateChanged?.Invoke();
    }

    bool IsEquipment(ItemType type)
    {
        return type == ItemType.Weapon || type == ItemType.Armor || type == ItemType.Helmet ||
               type == ItemType.Shield || type == ItemType.Boots || type == ItemType.Ring ||
               type == ItemType.Necklace || type == ItemType.Belt;
    }

    public void BuyItem(string itemId)
    {
        int price = GameDatabase.GetShopPrice(itemId, player.floor);
        if (player.currency < price) return;
        if (!player.AddItem(itemId)) return;
        player.currency -= price;
        AddDiary($"购买了 {GameDatabase.Items[itemId].name}");
        OnStateChanged?.Invoke();
    }

    public void SellItem(string itemId)
    {
        if (!GameDatabase.Items.TryGetValue(itemId, out var def)) return;
        if (!player.RemoveItem(itemId)) return;
        int price = GameDatabase.GetShopPrice(itemId, player.floor) / 2;
        price = Mathf.Max(1, price);
        player.currency += price;
        AddDiary($"出售了 {def.name}，获得 {price} 金币");
        OnStateChanged?.Invoke();
    }

    public void CraftItem(RecipeDef recipe)
    {
        if (!player.Craft(recipe)) return;
        AddDiary($"制作了 {recipe.name}");
        AudioManager.PlayPickup();
        player.itemsCrafted++;
        if (player.itemsCrafted >= 5) AchievementSystem.Check("craft_5");
        OnStateChanged?.Invoke();
    }

    // ── Monster AI ─────────────────────────────────────────────

    void MoveMonsters()
    {
        if (dungeon == null) return;

        foreach (var m in monsters)
        {
            if (!m.alive) continue;

            int dx = playerX - m.x;
            int dy = playerY - m.y;
            int dist = Mathf.Abs(dx) + Mathf.Abs(dy);

            // Only activate monsters within range
            if (dist > 10) continue;

            // Bosses and elites move every turn, normals every other turn
            m.moveTimer++;
            if (m.tier == MonsterTier.Normal && m.moveTimer % 2 != 0) continue;

            // Already adjacent? Don't move (combat triggers on player step)
            if (dist <= 1) continue;

            // Move greedily toward player
            int mx = 0, my = 0;
            if (Mathf.Abs(dx) >= Mathf.Abs(dy))
                mx = dx > 0 ? 1 : -1;
            else
                my = dy > 0 ? 1 : -1;

            int nx = m.x + mx, ny = m.y + my;

            // Check walkable and not occupied by another monster
            if (nx >= 0 && nx < dungeon.width && ny >= 0 && ny < dungeon.height
                && dungeon.grid[nx, ny] != 1 && !IsMonsterAt(nx, ny))
            {
                m.x = nx;
                m.y = ny;
            }
            else
            {
                // Try perpendicular direction
                int altMx = mx == 0 ? 1 : 0;
                int altMy = my == 0 ? 1 : 0;
                if (dx < 0) altMx = -altMx;
                if (dy < 0) altMy = -altMy;

                nx = m.x + altMx;
                ny = m.y + altMy;
                if (nx >= 0 && nx < dungeon.width && ny >= 0 && ny < dungeon.height
                    && dungeon.grid[nx, ny] != 1 && !IsMonsterAt(nx, ny))
                {
                    m.x = nx;
                    m.y = ny;
                }
            }

            // Monster walked into player → start combat
            if (m.x == playerX && m.y == playerY && state == GameState.Play)
            {
                BumpAttack(m);
                return;
            }
        }
    }

    bool IsMonsterAt(int x, int y)
    {
        foreach (var m in monsters)
            if (m.alive && m.x == x && m.y == y) return true;
        return false;
    }

    // ── Fog of War ────────────────────────────────────────────

    void RevealFog(int cx, int cy, int radius)
    {
        if (fog == null) return;
        // Demote visible to seen
        for (int y = 0; y < fog.GetLength(1); y++)
            for (int x = 0; x < fog.GetLength(0); x++)
                if (fog[x, y] == 2) fog[x, y] = 1;

        // Reveal new area
        for (int y = Mathf.Max(0, cy - radius); y <= Mathf.Min(fog.GetLength(1) - 1, cy + radius); y++)
            for (int x = Mathf.Max(0, cx - radius); x <= Mathf.Min(fog.GetLength(0) - 1, cx + radius); x++)
                if (Mathf.Abs(x - cx) + Mathf.Abs(y - cy) <= radius)
                    fog[x, y] = 2;
    }

    int GetVisionBonus()
    {
        int bonus = 0;
        // Check equipped items and torches in inventory
        foreach (var s in player.inventory)
            if (s.itemId == "torch" || s.itemId == "lantern")
                if (GameDatabase.Items.TryGetValue(s.itemId, out var d))
                    bonus += d.visionBonus * Mathf.Min(s.count, 3); // cap bonus from stack
        return bonus;
    }

    // ── Death ─────────────────────────────────────────────────

    void Die()
    {
        state = GameState.Dead;
        DeleteSave(); // Permadeath
        AddDiary("你倒在了黑暗中...");
        OnStateChanged?.Invoke();
    }

    // ── Diary ─────────────────────────────────────────────────

    public void AddDiary(string entry)
    {
        diary.Add(entry);
        if (diary.Count > 50) diary.RemoveAt(0);
        OnDiaryEntry?.Invoke(entry);
    }

    // ── State Helpers ─────────────────────────────────────────

    public void CloseShop() { state = GameState.Play; OnStateChanged?.Invoke(); }
    public void OpenInventory() { state = GameState.Inventory; OnStateChanged?.Invoke(); }
    public void CloseInventory() { state = GameState.Play; OnStateChanged?.Invoke(); }
    public void OpenCrafting() { state = GameState.Crafting; OnStateChanged?.Invoke(); }
    public void CloseCrafting() { state = GameState.Play; OnStateChanged?.Invoke(); }

    // ── Save / Load ───────────────────────────────────────────

    static string SavePath => System.IO.Path.Combine(Application.persistentDataPath, "save.json");

    [System.Serializable]
    class SaveData
    {
        public int floor, hp, maxHp, baseAtk, baseDef, level, xp;
        public float hunger, thirst, temp;
        public int vision, currency, kills, runCount;
        public string eqWeapon, eqArmor, eqHelmet, eqShield, eqBoots, eqRing, eqNecklace, eqBelt;
        public List<InventorySlot> inventory;
        public List<string> unlockedRecipes;
    }

    public void SaveGame()
    {
        var data = new SaveData
        {
            floor = player.floor,
            hp = player.hp,
            maxHp = player.maxHp,
            baseAtk = player.baseAtk,
            baseDef = player.baseDef,
            level = player.level,
            xp = player.xp,
            hunger = player.hunger,
            thirst = player.thirst,
            temp = player.temp,
            vision = player.vision,
            currency = player.currency,
            kills = player.kills,
            runCount = player.runCount,
            eqWeapon = player.eqWeapon,
            eqArmor = player.eqArmor,
            eqHelmet = player.eqHelmet,
            eqShield = player.eqShield,
            eqBoots = player.eqBoots,
            eqRing = player.eqRing,
            eqNecklace = player.eqNecklace,
            eqBelt = player.eqBelt,
            inventory = new List<InventorySlot>(player.inventory),
            unlockedRecipes = new List<string>(player.unlockedRecipes)
        };
        string json = JsonUtility.ToJson(data);
        System.IO.File.WriteAllText(SavePath, json);
        AddDiary("游戏已保存");
        OnStateChanged?.Invoke();
    }

    public bool LoadGame()
    {
        if (!System.IO.File.Exists(SavePath)) return false;
        string json = System.IO.File.ReadAllText(SavePath);
        var data = JsonUtility.FromJson<SaveData>(json);
        if (data == null) return false;

        player = new PlayerState();
        player.floor = data.floor;
        player.hp = data.hp;
        player.maxHp = data.maxHp;
        player.baseAtk = data.baseAtk;
        player.baseDef = data.baseDef;
        player.level = data.level;
        player.xp = data.xp;
        player.hunger = data.hunger;
        player.thirst = data.thirst;
        player.temp = data.temp;
        player.vision = data.vision;
        player.currency = data.currency;
        player.kills = data.kills;
        player.runCount = data.runCount;
        player.eqWeapon = data.eqWeapon;
        player.eqArmor = data.eqArmor;
        player.eqHelmet = data.eqHelmet;
        player.eqShield = data.eqShield;
        player.eqBoots = data.eqBoots;
        player.eqRing = data.eqRing;
        player.eqNecklace = data.eqNecklace;
        player.eqBelt = data.eqBelt;
        player.inventory = data.inventory ?? new List<InventorySlot>();
        player.unlockedRecipes = new HashSet<string>(data.unlockedRecipes ?? new List<string>());

        state = GameState.Play;
        playerX = 1; playerY = 1;
        InitFloor();
        AddDiary("游戏已加载");
        OnStateChanged?.Invoke();
        return true;
    }

    public bool HasSave()
    {
        return System.IO.File.Exists(SavePath);
    }

    public void DeleteSave()
    {
        if (System.IO.File.Exists(SavePath))
            System.IO.File.Delete(SavePath);
    }
}
