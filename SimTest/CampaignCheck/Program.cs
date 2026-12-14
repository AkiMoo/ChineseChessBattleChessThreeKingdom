using System;
using System.Collections.Generic;
using UnityEngine;
using WuxiaChess.Whitebox;

namespace WuxiaChess.CampaignCheck
{
    /// <summary>
    /// 故事线离线校验：把 CampaignKit 拼出来的关卡当成数据表来检查。
    /// 不验证战斗手感，只保证「坐标不越界、不压墙、不重叠、主将存在、目标配齐」，
    /// 以及难度曲线确实是递增的。
    ///
    /// 用法： dotnet run --project SimTest/CampaignCheck
    /// </summary>
    static class Program
    {
        static int errors;
        static int warnings;

        static void Fail(string msg)
        {
            errors++;
            Console.WriteLine("  [ERR ] " + msg);
        }

        static void Warn(string msg)
        {
            warnings++;
            Console.WriteLine("  [WARN] " + msg);
        }

        static int Main(string[] args)
        {
            Debug.EnableLog = args != null && Array.IndexOf(args, "verbose") >= 0;

            var shu = ShuCampaign.Build();
            var wei = WeiCampaign.Build();
            var wu = WuCampaign.Build();
            var qun = QunCampaign.Build();

            Console.WriteLine("=== 关数 ===");
            Console.WriteLine($"蜀汉 {shu.chapters.Count}（期望 33） / 曹魏 {wei.chapters.Count} / 东吴 {wu.chapters.Count} / 群雄 {qun.chapters.Count}");
            if (shu.chapters.Count != 33) Fail("蜀汉线关数不是 33");
            foreach (var s in new[] { wei, wu, qun })
                if (s.chapters.Count != 20) Fail($"{s.title} 关数不是 20，而是 {s.chapters.Count}");

            Validate("蜀汉", shu);
            Validate("曹魏", wei);
            Validate("东吴", wu);
            Validate("群雄", qun);

            Console.WriteLine();
            Console.WriteLine("=== 蜀汉 33 回难度曲线 ===");
            Console.WriteLine(" 回  关卡                   尺寸   名额  编成  目标      兵力  练度   主将      气血/攻击  奖励  增援");
            for (int i = 0; i < shu.chapters.Count; i++)
            {
                var ch = shu.chapters[i];
                var lv = ch.level;
                int minStar = 99, maxStar = 0;
                string bossName = "—";
                int bossHp = 0, bossAtk = 0;

                foreach (var e in lv.enemyPieces)
                {
                    int star = e.star < 1 ? 1 : e.star;
                    if (star < minStar) minStar = star;
                    if (star > maxStar) maxStar = star;
                    if (e.character == null || e.character.displayName != ch.enemyLeader) continue;
                    var stats = StatsOf(e);
                    bossName = e.character.displayName;
                    bossHp = stats.hp;
                    bossAtk = stats.atk;
                }

                string starText = minStar == maxStar ? $"{maxStar}★" : $"{minStar}-{maxStar}★";
                Console.WriteLine($"{i + 1,3}  {Pad(lv.levelName, 22)} {lv.boardCols,2}x{lv.boardRows,-3} {lv.playerSlotLimit,3}  {lv.costLimit,4}  {Pad(VictoryText(lv), 8)} {lv.enemyPieces.Count,4}  {starText,5}  {Pad(bossName, 8)} {bossHp,3}/{bossAtk,-3}  {lv.rewardCharacters.Count}   {WaveText(lv)}");
            }

            Console.WriteLine();
            Console.WriteLine($"结果：{errors} 个错误，{warnings} 个提醒");

            // 文档用：输出 Markdown 表格行，直接粘进 Docs/角色与关卡数据总览.md 的 5.2 节
            if (args != null && Array.IndexOf(args, "table") >= 0)
            {
                Console.WriteLine();
                Console.WriteLine("=== 蜀汉 33 回（Markdown）===");
                Console.WriteLine("| 回 | 战役 | 年份 | 敌将 | 尺寸 | 名额 | 目标 | 兵力 | 练度 | 主将气血/攻击 | 通关奖励 |");
                Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|");
                for (int i = 0; i < shu.chapters.Count; i++)
                {
                    var ch = shu.chapters[i];
                    var lv = ch.level;
                    int minStar = 99, maxStar = 0;
                    int bossHp = 0, bossAtk = 0;
                    bool bossFound = false;
                    foreach (var e in lv.enemyPieces)
                    {
                        int star = e.star < 1 ? 1 : e.star;
                        if (star < minStar) minStar = star;
                        if (star > maxStar) maxStar = star;
                        if (e.character == null || e.character.displayName != ch.enemyLeader) continue;
                        var stats = StatsOf(e);
                        bossHp = stats.hp;
                        bossAtk = stats.atk;
                        bossFound = true;
                    }
                    if (maxStar == 0) maxStar = 1;
                    if (minStar == 99) minStar = 1;
                    string starText = minStar == maxStar ? $"{maxStar}★" : $"{minStar}-{maxStar}★";
                    string reward = lv.rewardCharacters.Count > 0
                        ? string.Join("、", lv.rewardCharacters.ConvertAll(c => c.displayName))
                        : "—";

                    string bossText = bossFound ? $"{bossHp} / {bossAtk}" : "—";
                    Console.WriteLine($"| {ch.chapterNo} | {ch.title} | {ch.year} | {ch.enemyLeader} | " +
                        $"{lv.boardCols}×{lv.boardRows} | {lv.playerSlotLimit} | {VictoryText(lv)} | " +
                        $"{lv.enemyPieces.Count} | {starText} | {bossText} | {reward} |");
                }
            }

            return errors == 0 ? 0 : 1;
        }

