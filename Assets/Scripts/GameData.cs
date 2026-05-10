// ============================================================
// Darkness Survival — Game Data Definitions
// Ported from game.js Web prototype (full sync)
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;

// ── Enums ─────────────────────────────────────────────────────

public enum ItemType  { Weapon, Armor, Helmet, Shield, Boots, Ring, Necklace, Belt, Consumable, Material }
public enum Quality   { Common, Uncommon, Rare, Epic, Legendary }
public enum MonsterTier { Normal, Elite, Boss }
public enum TileType  { Floor, Wall, Stairs, Resource, Shop, Boss }
public enum GameState { Menu, Play, Combat, Dead, Shop, Inventory, Crafting }

// ── Item Definition ───────────────────────────────────────────

[Serializable]
public class ItemDef
{
    public string id;
    public string name;
    public string desc;
    public ItemType type;
    public Quality quality;
    public bool stackable;
    public int maxStack = 99;
    public int atkBonus;
    public int defBonus;
    public int hpBonus;
    public int healAmount;
    public int hungerAmount;
    public int thirstAmount;
    public int tempAmount;
    public int visionBonus;
    public int combatDamage; // for bombs
    public string scrollType; // "tp", "reveal", "enchant", "fire"
    public string petType;    // "slime", "bat", "skull"
    public string buffType;   // "atk", "def", "vis"
    public int buffAmount;
    public int buffDuration;
}

// ── Monster Definition ────────────────────────────────────────

[Serializable]
public class MonsterDef
{
    public string id;
    public string name;
    public string icon; // emoji or char
    public int baseHp;
    public int baseAtk;
    public int baseDef;
    public int xp;
    public int minFloor;
    public MonsterTier tier;
    public bool ranged;
    public int range = 1;
}

// ── Boss Skill ────────────────────────────────────────────────

[Serializable]
public class BossSkill
{
    public string name;
    public int cooldown;
    public string effectType; // "heavy", "aoe", "heal", "debuff"
    public float multiplier = 2f;
    public int healAmount;
}

// ── Recipe ────────────────────────────────────────────────────

[Serializable]
public class RecipeDef
{
    public string id;
    public string name;
    public string resultId;
    public int resultCount = 1;
    public List<MaterialEntry> materials = new List<MaterialEntry>();
    public bool unlockedByDefault;
}

[Serializable]
public class MaterialEntry
{
    public string itemId;
    public int count;
}

// ── Floor Config ──────────────────────────────────────────────

[Serializable]
public class FloorConfig
{
    public int width = 15;
    public int height = 15;
    public int minMons = 3;
    public int maxMons = 5;
    public bool hasBoss;
    public bool hasShop;
    public bool hasElite;
    public List<string> enemyPool = new List<string>();
    public string desc;
}

// ── Inventory Slot ────────────────────────────────────────────

[Serializable]
public class InventorySlot
{
    public string itemId;
    public int count;

    public InventorySlot(string id, int n = 1) { itemId = id; count = n; }
}

// ── Monster Instance (runtime) ────────────────────────────────

public class MonsterInstance
{
    public string name;
    public string icon;
    public int hp;
    public int maxHp;
    public int atk;
    public int def;
    public int xp;
    public MonsterTier tier;
    public int x, y;
    public bool alive = true;
    public int moveTimer;
    public bool ranged;
    public int range;
    public List<BossSkill> skills = new List<BossSkill>();
    public List<int> skillTimers = new List<int>();

    public MonsterInstance(MonsterDef mdef, float statMult)
    {
        name = mdef.name;
        icon = mdef.icon;
        hp = maxHp = Mathf.FloorToInt(mdef.baseHp * statMult);
        atk = Mathf.FloorToInt(mdef.baseAtk * statMult);
        def = Mathf.FloorToInt(mdef.baseDef * statMult);
        xp = Mathf.FloorToInt(mdef.xp * statMult);
        tier = mdef.tier;
        ranged = mdef.ranged;
        range = mdef.range;
    }

    public int TakeDamage(int amount)
    {
        if (!alive) return 0;
        int dmg = Mathf.Max(0, amount);
        hp -= dmg;
        if (hp <= 0) { hp = 0; alive = false; }
        return dmg;
    }
}

// ── Static Database ───────────────────────────────────────────

public static class GameDatabase
{
    public static Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>();
    public static Dictionary<string, MonsterDef> Monsters = new Dictionary<string, MonsterDef>();
    public static List<RecipeDef> Recipes = new List<RecipeDef>();
    public static Dictionary<int, FloorConfig> Floors = new Dictionary<int, FloorConfig>();

    static bool _init = false;

