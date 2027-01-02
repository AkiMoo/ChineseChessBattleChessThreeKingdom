using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 存档系统（JSON + PlayerPrefs）。
    ///
    /// 设计：
    ///   - 用 JsonUtility 序列化 RunSaveData（纯数据，无对象引用）
    ///   - 通过"名字"回查 ScriptableObject（角色/主君/关卡）
    ///   - 存在 PlayerPrefs 里，单机单档；如需多档可扩展 key
    ///
    /// 注意：回查需要"名字 → 资产"的索引，由 <see cref="CharacterLibrary"/>
    /// 之类的资产注册表提供。若资产缺失，对应条目会被跳过（不崩溃）。
    /// </summary>
    public static class SaveSystem
    {
        const string Key = "WuxiaChess_RunSave";

        /// <summary>当前存档格式版本（与 RunSaveData.version 保持一致）。</summary>
        public const int SaveVersion = 2;

        /// <summary>是否存在存档。</summary>
        public static bool HasSave() => PlayerPrefs.HasKey(Key);

        /// <summary>删除存档。</summary>
        public static void DeleteSave()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        /// <summary>把本局状态写入存档。成功返回 true。</summary>
        public static bool Save(RunState run)
        {
            if (run == null) return false;

            var data = new RunSaveData
            {
                version = SaveVersion,
                lordName = run.lord != null ? run.lord.displayName : null,
                currentLevelIndex = run.currentLevelIndex,
                renown = run.renown,
                teamAttackBonus = run.teamAttackBonus,
                soldierAuras = run.soldierAuras,
            };

            // 角色池
            foreach (var e in run.roster.Entries)
            {
                if (e.def == null) continue;
                data.roster.Add(new RosterEntrySave
                {
                    characterName = e.def.displayName,
                    star = e.star,
                });
            }

            // 关卡序列
            foreach (var lv in run.levelSequence)
                if (lv != null) data.levelNames.Add(lv.levelName);

            // 菱形盘
            if (run.diamond != null)
            {
                foreach (var kv in run.diamond.Placements)
                {
                    if (kv.Value == null) continue;
                    data.diamond.Add(new DiamondPlacementSave
                    {
                        characterName = kv.Value.displayName,
                        slotCol = kv.Key.col,
                        slotRow = kv.Key.row,
                    });
                }
            }

            // 本关上阵阵容
            if (run.currentDeployment != null)
                foreach (var c in run.currentDeployment)
                    if (c != null) data.currentDeployment.Add(c.displayName);

            string json = JsonUtility.ToJson(data, true);
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
            Debug.Log($"[存档] 已保存：主君={data.lordName} 关卡={data.currentLevelIndex} 角色={data.roster.Count}");
            return true;
        }

        /// <summary>
        /// 读取存档并恢复到 RunState。失败返回 false。
        /// </summary>
        /// <param name="run">目标 RunState。</param>
        /// <param name="lib">资产注册表（用于名字回查）。</param>
        public static bool Load(RunState run, IGameDataLibrary lib)
        {
            if (run == null || lib == null) return false;
            if (!HasSave()) return false;

            string json = PlayerPrefs.GetString(Key);
            if (string.IsNullOrEmpty(json)) return false;

            RunSaveData data;
            try { data = JsonUtility.FromJson<RunSaveData>(json); }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[存档] 解析失败：{ex.Message}");
                return false;
            }
            if (data == null) return false;

            // 旧版本存档：关卡序列长度变了，索引对不上，直接丢弃而不是带玩家跳错关。
            if (data.version < SaveVersion)
            {
                Debug.LogWarning($"[存档] 存档版本 {data.version} 低于当前 {SaveVersion}（蜀线已扩为 33 回），" +
                                 "旧档已清除，请重新开局。");
                DeleteSave();
                return false;
            }

            // 主君
            run.lord = lib.FindLord(data.lordName);

            // 角色池
            run.roster.Clear();
            foreach (var e in data.roster)
            {
                var def = lib.FindCharacter(e.characterName);
                if (def == null) continue;
                // 旧档里可能存着主君本人的卡（早期刘备被塞进了初始角色池），读档时同样剔除
                if (run.IsLordCharacter(def)) continue;
                var entry = new Roster.Entry(def, Mathf.Max(1, e.star));
                run.roster.entries.Add(entry);
            }

            // 关卡序列
            run.levelSequence = new List<LevelDefinition>();
            foreach (var name in data.levelNames)
            {
                var lv = lib.FindLevel(name);
                if (lv != null) run.levelSequence.Add(lv);
            }

            // 故事线关卡是运行时构造的，不在资产库里回查不到 —— 此时按势力重建整条故事线，
            // 否则读档后关卡序列为空，玩家会直接进不去关卡。
            if (run.levelSequence.Count != data.levelNames.Count && run.lord != null)
            {
                var story = CampaignStory.ForFaction(run.lord.faction);
                if (story != null && story.chapters.Count > 0)
                {
                    run.campaign = story;
                    run.levelSequence = story.Levels();
                }
            }

            run.currentLevelIndex = Mathf.Clamp(data.currentLevelIndex, 0,
                Mathf.Max(0, run.levelSequence.Count - 1));

            // 资源（旧档没有这两个字段，JsonUtility 会读成 0，等于从零开始攒）
            run.renown = Mathf.Max(0, data.renown);
            run.teamAttackBonus = Mathf.Max(0, data.teamAttackBonus);
            run.soldierAuras = data.soldierAuras;

            // 菱形盘
            run.diamond.Clear();
            run.diamond.Lord = run.lord;
            foreach (var p in data.diamond)
            {
                var def = lib.FindCharacter(p.characterName);
                if (def == null) continue;
                if (run.IsLordCharacter(def)) continue;   // 主君固定中心，不占外围格
                run.diamond.Place(new Coord(p.slotCol, p.slotRow), def);
            }

            // 上阵阵容
            run.currentDeployment = new List<CharacterDefinition>();
            foreach (var name in data.currentDeployment)
            {
                var def = lib.FindCharacter(name);
                if (def == null) continue;
                if (run.IsLordCharacter(def)) continue;
                run.currentDeployment.Add(def);
            }

            CampaignKit.LogMissingHeroSummary();

            Debug.Log($"[存档] 已读取：主君={data.lordName} 关卡={run.currentLevelIndex} 角色={run.roster.Count}");
            return true;
        }
    }
}