        static string Pad(string s, int w)
        {
            if (s == null) s = "";
            int width = 0;
            foreach (var ch in s) width += ch > 0x7f ? 2 : 1;
            while (width < w) { s += " "; width++; }
            return s;
        }

        static string VictoryText(LevelDefinition lv)
        {
            switch (lv.victoryType)
            {
                case VictoryType.Annihilate: return "歼灭";
                case VictoryType.DefeatBoss: return "斩首";
                case VictoryType.Defend: return $"防守{lv.turnLimit}";
                case VictoryType.Survive: return $"存活{lv.turnLimit}";
                case VictoryType.Seize: return "占领";
                case VictoryType.Escort: return "护送";
                default: return lv.victoryType.ToString();
            }
        }

        /// <summary>增援波次摘要："2波(4,7)"；没有则 "—"。</summary>
        static string WaveText(LevelDefinition lv)
        {
            if (lv.reinforcementWaves == null || lv.reinforcementWaves.Count == 0) return "—";

            string turns = "";
            foreach (var w in lv.reinforcementWaves)
            {
                if (w == null) continue;
                turns += (turns.Length == 0 ? "" : ",") + w.turn;
            }
            return $"{lv.reinforcementWaves.Count}波({turns})";
        }

        /// <summary>(气血, 攻击)：与 BattleSetup.ApplyEnemyGrowth 保持一致。</summary>
        static (int hp, int atk) StatsOf(EnemyPieceSpawn e)
        {
            var piece = e.character != null
                ? new ChessPiece(e.character, Camp.AI, new Coord(0, 0))
                : new ChessPiece(0, e.archetype, Camp.AI, new Coord(0, 0), null);

            int star = e.star < 1 ? 1 : e.star;
            int hp = piece.maxHealth + (star - 1) + e.bonusHealth;
            int atk = piece.baseAttack + (star - 1) + e.bonusAttack;
            return (hp, atk);
        }