    public static void Init()
    {
        if (_init) return;
        _init = true;
        InitItems();
        InitMonsters();
        InitRecipes();
        InitFloors();
    }

    static void AddItem(ItemDef d) => Items[d.id] = d;

    static void InitItems()
    {
        // ── Weapons ──
        AddItem(new ItemDef { id = "old_dagger", name = "旧匕首", desc = "生锈匕首", type = ItemType.Weapon, quality = Quality.Common, atkBonus = 1 });
        AddItem(new ItemDef { id = "rusty_sword", name = "铁剑", desc = "锋利铁剑", type = ItemType.Weapon, quality = Quality.Common, atkBonus = 3 });
        AddItem(new ItemDef { id = "shadow_dagger", name = "暗影匕首", desc = "阴影中的利刃", type = ItemType.Weapon, quality = Quality.Uncommon, atkBonus = 5 });
        AddItem(new ItemDef { id = "crimson_blade", name = "猩红之刃", desc = "散发血腥", type = ItemType.Weapon, quality = Quality.Epic, atkBonus = 8 });
        AddItem(new ItemDef { id = "demon_slayer", name = "灭魔剑", desc = "对Boss+50%伤害", type = ItemType.Weapon, quality = Quality.Legendary, atkBonus = 12, hpBonus = 15 });
        AddItem(new ItemDef { id = "void_scythe", name = "虚空镰刀", desc = "深渊武器，攻击吸血15%", type = ItemType.Weapon, quality = Quality.Legendary, atkBonus = 15 });
        AddItem(new ItemDef { id = "chaos_blade", name = "混沌之刃", desc = "随机额外伤害", type = ItemType.Weapon, quality = Quality.Legendary, atkBonus = 20, hpBonus = 10 });

        // ── Armor ──
        AddItem(new ItemDef { id = "old_clothes", name = "旧衣服", desc = "破旧衣服", type = ItemType.Armor, quality = Quality.Common, defBonus = 1 });
        AddItem(new ItemDef { id = "leather_vest", name = "皮革背心", desc = "结实防具", type = ItemType.Armor, quality = Quality.Common, defBonus = 3 });
        AddItem(new ItemDef { id = "chain_mail", name = "链甲", desc = "金属锁链甲", type = ItemType.Armor, quality = Quality.Uncommon, defBonus = 5, hpBonus = 5 });
        AddItem(new ItemDef { id = "bone_armor", name = "骨甲", desc = "骨头铠甲", type = ItemType.Armor, quality = Quality.Epic, defBonus = 6, hpBonus = 10 });
        AddItem(new ItemDef { id = "dragon_scale", name = "龙鳞甲", desc = "传说级护甲", type = ItemType.Armor, quality = Quality.Legendary, defBonus = 15, hpBonus = 50 });

        // ── Helmets ──
        AddItem(new ItemDef { id = "leather_cap", name = "皮帽", desc = "简单皮帽", type = ItemType.Helmet, quality = Quality.Common, defBonus = 1, hpBonus = 5 });
        AddItem(new ItemDef { id = "iron_helm", name = "铁盔", desc = "坚固铁盔", type = ItemType.Helmet, quality = Quality.Uncommon, defBonus = 3, hpBonus = 10 });
        AddItem(new ItemDef { id = "dark_hood", name = "暗影兜帽", desc = "暗影之力", type = ItemType.Helmet, quality = Quality.Epic, defBonus = 4, hpBonus = 15, atkBonus = 2 });
        AddItem(new ItemDef { id = "shadow_crown", name = "暗影王冠", desc = "视野+1", type = ItemType.Helmet, quality = Quality.Legendary, defBonus = 5, hpBonus = 25, atkBonus = 3 });

        // ── Shields ──
        AddItem(new ItemDef { id = "wooden_shield", name = "木盾", desc = "简易木盾", type = ItemType.Shield, quality = Quality.Common, defBonus = 2 });
        AddItem(new ItemDef { id = "iron_shield", name = "铁盾", desc = "结实铁盾", type = ItemType.Shield, quality = Quality.Uncommon, defBonus = 4, hpBonus = 5 });
        AddItem(new ItemDef { id = "tower_shield", name = "塔盾", desc = "巨型塔盾", type = ItemType.Shield, quality = Quality.Epic, defBonus = 7, hpBonus = 15 });

        // ── Boots ──
        AddItem(new ItemDef { id = "straw_sandals", name = "草鞋", desc = "简陋草鞋", type = ItemType.Boots, quality = Quality.Common, defBonus = 1 });
        AddItem(new ItemDef { id = "leather_boots", name = "皮靴", desc = "结实皮靴", type = ItemType.Boots, quality = Quality.Uncommon, defBonus = 2, hpBonus = 5 });
        AddItem(new ItemDef { id = "shadow_boots", name = "暗影靴", desc = "暗影之力", type = ItemType.Boots, quality = Quality.Epic, defBonus = 4, hpBonus = 10 });
        AddItem(new ItemDef { id = "void_walkers", name = "虚空行者", desc = "闪避率+5%", type = ItemType.Boots, quality = Quality.Legendary, defBonus = 8, hpBonus = 15 });

        // ── Rings ──
        AddItem(new ItemDef { id = "copper_ring", name = "铜戒", desc = "简单铜戒", type = ItemType.Ring, quality = Quality.Common, atkBonus = 1 });
        AddItem(new ItemDef { id = "silver_ring", name = "银戒", desc = "银制戒指", type = ItemType.Ring, quality = Quality.Uncommon, atkBonus = 2, defBonus = 1 });
        AddItem(new ItemDef { id = "life_ring", name = "生命之戒", desc = "每回合恢复1HP", type = ItemType.Ring, quality = Quality.Epic, hpBonus = 20 });
        AddItem(new ItemDef { id = "power_ring", name = "力量之戒", desc = "巨大力量", type = ItemType.Ring, quality = Quality.Epic, atkBonus = 5 });

        // ── Necklaces ──
        AddItem(new ItemDef { id = "bone_necklace", name = "骨链", desc = "骨制项链", type = ItemType.Necklace, quality = Quality.Common, defBonus = 1, atkBonus = 1 });
        AddItem(new ItemDef { id = "silver_pendant", name = "银坠", desc = "银色吊坠", type = ItemType.Necklace, quality = Quality.Uncommon, atkBonus = 2, defBonus = 1, hpBonus = 5 });
        AddItem(new ItemDef { id = "crystal_pendant", name = "水晶坠", desc = "水晶吊坠", type = ItemType.Necklace, quality = Quality.Epic, atkBonus = 3, defBonus = 2, hpBonus = 10 });

        // ── Belts ──
        AddItem(new ItemDef { id = "rope_belt", name = "绳腰带", desc = "简单绳带", type = ItemType.Belt, quality = Quality.Common, defBonus = 1 });
        AddItem(new ItemDef { id = "leather_belt", name = "皮带", desc = "结实皮带", type = ItemType.Belt, quality = Quality.Uncommon, defBonus = 2, hpBonus = 5 });
        AddItem(new ItemDef { id = "shadow_sash", name = "暗影腰带", desc = "暗影之力", type = ItemType.Belt, quality = Quality.Epic, defBonus = 3, hpBonus = 10, atkBonus = 2 });

        // ── Consumables ──
        AddItem(new ItemDef { id = "health_potion", name = "治疗药水", desc = "恢复15HP", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, healAmount = 15 });
        AddItem(new ItemDef { id = "bread", name = "面包", desc = "恢复饥饿", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 10, hungerAmount = 20 });
        AddItem(new ItemDef { id = "water", name = "清水", desc = "恢复口渴", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, thirstAmount = 25 });
        AddItem(new ItemDef { id = "roasted_meat", name = "烤肉", desc = "恢复30饥饿", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, hungerAmount = 30 });
        AddItem(new ItemDef { id = "herb_potion", name = "草药汤", desc = "HP+饥饿", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, healAmount = 10, hungerAmount = 15 });
        AddItem(new ItemDef { id = "hot_soup", name = "热汤", desc = "体温+饥饿", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, hungerAmount = 20, tempAmount = 10 });
        AddItem(new ItemDef { id = "antidote", name = "解毒剂", desc = "恢复体温", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, healAmount = 5, tempAmount = 15 });
        AddItem(new ItemDef { id = "elixir", name = "万灵药", desc = "全面恢复", type = ItemType.Consumable, quality = Quality.Epic, stackable = true, maxStack = 2, healAmount = 50, hungerAmount = 30, thirstAmount = 30 });
        AddItem(new ItemDef { id = "bomb", name = "炸弹", desc = "20伤害", type = ItemType.Consumable, quality = Quality.Epic, stackable = true, maxStack = 3, combatDamage = 20 });
        AddItem(new ItemDef { id = "torch", name = "火把", desc = "视野+2", type = ItemType.Consumable, quality = Quality.Common, stackable = true, maxStack = 5, visionBonus = 2 });
        AddItem(new ItemDef { id = "lantern", name = "灯笼", desc = "视野+4", type = ItemType.Consumable, quality = Quality.Epic, stackable = true, maxStack = 2, visionBonus = 4 });
        AddItem(new ItemDef { id = "str_potion", name = "力量药水", desc = "攻击+5(30回合)", type = ItemType.Consumable, quality = Quality.Uncommon, stackable = true, maxStack = 3, buffType = "atk", buffAmount = 5, buffDuration = 30 });
        AddItem(new ItemDef { id = "def_potion", name = "防御药水", desc = "防御+5(30回合)", type = ItemType.Consumable, quality = Quality.Uncommon, stackable = true, maxStack = 3, buffType = "def", buffAmount = 5, buffDuration = 30 });
        AddItem(new ItemDef { id = "spd_potion", name = "速度药水", desc = "视野+2(50回合)", type = ItemType.Consumable, quality = Quality.Uncommon, stackable = true, maxStack = 3, buffType = "vis", buffAmount = 2, buffDuration = 50 });

        // ── Scrolls ──
        AddItem(new ItemDef { id = "scroll_teleport", name = "传送卷轴", desc = "随机传送", type = ItemType.Consumable, quality = Quality.Uncommon, stackable = true, maxStack = 3, scrollType = "tp" });
        AddItem(new ItemDef { id = "scroll_reveal", name = "地图卷轴", desc = "揭示全图", type = ItemType.Consumable, quality = Quality.Uncommon, stackable = true, maxStack = 3, scrollType = "reveal" });
        AddItem(new ItemDef { id = "scroll_enchant", name = "附魔卷轴", desc = "强化装备", type = ItemType.Consumable, quality = Quality.Epic, stackable = true, maxStack = 2, scrollType = "enchant" });
        AddItem(new ItemDef { id = "scroll_fire", name = "火焰卷轴", desc = "范围火焰伤害", type = ItemType.Consumable, quality = Quality.Epic, stackable = true, maxStack = 2, scrollType = "fire" });

        // ── Pet Eggs ──
        AddItem(new ItemDef { id = "slime_egg", name = "史莱姆蛋", desc = "召唤史莱姆伙伴", type = ItemType.Consumable, quality = Quality.Uncommon, stackable = true, maxStack = 1, petType = "slime" });
        AddItem(new ItemDef { id = "bat_egg", name = "蝙蝠蛋", desc = "召唤蝙蝠伙伴", type = ItemType.Consumable, quality = Quality.Epic, stackable = true, maxStack = 1, petType = "bat" });
        AddItem(new ItemDef { id = "skull_egg", name = "骷髅护符", desc = "召唤骷髅伙伴", type = ItemType.Consumable, quality = Quality.Legendary, stackable = true, maxStack = 1, petType = "skull" });

        // ── Materials ──
        AddItem(new ItemDef { id = "wood", name = "木材", desc = "制作材料", type = ItemType.Material, quality = Quality.Common, stackable = true, maxStack = 20 });
        AddItem(new ItemDef { id = "herb", name = "草药", desc = "制作材料", type = ItemType.Material, quality = Quality.Common, stackable = true, maxStack = 20 });
        AddItem(new ItemDef { id = "ore", name = "矿石", desc = "制作材料", type = ItemType.Material, quality = Quality.Common, stackable = true, maxStack = 20 });
        AddItem(new ItemDef { id = "beast_hide", name = "兽皮", desc = "制作材料", type = ItemType.Material, quality = Quality.Common, stackable = true, maxStack = 20 });
        AddItem(new ItemDef { id = "crystal_shard", name = "水晶碎片", desc = "制作材料", type = ItemType.Material, quality = Quality.Common, stackable = true, maxStack = 20 });
        AddItem(new ItemDef { id = "monster_bone", name = "怪物骨", desc = "制作材料", type = ItemType.Material, quality = Quality.Common, stackable = true, maxStack = 20 });
    }

