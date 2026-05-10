// ============================================================
// AchievementSystem — Persistent achievements across runs
// ============================================================
using System.Collections.Generic;
using UnityEngine;

public static class AchievementSystem
{
    public class Achievement
    {
        public string id;
        public string name;
        public string desc;
        public bool unlocked;
        public string reward;
    }

    static List<Achievement> achievements = new List<Achievement>();
    static bool initialized = false;

    static void Init()
    {
        if (initialized) return;
        initialized = true;

        achievements.Add(new Achievement { id = "first_kill", name = "初次击杀", desc = "击败第一个怪物", reward = "攻击+2" });
        achievements.Add(new Achievement { id = "floor_3", name = "深入探索", desc = "到达第3层", reward = "视野+1" });
        achievements.Add(new Achievement { id = "floor_5", name = "地下行者", desc = "到达第5层", reward = "最大HP+10" });
        achievements.Add(new Achievement { id = "boss_kill", name = "Boss猎人", desc = "击败一个Boss", reward = "攻击+3" });
        achievements.Add(new Achievement { id = "craft_5", name = "工匠", desc = "制作物品5次", reward = "制作消耗-1" });
        achievements.Add(new Achievement { id = "survive_100", name = "生存专家", desc = "累计存活100回合", reward = "最大HP+15" });
        achievements.Add(new Achievement { id = "collect_30", name = "收集者", desc = "累计拾取30个物品", reward = "金币获取+50%" });
        achievements.Add(new Achievement { id = "level_5", name = "成长", desc = "达到5级", reward = "防御+3" });

        LoadAll();
    }

    static void LoadAll()
    {
        foreach (var a in achievements)
            a.unlocked = PlayerPrefs.GetInt("ach_" + a.id, 0) == 1;
    }

    static void Save(Achievement a)
    {
        PlayerPrefs.SetInt("ach_" + a.id, 1);
        PlayerPrefs.Save();
    }

    public static List<Achievement> GetAll()
    {
        Init();
        return achievements;
    }

    public static void Check(string id)
    {
        Init();
        var ach = achievements.Find(a => a.id == id);
        if (ach == null || ach.unlocked) return;
        ach.unlocked = true;
        Save(ach);
        FloatingText.Show(new Vector3(0, 0, 0), $"成就: {ach.name}!", new Color(1f, 0.85f, 0.2f));
        AudioManager.PlayLevelUp();
    }

    // Get permanent bonuses from achievements
    public static int GetAtkBonus()
    {
        Init();
        int bonus = 0;
        if (achievements.Find(a => a.id == "first_kill").unlocked) bonus += 2;
        if (achievements.Find(a => a.id == "boss_kill").unlocked) bonus += 3;
        return bonus;
    }

    public static int GetDefBonus()
    {
        Init();
        if (achievements.Find(a => a.id == "level_5").unlocked) return 3;
        return 0;
    }

    public static int GetHpBonus()
    {
        Init();
        int bonus = 0;
        if (achievements.Find(a => a.id == "floor_5").unlocked) bonus += 10;
        if (achievements.Find(a => a.id == "survive_100").unlocked) bonus += 15;
        return bonus;
    }

    public static int GetVisionBonus()
    {
        Init();
        if (achievements.Find(a => a.id == "floor_3").unlocked) return 1;
        return 0;
    }

    public static float GetGoldMultiplier()
    {
        Init();
        if (achievements.Find(a => a.id == "collect_30").unlocked) return 1.5f;
        return 1f;
    }

    public static bool HasCraftDiscount()
    {
        Init();
        return achievements.Find(a => a.id == "craft_5").unlocked;
    }
}
