using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 奖励面板（UI Toolkit 实现）。战斗胜利后三选一：
    ///   ① 获得新角色（阵营限定）
    ///   ② 强化已有角色（升星）
    ///   ③ 阵营 buff（行动点 / 攻击强化）
    /// </summary>
    public class RewardPanel : MonoBehaviour
    {
        VisualElement root;
        VisualElement cardRow;
        Label titleText;

        readonly List<RewardOption> currentChoices = new List<RewardOption>();

        class RewardOption
        {
            public RewardType type;
            public CharacterDefinition character;
            public string buffName;
            public int buffValue;
            public SoldierAura soldierAura;
            public string auraText;
        }

        // 记录"构建完成前收到过生成请求"，构建后补一次
        bool generatePending;
        bool built;

        void Awake()
        {
            UIRoot.BuildWhenReady(this, 30, rootVe =>
            {
                root = rootVe;
                BuildUI(rootVe);
                built = true;

                if (generatePending)
                {
                    generatePending = false;
                    GenerateChoices();
                }
            });
        }

        void OnEnable()
        {
            // 面板被重新激活时，UIDocument 可能重建了 rootVisualElement，需重建 UI。
            if (!built) return;
            var doc = GetComponent<UIDocument>();
            var current = doc != null ? doc.rootVisualElement : null;
            if (current == null || current.childCount == 0)
            {
                built = false;
                root = null;
                cardRow = null;
                titleText = null;
                Awake();
            }
        }

        void BuildUI(VisualElement rootVe)
        {
            rootVe.Add(UIStyles.MakeOverlay(new Color(0.06f, 0.06f, 0.09f, 0.98f)));

            var content = new VisualElement();
            content.Stretch();
            content.style.flexDirection = FlexDirection.Column;
            content.style.alignItems = Align.Center;
            rootVe.Add(content);

            titleText = UIStyles.MakePageTitle("胜利！选择你的奖励");
            content.Add(titleText);

            // 卡片行容器（每次生成时重建内容）
            cardRow = new VisualElement();
            cardRow.style.flexDirection = FlexDirection.Row;
            cardRow.style.flexWrap = Wrap.Wrap;
            cardRow.style.justifyContent = Justify.Center;
            cardRow.style.alignItems = Align.FlexStart;
            content.Add(cardRow);
        }

        /// <summary>
        /// 生成三选一奖励（进入奖励阶段时调用）。
        /// 若 UI 尚未构建完成，先挂起，构建后自动补生成。
        /// </summary>
        public void GenerateChoices()
        {
            if (cardRow == null)
            {
                generatePending = true;
                return;
            }

            currentChoices.Clear();
            cardRow.Clear();

            var run = RunState.Instance;
            int choiceCount = run != null && run.CurrentLevel != null ? run.CurrentLevel.rewardChoices : 3;

            // 标题带上军功余额：升星要花钱，余额必须一眼能看到
            if (titleText != null)
                titleText.text = "胜利！选择你的奖励" + (run != null ? $"　（军功 {run.renown}）" : "");

            currentChoices.AddRange(BuildCandidates(run, choiceCount));

            foreach (var opt in currentChoices)
                cardRow.Add(BuildRewardCard(opt));
        }

        /// <summary>
        /// 奖励卡候选。排布规则：
        ///
        ///   第一张 —— **本关新角色恒定第一张**（该在这一回登场的人先露脸）；
        ///   第二张 —— 往关没领取的旧角色，随机抽一个（跳过不等于错过）；
        ///   第三张起 —— 升星 / 增益，名额还有剩就继续补角色。
        ///
        /// 保底：奖池里只要还有人，这几张卡就一定至少有一张是角色。
        /// </summary>
        List<RewardOption> BuildCandidates(RunState run, int count)
        {
            var options = new List<RewardOption>();
            if (run == null) return options;

            // ① 奖池：本关新面孔在前，往关错过的人打乱在后
            var pool = BuildRecruitPool(run, out int freshCount);
            var fresh = pool.Take(freshCount).ToList();
            var older = pool.Skip(freshCount).ToList();

            // ② 升星：已有且未满星
            var upgradable = run.roster.Entries.Where(e => e.CanUpgrade).Select(e => e.def).ToList();

            // ③ 增益。**不再出"行动点 +1"**：行动点模型早已废弃，那张卡选了也不生效，
            // 却因为名字最强永远最诱人。现在两张都是真能落地的：
            //   攻击强化 → RunState.teamAttackBonus，全队永久 +1 攻击
            //   军功 +2  → 唯一能买"升星"的资源，等于把奖励换成钱的替代选项
            var buffs = new List<(string, int)> { ("攻击强化 +1", 1), ("军功 +2", 2) };

            int fi = 0, oi = 0;

            // 第一张：本关新角色恒定第一；本关没新人时让旧角色顶上（保底一张角色卡）
            if (fresh.Count > 0) options.Add(NewCharacterOption(fresh[fi++]));
            else if (older.Count > 0) options.Add(NewCharacterOption(older[oi++]));

            // 第二张：往关没领的人随机一个（older 已经打乱，取队首就是随机）
            if (fresh.Count > 0 && oi < older.Count) options.Add(NewCharacterOption(older[oi++]));

            // 第三张起：升星与增益谁先坐，本局随机——
            // 两个都塞进去会把角色卡挤掉，固定偏向任何一边又会让另一条成长线彻底消失
            var fillers = new List<RewardOption>();
            if (upgradable.Count > 0)
                fillers.Add(new RewardOption { type = RewardType.Upgrade, character = upgradable[0] });
            fillers.Add(new RewardOption { type = RewardType.Buff, buffName = buffs[0].Item1, buffValue = buffs[0].Item2 });
            // 光环独立抽取，已拥有的不再出现。保持首张剧情招募的优先级。
            void OfferAura(SoldierAura aura, string title, string description)
            {
                if ((run.soldierAuras & aura) == 0)
                    fillers.Add(new RewardOption { type = RewardType.Buff, soldierAura = aura,
                        buffName = title, auraText = description });
            }
            OfferAura(SoldierAura.Advance, "拱卒", "兵可向前直走两格，不能越子。");
            OfferAura(SoldierAura.Breach, "小卒封将", "兵抵达敌方底线，可自选棋职升变至本战结束。");
            OfferAura(SoldierAura.Conquest, "战功夺职", "兵击杀车、马、炮、士、象，可继承其棋职至本战结束。");
            for (int i = fillers.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (fillers[i], fillers[j]) = (fillers[j], fillers[i]);
            }

            foreach (var f in fillers)
                if (options.Count < count) options.Add(f);

            // 名额还有剩就继续上人（例如全员满星时，能一次给出两张以上角色卡）
            while (options.Count < count)
            {
                if (fi < fresh.Count) options.Add(NewCharacterOption(fresh[fi++]));
                else if (oi < older.Count) options.Add(NewCharacterOption(older[oi++]));
                else break;
            }

            // 兜底：池子空了、也都满星了，至少把第二个增益给出来，别只给一张卡
            if (options.Count < count && buffs.Count > 1)
                options.Add(new RewardOption { type = RewardType.Buff, buffName = buffs[1].Item1, buffValue = buffs[1].Item2 });

            return options;
        }

        static RewardOption NewCharacterOption(CharacterDefinition c)
            => new RewardOption { type = RewardType.NewCharacter, character = c };

        /// <summary>
        /// 招人奖池：**已经登场过、但还没入队**的角色。返回的列表里，
        /// 前 <paramref name="freshCount"/> 个是本关新面孔（恒定排第一张），
        /// 其后是往关错过的人（已打乱，随机坐第二张）。
        ///
        /// 旧实现每关临时拿"本关剧情池"出牌：这一关没点某人，下一关池子换人，那人就永久消失了，
        /// 等于逼玩家每关都只能选角色。现在改成"池子记账"：
        /// 本关及之前各关的剧情人物，只要没入队就一直躺在池子里，随时能再招。
        /// </summary>
        List<CharacterDefinition> BuildRecruitPool(RunState run, out int freshCount)
        {
            var owned = new HashSet<CharacterDefinition>(run.roster.Entries.Select(e => e.def));
            var fresh = new List<CharacterDefinition>();   // 本关新登场
            var older = new List<CharacterDefinition>();   // 往关错过的人

            bool Eligible(CharacterDefinition c)
                => c != null && !owned.Contains(c) && !run.IsLordCharacter(c)
                   && !fresh.Contains(c) && !older.Contains(c);

            void Collect(LevelDefinition l, List<CharacterDefinition> into)
            {
                if (l == null || l.rewardCharacters == null) return;
                foreach (var c in l.rewardCharacters)
                    if (Eligible(c)) into.Add(c);
            }

            Collect(run.CurrentLevel, fresh);

            var levels = run.levelSequence;
            if (levels != null)
            {
                int upto = Mathf.Min(run.currentLevelIndex, levels.Count);
                for (int i = 0; i < upto; i++) Collect(levels[i], older);
            }

            // 老面孔打乱：别每次都是同一个人站在第二顺位等一辈子
            for (int i = older.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (older[i], older[j]) = (older[j], older[i]);
            }

            var pool = new List<CharacterDefinition>(older);

            // 兜底：这一关和之前都没写剧情池（纯自由模式），就从同势力未拥有的人里随机抽
            if (pool.Count == 0 && fresh.Count == 0 && (run.CurrentLevel == null
                || run.CurrentLevel.rewardCharacters == null
                || run.CurrentLevel.rewardCharacters.Count == 0))
            {
                var rest = new List<CharacterDefinition>();
                foreach (var c in LoadAllCharacters())
                    if (c != null && c.faction == run.PlayerFaction && !owned.Contains(c)
                        && !run.IsLordCharacter(c)) rest.Add(c);
                for (int i = rest.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (rest[i], rest[j]) = (rest[j], rest[i]);
                }
                pool.AddRange(rest);
            }

            freshCount = fresh.Count;
            pool.InsertRange(0, fresh);   // 本关新面孔恒定排最前 → 恒定占第一张

            Debug.Log($"[奖励] 招人奖池剩 {pool.Count} 人" +
                      (pool.Count > 0
                          ? $"（本关新面孔 {fresh.Count} 人 → 第一张；往关错过 {pool.Count - fresh.Count} 人 → 第二张随机）"
                          : "（已全收，出升星/增益）"));
            return pool;
        }

        VisualElement BuildRewardCard(RewardOption opt)
        {
            var captured = opt;
            var card = UIStyles.MakeCard(() => OnChoicePicked(captured));
            card.style.width = 340;

            string typeLabel, mainLabel, subLabel;
            Color accent;
            switch (opt.type)
            {
                case RewardType.NewCharacter:
                    typeLabel = "新角色";
                    accent = UIStyles.FactionColor(opt.character.faction);
                    mainLabel = opt.character.displayName;
                    subLabel = $"{UIStyles.ArchetypeName(opt.character.archetype)}\n【{opt.character.skillName}】\n{opt.character.skillDescription}";
                    break;
                case RewardType.Upgrade:
                    {
                        typeLabel = "升星";
                        accent = new Color(0.85f, 0.65f, 0.25f);

                        // 卡面必须写清"升这一星到底换了多少属性"：
                        // 星级只是倍率，玩家看不到 4→5 这种具体数字就没法判断值不值。
                        var run2 = RunState.Instance;
                        var entry = run2 != null ? run2.roster.Find(opt.character) : null;
                        int star = entry != null ? entry.star : 1;
                        int cost = entry != null ? entry.UpgradeCost : star * 2;
                        int hp0 = Roster.Entry.HealthAt(opt.character, star);
                        int hp1 = Roster.Entry.HealthAt(opt.character, star + 1);
                        int atk0 = Roster.Entry.AttackAt(opt.character, star);
                        int atk1 = Roster.Entry.AttackAt(opt.character, star + 1);
                        int have = run2 != null ? run2.renown : 0;

                        mainLabel = $"{opt.character.displayName}  ★{star} → ★{star + 1}";
                        subLabel = $"气血 {hp0} → {hp1}（{Signed(hp1 - hp0)}）\n"
                                 + $"攻击 {atk0} → {atk1}（{Signed(atk1 - atk0)}）\n"
                                 + $"消耗 {cost} 军功（持有 {have}）"
                                 + (have >= cost ? "" : "\n军功不足，暂不可选");
                        break;
                    }
                default:
                    typeLabel = opt.soldierAura == SoldierAura.None ? "阵营增益" : "兵光环 · 本局生效";
                    accent = new Color(0.45f, 0.70f, 0.85f);
                    mainLabel = opt.buffName;
                    subLabel = opt.auraText != null ? opt.auraText : opt.buffName.Contains("军功")
                        ? $"当前军功 {RunState.Instance?.renown ?? 0} → 升星专用"
                        : "全队永久 +" + opt.buffValue + " 攻击（跨关生效）";
                    break;
            }

            var bar = new VisualElement();
            bar.style.height = 6;
            bar.style.marginBottom = 12;
            bar.style.backgroundColor = accent;
            bar.SetRadius(3);
            card.Add(bar);

            var typeLbl = UIStyles.MakeText(typeLabel, 16, accent);
            typeLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            card.Add(typeLbl);

            var mainLbl = UIStyles.MakeText(mainLabel, 26);
            mainLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            mainLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            mainLbl.style.color = new Color(0.98f, 0.95f, 0.88f);
            mainLbl.style.marginBottom = 12;
            mainLbl.style.whiteSpace = WhiteSpace.Normal;
            card.Add(mainLbl);

            card.Add(UIStyles.MakeText(subLabel, 15, new Color(0.8f, 0.8f, 0.8f)));

            return card;
        }

        void OnChoicePicked(RewardOption opt)
        {
            var run = RunState.Instance;
            if (run == null) { GameFlowController.Instance?.OnRewardChosen(); return; }

            switch (opt.type)
            {
                case RewardType.NewCharacter:
                    run.roster.AddOrUpgrade(opt.character);
                    Debug.Log($"[奖励] 获得新角色：{opt.character.displayName}");
                    break;
                case RewardType.Upgrade:
                    {
                        var entry = run.roster.Find(opt.character);
                        int cost = entry != null ? entry.UpgradeCost : 2;
                        if (run.renown < cost)
                        {
                            Debug.Log($"[奖励] 军功不足：{opt.character.displayName} 升星需要 {cost}，当前 {run.renown}");
                            if (titleText != null)
                                titleText.text = $"军功不足：升星需要 {cost} 点，当前 {run.renown} 点"
                                               + "（打赢战斗可得军功）";
                            return;     // 不消耗、不推进关卡，让玩家改选别的卡
                        }
                        run.renown -= cost;
                        run.roster.AddOrUpgrade(opt.character);
                        Debug.Log($"[奖励] {opt.character.displayName} 升星（消耗 {cost} 军功，余额 {run.renown}）");
                        break;
                    }
                case RewardType.Buff:
                    if (opt.soldierAura != SoldierAura.None) run.soldierAuras |= opt.soldierAura;
                    else if (opt.buffName.Contains("军功")) run.renown += opt.buffValue;
                    else if (opt.buffName.Contains("攻击")) run.teamAttackBonus += opt.buffValue;
                    Debug.Log($"[奖励] 获得增益：{opt.buffName}（军功 {run.renown}，全队攻击 +{run.teamAttackBonus}）");
                    break;
            }

            GameFlowController.Instance?.OnRewardChosen();
        }

        /// <summary>角色资产总表。走 GameDataLibrary（内部是 Resources.LoadAll），编辑器与打包后都能用；
        /// 原来那份 AssetDatabase 实现只在编辑器里有效，出包后奖池恒为空。
        /// </summary>
        IEnumerable<CharacterDefinition> LoadAllCharacters()
            => GameDataLibrary.Instance.AllCharacters;

        /// <summary>带正负号的差值文案：+2 / -1 / ±0。</summary>
        static string Signed(int delta)
            => delta > 0 ? "+" + delta : delta < 0 ? delta.ToString() : "±0";
    }
}