    static void InitMonsters()
    {
        void AddMon(MonsterDef d) { Monsters[d.id] = d; }
        void AddBoss(MonsterDef d, List<BossSkill> sks)
        {
            Monsters[d.id] = d;
            // Skills stored separately; applied at MonsterInstance creation
            _bossSkills[d.id] = sks;
        }

        // ── Normal Monsters ──
        AddMon(new MonsterDef { id = "goblin", name = "哥布林", icon = "G", baseHp = 12, baseAtk = 3, baseDef = 1, xp = 7, minFloor = 1, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "slime", name = "史莱姆", icon = "S", baseHp = 15, baseAtk = 3, baseDef = 1, xp = 8, minFloor = 1, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "bat", name = "蝙蝠", icon = "B", baseHp = 10, baseAtk = 4, baseDef = 0, xp = 6, minFloor = 1, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "zombie", name = "僵尸", icon = "Z", baseHp = 20, baseAtk = 4, baseDef = 2, xp = 12, minFloor = 1, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "skeleton", name = "骷髅兵", icon = "K", baseHp = 25, baseAtk = 5, baseDef = 2, xp = 15, minFloor = 2, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "spider", name = "毒蛛", icon = "P", baseHp = 18, baseAtk = 6, baseDef = 1, xp = 12, minFloor = 2, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "ghost", name = "怨灵", icon = "O", baseHp = 30, baseAtk = 8, baseDef = 3, xp = 22, minFloor = 3, tier = MonsterTier.Normal, ranged = true, range = 3 });
        AddMon(new MonsterDef { id = "wraith", name = "幽魂", icon = "W", baseHp = 35, baseAtk = 9, baseDef = 2, xp = 28, minFloor = 4, tier = MonsterTier.Normal, ranged = true, range = 3 });
        AddMon(new MonsterDef { id = "demon", name = "恶魔", icon = "D", baseHp = 45, baseAtk = 11, baseDef = 4, xp = 35, minFloor = 5, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "shadow_wolf", name = "暗影狼", icon = "F", baseHp = 55, baseAtk = 15, baseDef = 5, xp = 45, minFloor = 6, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "fire_elemental", name = "火元素", icon = "E", baseHp = 60, baseAtk = 16, baseDef = 4, xp = 50, minFloor = 7, tier = MonsterTier.Normal, ranged = true, range = 3 });
        AddMon(new MonsterDef { id = "plague_bearer", name = "瘟疫使者", icon = "V", baseHp = 70, baseAtk = 18, baseDef = 6, xp = 55, minFloor = 8, tier = MonsterTier.Normal });
        AddMon(new MonsterDef { id = "void_imp", name = "虚空小鬼", icon = "I", baseHp = 45, baseAtk = 20, baseDef = 4, xp = 60, minFloor = 9, tier = MonsterTier.Normal, ranged = true, range = 3 });
        AddMon(new MonsterDef { id = "chaos_spawn", name = "混沌之子", icon = "C", baseHp = 80, baseAtk = 24, baseDef = 8, xp = 75, minFloor = 11, tier = MonsterTier.Normal, ranged = true, range = 3 });

        // ── Elite Monsters ──
        AddMon(new MonsterDef { id = "giant_rat", name = "巨型鼠", icon = "R", baseHp = 50, baseAtk = 7, baseDef = 3, xp = 30, minFloor = 2, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "armored_skeleton", name = "重甲骷髅", icon = "A", baseHp = 60, baseAtk = 8, baseDef = 6, xp = 40, minFloor = 3, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "mimic", name = "宝箱怪", icon = "M", baseHp = 40, baseAtk = 10, baseDef = 4, xp = 35, minFloor = 3, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "dark_mage", name = "黑暗法师", icon = "H", baseHp = 40, baseAtk = 10, baseDef = 2, xp = 45, minFloor = 4, tier = MonsterTier.Elite, ranged = true, range = 4 });
        AddMon(new MonsterDef { id = "reaper", name = "死神", icon = "X", baseHp = 50, baseAtk = 13, baseDef = 5, xp = 50, minFloor = 6, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "lich", name = "巫妖", icon = "L", baseHp = 80, baseAtk = 14, baseDef = 6, xp = 60, minFloor = 5, tier = MonsterTier.Elite, ranged = true, range = 4 });
        AddMon(new MonsterDef { id = "ice_golem", name = "冰巨人", icon = "J", baseHp = 100, baseAtk = 12, baseDef = 10, xp = 65, minFloor = 7, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "stone_gargoyle", name = "石像鬼", icon = "Q", baseHp = 90, baseAtk = 14, baseDef = 12, xp = 70, minFloor = 9, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "bone_dragon", name = "骨龙", icon = "N", baseHp = 120, baseAtk = 22, baseDef = 10, xp = 90, minFloor = 10, tier = MonsterTier.Elite });
        AddMon(new MonsterDef { id = "dread_knight", name = "恐惧骑士", icon = "T", baseHp = 150, baseAtk = 20, baseDef = 15, xp = 100, minFloor = 12, tier = MonsterTier.Elite });

        // ── Bosses ──
        AddBoss(new MonsterDef { id = "gate_keeper", name = "看门巨人", icon = "T", baseHp = 100, baseAtk = 10, baseDef = 5, xp = 80, minFloor = 2, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "重击", cooldown = 3, effectType = "heavy", multiplier = 2f },
                new BossSkill { name = "践踏", cooldown = 2, effectType = "aoe" }
            });
        AddBoss(new MonsterDef { id = "abyss_worm", name = "深渊蠕虫", icon = "U", baseHp = 180, baseAtk = 15, baseDef = 8, xp = 150, minFloor = 4, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "毒液喷射", cooldown = 3, effectType = "heavy", multiplier = 2.5f },
                new BossSkill { name = "钻地", cooldown = 4, effectType = "heal", healAmount = 25 }
            });
        AddBoss(new MonsterDef { id = "dark_lord", name = "黑暗之主", icon = "L", baseHp = 300, baseAtk = 20, baseDef = 12, xp = 300, minFloor = 6, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "黑暗冲击", cooldown = 2, effectType = "heavy", multiplier = 2f },
                new BossSkill { name = "灵魂吸取", cooldown = 3, effectType = "aoe" },
                new BossSkill { name = "黑暗治疗", cooldown = 4, effectType = "heal", healAmount = 40 },
                new BossSkill { name = "诅咒", cooldown = 5, effectType = "debuff" }
            });
        AddBoss(new MonsterDef { id = "shadow_serpent", name = "暗影蛇王", icon = "Y", baseHp = 400, baseAtk = 25, baseDef = 15, xp = 400, minFloor = 8, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "毒牙", cooldown = 2, effectType = "heavy", multiplier = 2.5f },
                new BossSkill { name = "盘绕", cooldown = 4, effectType = "heal", healAmount = 50 },
                new BossSkill { name = "毒息", cooldown = 3, effectType = "aoe" }
            });
        AddBoss(new MonsterDef { id = "inferno_drake", name = "炎龙", icon = "F", baseHp = 550, baseAtk = 30, baseDef = 18, xp = 500, minFloor = 10, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "火焰吐息", cooldown = 2, effectType = "heavy", multiplier = 3f },
                new BossSkill { name = "炼狱", cooldown = 3, effectType = "aoe" },
                new BossSkill { name = "熔岩护甲", cooldown = 5, effectType = "debuff" },
                new BossSkill { name = "再生", cooldown = 4, effectType = "heal", healAmount = 60 }
            });
        AddBoss(new MonsterDef { id = "void_wraith", name = "虚空幽魂", icon = "V", baseHp = 700, baseAtk = 35, baseDef = 20, xp = 650, minFloor = 12, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "虚空斩", cooldown = 2, effectType = "heavy", multiplier = 2f },
                new BossSkill { name = "次元裂缝", cooldown = 3, effectType = "aoe" },
                new BossSkill { name = "相位转移", cooldown = 4, effectType = "heal", healAmount = 80 },
                new BossSkill { name = "黑暗", cooldown = 5, effectType = "debuff" }
            });
        AddBoss(new MonsterDef { id = "chaos_emperor", name = "混沌帝王", icon = "C", baseHp = 1000, baseAtk = 42, baseDef = 25, xp = 1000, minFloor = 14, tier = MonsterTier.Boss },
            new List<BossSkill> {
                new BossSkill { name = "混沌之刃", cooldown = 2, effectType = "heavy", multiplier = 3.5f },
                new BossSkill { name = "天启", cooldown = 3, effectType = "aoe" },
                new BossSkill { name = "黑暗重生", cooldown = 3, effectType = "heal", healAmount = 100 },
                new BossSkill { name = "绝对诅咒", cooldown = 4, effectType = "debuff" }
            });
    }

    // Boss skills lookup (populated in InitMonsters)
    static Dictionary<string, List<BossSkill>> _bossSkills = new Dictionary<string, List<BossSkill>>();

    public static List<BossSkill> GetBossSkills(string monsterId)
    {
        if (_bossSkills.TryGetValue(monsterId, out var sks)) return sks;
        return new List<BossSkill>();
    }

    static void InitRecipes()
    {
        // Default unlocked
        Recipes.Add(new RecipeDef { id = "r_bread", name = "面包", resultId = "bread", resultCount = 1, unlockedByDefault = true,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "wood", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_herbp", name = "草药汤", resultId = "herb_potion", resultCount = 1, unlockedByDefault = true,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_torch", name = "火把", resultId = "torch", resultCount = 2, unlockedByDefault = true,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "wood", count = 1 }, new MaterialEntry { itemId = "beast_hide", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_water", name = "净水", resultId = "water", resultCount = 1, unlockedByDefault = true,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "crystal_shard", count = 1 } } });

        // Locked recipes
        Recipes.Add(new RecipeDef { id = "r_roast", name = "烤肉", resultId = "roasted_meat", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "beast_hide", count = 1 }, new MaterialEntry { itemId = "wood", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_heal", name = "治疗药水", resultId = "health_potion", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 2 }, new MaterialEntry { itemId = "crystal_shard", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_soup", name = "热汤", resultId = "hot_soup", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 1 }, new MaterialEntry { itemId = "wood", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_bomb", name = "炸弹", resultId = "bomb", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 2 }, new MaterialEntry { itemId = "crystal_shard", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_vest", name = "皮革背心", resultId = "leather_vest", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "beast_hide", count = 3 }, new MaterialEntry { itemId = "herb", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_sword", name = "铁剑", resultId = "rusty_sword", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 2 }, new MaterialEntry { itemId = "wood", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_cap", name = "皮帽", resultId = "leather_cap", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "beast_hide", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_shield", name = "木盾", resultId = "wooden_shield", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "wood", count = 3 } } });
        Recipes.Add(new RecipeDef { id = "r_boots", name = "皮靴", resultId = "leather_boots", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "beast_hide", count = 2 }, new MaterialEntry { itemId = "wood", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_ring", name = "铜戒", resultId = "copper_ring", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 1 }, new MaterialEntry { itemId = "crystal_shard", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_chain", name = "链甲", resultId = "chain_mail", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 3 }, new MaterialEntry { itemId = "beast_hide", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_antidote", name = "解毒剂", resultId = "antidote", resultCount = 2,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 1 }, new MaterialEntry { itemId = "crystal_shard", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_elixir", name = "万灵药", resultId = "elixir", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 3 }, new MaterialEntry { itemId = "crystal_shard", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_dagger", name = "暗影匕首", resultId = "shadow_dagger", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 2 }, new MaterialEntry { itemId = "monster_bone", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_chaos", name = "混沌之刃", resultId = "chaos_blade", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 5 }, new MaterialEntry { itemId = "crystal_shard", count = 3 }, new MaterialEntry { itemId = "monster_bone", count = 3 } } });
        Recipes.Add(new RecipeDef { id = "r_elixir2", name = "万灵药x2", resultId = "elixir", resultCount = 2,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 4 }, new MaterialEntry { itemId = "crystal_shard", count = 3 }, new MaterialEntry { itemId = "monster_bone", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_bomb2", name = "炸弹x3", resultId = "bomb", resultCount = 3,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "ore", count = 4 }, new MaterialEntry { itemId = "crystal_shard", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_dscale", name = "龙鳞甲", resultId = "dragon_scale", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "beast_hide", count = 5 }, new MaterialEntry { itemId = "ore", count = 4 }, new MaterialEntry { itemId = "crystal_shard", count = 3 } } });
        Recipes.Add(new RecipeDef { id = "r_strpot", name = "力量药水", resultId = "str_potion", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 2 }, new MaterialEntry { itemId = "monster_bone", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_defpot", name = "防御药水", resultId = "def_potion", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 2 }, new MaterialEntry { itemId = "ore", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_spdpot", name = "速度药水", resultId = "spd_potion", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "herb", count = 1 }, new MaterialEntry { itemId = "crystal_shard", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_scrolltp", name = "传送卷轴", resultId = "scroll_teleport", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "crystal_shard", count = 2 }, new MaterialEntry { itemId = "monster_bone", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_scrollrev", name = "地图卷轴", resultId = "scroll_reveal", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "crystal_shard", count = 1 }, new MaterialEntry { itemId = "ore", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_scrollfire", name = "火焰卷轴", resultId = "scroll_fire", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "crystal_shard", count = 2 }, new MaterialEntry { itemId = "ore", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_scrollench", name = "附魔卷轴", resultId = "scroll_enchant", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "crystal_shard", count = 3 }, new MaterialEntry { itemId = "ore", count = 2 }, new MaterialEntry { itemId = "monster_bone", count = 1 } } });
        Recipes.Add(new RecipeDef { id = "r_slime", name = "史莱姆蛋", resultId = "slime_egg", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "crystal_shard", count = 2 }, new MaterialEntry { itemId = "herb", count = 2 } } });
        Recipes.Add(new RecipeDef { id = "r_bategg", name = "蝙蝠蛋", resultId = "bat_egg", resultCount = 1,
            materials = new List<MaterialEntry> { new MaterialEntry { itemId = "beast_hide", count = 2 }, new MaterialEntry { itemId = "crystal_shard", count = 2 } } });
    }

    static void InitFloors()
    {
        Floors[1] = new FloorConfig { width = 31, height = 31, minMons = 5, maxMons = 8,
            enemyPool = new List<string> { "goblin", "slime", "bat", "zombie" }, desc = "阴暗的地牢入口" };
        Floors[2] = new FloorConfig { width = 35, height = 35, minMons = 7, maxMons = 12, hasBoss = true,
            enemyPool = new List<string> { "goblin", "slime", "bat", "zombie", "skeleton" }, desc = "更深的黑暗" };
        Floors[3] = new FloorConfig { width = 41, height = 41, minMons = 10, maxMons = 15, hasShop = true, hasElite = true,
            enemyPool = new List<string> { "skeleton", "spider", "bat", "ghost" }, desc = "地下集市" };
        Floors[4] = new FloorConfig { width = 45, height = 45, minMons = 12, maxMons = 18, hasBoss = true, hasElite = true,
            enemyPool = new List<string> { "skeleton", "spider", "ghost", "wraith" }, desc = "精英要道" };
        Floors[5] = new FloorConfig { width = 51, height = 51, minMons = 15, maxMons = 22, hasElite = true,
            enemyPool = new List<string> { "ghost", "wraith", "demon", "spider" }, desc = "珍稀矿脉" };
        Floors[6] = new FloorConfig { width = 55, height = 55, minMons = 18, maxMons = 25, hasBoss = true, hasShop = true, hasElite = true,
            enemyPool = new List<string> { "wraith", "demon", "shadow_wolf", "reaper" }, desc = "恶魔领地" };
        Floors[7] = new FloorConfig { width = 55, height = 55, minMons = 18, maxMons = 25, hasElite = true,
            enemyPool = new List<string> { "demon", "shadow_wolf", "fire_elemental", "plague_bearer" }, desc = "火焰走廊" };
        Floors[8] = new FloorConfig { width = 59, height = 59, minMons = 20, maxMons = 28, hasBoss = true, hasShop = true, hasElite = true,
            enemyPool = new List<string> { "fire_elemental", "plague_bearer", "void_imp", "shadow_wolf" }, desc = "毒雾深渊" };
        Floors[9] = new FloorConfig { width = 61, height = 61, minMons = 22, maxMons = 30, hasElite = true,
            enemyPool = new List<string> { "void_imp", "plague_bearer", "stone_gargoyle", "chaos_spawn" }, desc = "远古遗迹" };
        Floors[10] = new FloorConfig { width = 65, height = 65, minMons = 25, maxMons = 33, hasBoss = true, hasShop = true, hasElite = true,
            enemyPool = new List<string> { "chaos_spawn", "stone_gargoyle", "bone_dragon", "void_imp" }, desc = "龙骨之地" };
    }

    public static FloorConfig GetFloorConfig(int floor)
    {
        if (Floors.TryGetValue(floor, out var fc)) return fc;
        return new FloorConfig
        {
            width = Mathf.Min(65 + (floor - 10) * 2, 81),
            height = Mathf.Min(65 + (floor - 10) * 2, 81),
            minMons = Mathf.Min(25 + floor, 35),
            maxMons = Mathf.Min(33 + floor, 45),
            hasBoss = floor % 2 == 0,
            hasShop = floor % 3 == 0,
            hasElite = true,
            enemyPool = new List<string> { "chaos_spawn", "bone_dragon", "dread_knight", "void_imp" },
            desc = $"深渊第{floor}层"
        };
    }

    public static float GetStatMultiplier(int floor) => 1f + (floor - 1) * 0.3f;
    public static float GetBossMultiplier(int floor) => 1f + (floor - 1) * 0.5f;
    public static int GetXPForLevel(int level) => Mathf.FloorToInt(20f * Mathf.Pow(1.5f, level - 1));

    public static List<string> GetShopInventory(int floor)
    {
        var list = new List<string> { "health_potion", "bread", "water", "torch", "herb" };
        if (floor >= 3) { list.Add("rusty_sword"); list.Add("leather_vest"); list.Add("leather_cap"); list.Add("bomb"); list.Add("antidote"); }
        if (floor >= 5) { list.Add("crimson_blade"); list.Add("lantern"); list.Add("bone_armor"); list.Add("chain_mail"); list.Add("wooden_shield"); list.Add("leather_boots"); }
        if (floor >= 7) { list.Add("shadow_dagger"); list.Add("iron_helm"); list.Add("iron_shield"); list.Add("copper_ring"); list.Add("bone_necklace"); list.Add("rope_belt"); }
        return list;
    }

    public static int GetShopPrice(string itemId, int floor)
    {
        int tier = floor <= 2 ? 1 : floor <= 4 ? 2 : 3;
        switch (itemId)
        {
            case "health_potion": return 10 * tier;
            case "bread": return 8 * tier;
            case "water": return 8 * tier;
            case "torch": return 5 * tier;
            case "herb": return 5 * tier;
            case "antidote": return 12 * tier;
            case "rusty_sword": return 40;
            case "leather_vest": return 40;
            case "leather_cap": return 30;
            case "bomb": return 25;
            case "crimson_blade": return 100;
            case "lantern": return 80;
            case "bone_armor": return 60;
            case "chain_mail": return 50;
            case "wooden_shield": return 35;
            case "leather_boots": return 30;
            case "shadow_dagger": return 70;
            case "iron_helm": return 55;
            case "iron_shield": return 65;
            case "copper_ring": return 45;
            case "bone_necklace": return 50;
            case "rope_belt": return 25;
            default: return 10;
        }
    }
}