        static void Validate(string line, CampaignStory story)
        {
            Console.WriteLine();
            Console.WriteLine($"=== 校验：{line} ===");

            int prevCount = 0;
            int prevStar = 0;
            int prevSlots = 0;
            int prevCost = 0;

            for (int i = 0; i < story.chapters.Count; i++)
            {
                var ch = story.chapters[i];
                var lv = ch.level;
                string tag = $"{line}第{i + 1}回「{lv.levelName}」";

                if (string.IsNullOrEmpty(lv.levelName)) Fail($"{tag} 缺关卡名");
                if (string.IsNullOrEmpty(lv.description)) Fail($"{tag} 缺战术简报");
                if (lv.boardCols < 9 || lv.boardCols > 18) Fail($"{tag} 列数异常 {lv.boardCols}");
                if (lv.boardRows < 9 || lv.boardRows > 18) Fail($"{tag} 行数异常 {lv.boardRows}");
                if (lv.playerSlotLimit < 3 || lv.playerSlotLimit > 6) Fail($"{tag} 上阵名额异常 {lv.playerSlotLimit}");
                if (lv.playerSlotLimit < prevSlots) Warn($"{tag} 名额比上一回少（{prevSlots}→{lv.playerSlotLimit}，剧情性收缩）");
                prevSlots = lv.playerSlotLimit;

                // 编成预算：0 = 未启用（纯名额制）；启用了就必须够上 1 个中等角色 + 2 个兵
                if (lv.costLimit > 0)
                {
                    if (lv.costLimit < 3)
                        Fail($"{tag} 编成预算 {lv.costLimit} 太低，连一个马/炮都上不了");
                    else if (lv.costLimit < lv.playerSlotLimit)
                        Warn($"{tag} 编成预算 {lv.costLimit} 低于名额 {lv.playerSlotLimit}，名额形同虚设");
                    else if (lv.costLimit < lv.playerSlotLimit * 2 + 3)
                        Warn($"{tag} 编成预算 {lv.costLimit} 偏紧（名额 {lv.playerSlotLimit}，兵位不足）");

                    if (lv.costLimit < prevCost) Warn($"{tag} 编成预算比上一回少（{prevCost}→{lv.costLimit}）");
                    prevCost = lv.costLimit;
                }
                else
                {
                    Warn($"{tag} 编成预算未启用（costLimit = 0），退回纯名额制");
                }
                if (string.IsNullOrEmpty(ch.title)) Fail($"{tag} 缺章回名");
                if (string.IsNullOrEmpty(ch.scene)) Fail($"{tag} 缺战前剧情");
                if (string.IsNullOrEmpty(ch.epilogue)) Fail($"{tag} 缺战后收束");
                if (string.IsNullOrEmpty(ch.enemyLeader)) Fail($"{tag} 缺敌方主将名");

                // 敌军排布
                var used = new HashSet<int>();
                int minStar = 99, maxStar = 0;
                foreach (var e in lv.enemyPieces)
                {
                    if (e.col < 0 || e.col >= lv.boardCols || e.row < 0 || e.row >= lv.boardRows)
                    {
                        Fail($"{tag} 敌军 {Name(e)} 越界 ({e.col},{e.row})");
                        continue;
                    }
                    if (e.row >= lv.boardRows - 2)
                        Fail($"{tag} 敌军 {Name(e)} 站在我方布阵区 ({e.col},{e.row})");

                    var t = lv.terrainMap[e.row * lv.boardCols + e.col];
                    if (t == TerrainType.River || t == TerrainType.Wall)
                        Fail($"{tag} 敌军 {Name(e)} 压在 {t} 上 ({e.col},{e.row})");

                    int key = e.row * lv.boardCols + e.col;
                    if (!used.Add(key)) Fail($"{tag} 敌军在 ({e.col},{e.row}) 重叠");

                    int star = e.star < 1 ? 1 : e.star;
                    if (star < minStar) minStar = star;
                    if (star > maxStar) maxStar = star;
                }

                if (lv.enemyPieces.Count == 0) Fail($"{tag} 没有敌人");

                // 难度单调性（只对蜀汉要求，其余三条线维持原样）
                if (line == "蜀汉")
                {
                    if (minStar < prevStar) Fail($"{tag} 练度回落（{prevStar}★→{minStar}★）");
                    prevStar = minStar;
                    if (lv.enemyPieces.Count < prevCount)
                        Warn($"{tag} 兵力比上一回少（{prevCount}→{lv.enemyPieces.Count}）");
                    prevCount = lv.enemyPieces.Count;
                }

                // 目标配齐
                if (lv.victoryType == VictoryType.DefeatBoss)
                {
                    bool boss = false;
                    foreach (var e in lv.enemyPieces)
                        if (e.isBoss && e.character != null && e.character.displayName == ch.enemyLeader) boss = true;
                    if (!boss) Fail($"{tag} 斩首关没有标记主将（leader=「{ch.enemyLeader}」）");
                }
                if (lv.victoryType == VictoryType.Seize && lv.strongholds.Count == 0)
                    Fail($"{tag} 占领关没有据点");
                if (lv.victoryType == VictoryType.Escort)
                {
                    var g = lv.escortGoal;
                    if (g.col < 0 || g.col >= lv.boardCols || g.row < 0 || g.row >= lv.boardRows)
                        Fail($"{tag} 护送目标越界 ({g.col},{g.row})");
                }
                if ((lv.victoryType == VictoryType.Defend || lv.victoryType == VictoryType.Survive) && lv.turnLimit <= 0)
                    Fail($"{tag} 回合数没配");

                // 增援波次：回合必须落在本关限制内，且不能是空波
                if (lv.reinforcementWaves != null)
                {
                    foreach (var w in lv.reinforcementWaves)
                    {
                        if (w == null) { Fail($"{tag} 增援波次为空引用"); continue; }

                        int cap = lv.turnLimit > 0 ? lv.turnLimit : 99;
                        if (w.turn < 1 || w.turn > cap)
                            Fail($"{tag} 增援排在第 {w.turn} 回合，超出本关限制 {cap}");

                        int n = (w.troops != null ? w.troops.Count : 0) + (w.leader != null ? 1 : 0);
                        if (n == 0) Warn($"{tag} 第 {w.turn} 回合增援是空的");
                    }
                }

                // 奖励
                if (lv.rewardCharacters.Count == 0)
                    Warn($"{tag} 没有可用的奖励角色（资产缺失或未配置）");
                if (lv.rewardCharacters.Count > lv.rewardChoices)
                    Fail($"{tag} 奖励候选多于三选一");

                // 限定上阵（fixedParty）：名单是"必上且仅上"，任何一条写错都会静默退化成普通关
                if (lv.HasFixedParty)
                {
                    int partyCost = 0;
                    foreach (var def in lv.fixedParty)
                    {
                        if (def == null)
                        {
                            Fail($"{tag} 限定上阵名单里有找不到的角色（资产名写错？）");
                            continue;
                        }
                        partyCost += def.Cost;

                        foreach (var r in lv.rewardCharacters)
                            if (r == def)
                                Warn($"{tag} 「{def.displayName}」既在限定上阵名单又在奖励池里（奖励会被已拥有过滤掉）");
                    }

                    if (lv.playerSlotLimit < lv.fixedParty.Count)
                        Warn($"{tag} 限定上阵 {lv.fixedParty.Count} 人，名额只有 {lv.playerSlotLimit}");
                    if (lv.costLimit > 0 && lv.costLimit < partyCost)
                        Fail($"{tag} 限定上阵总价 {partyCost} 超出编成预算 {lv.costLimit}，这关开不起来");
                }

                // 地图能构建
                var map = lv.BuildMap();
                if (map == null) Fail($"{tag} BuildMap 返回 null");
            }
        }

        static string Name(EnemyPieceSpawn e)
        {
            return e.character != null ? e.character.displayName : e.archetype.ToString();
        }
    }
}
