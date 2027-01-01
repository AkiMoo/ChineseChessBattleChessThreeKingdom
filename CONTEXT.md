# 项目背景与设计共识

[接续入口](AGENTS.md) · [开发路线](ROADMAP.md) · [进度与证据](PROGRESS.md)

## 我们想做什么

一款以中国象棋走法组织战斗、以《三国演义》推动战役的单人 Roguelike 战棋。开局选势力主君，一局沿该势力的章回推进。剧情解释为何交战，决定棋盘上的对手和战后可招募的角色。玩家在局内靠招募、升星、羁绊与增益形成自己的队伍。

作者最初想让玩家看到棋职就能预判行动方式。车要找直线，马要留出马腿，炮要找炮架。关卡设计要让这些规则产生取舍。比如一枚友车既能充当炮架又会蹩住马腿，玩家可以先开炮，再移车，最后让马出击，正好用完三步。若后排连续几轮只能等待前排扣血，先查通道、目标和接敌时间。

## 作者已表达的偏好与决定

- 保留中国象棋与三国武将的联系。传统规则继承到什么程度仍可讨论。希望有挑战、可战胜、有趣，失败后能想出下一次可以改变的走法。
- 正在优先梳理关卡与数值的关系。讨论设计时希望共同推演，给具体例子、理由与推荐。先说明对棋盘决策的影响，再谈实现。用中文，输出可给其他设备和 CodeBuddy 等工具接手的独立文件。
- 战役允许超过 20 回，重视剧情合理、戏剧张力与通关回报。非战斗事件可以放入战前、战后文字。历史败局可用护送、撤离、断后等局部胜利承接，避免胜利目标与结局相互否定。
- 蜀线已选“五丈原续命”路线。保留麦城、夷陵、街亭等遗憾，玩家在五丈原扭转故事。四幕共 33 回，逐鹿 1–9、立业 10–22、坠落 23–25、逆转 26–33。第 30 回七星续命，第 31–33 回渭水、长安、洛阳。司马懿为最终对手，刘禅还都，孙权称臣，三分归汉，无额外伐吴关。详见[蜀汉关卡剧情](Docs/蜀汉故事线-好结局-关卡剧情.md)。
- 重要功能和设计决定应在仓库持续留档。这里记录团队可复用的工作偏好，不推断未表达的个人习惯。

## 当前规则基线

以下描述当前版本，便于理解旧存档、测试与讨论。正式细则由[规则总纲](Docs/规则总纲.md)维护。

- 默认我方阶段后进入敌方阶段，双方各有 3 步，每子每轮最多常规行动一次。移动后可攻击，合计一步。步数耗尽或无人可动时结束该方行动。单子蓄力限制已关闭。技能余击另算。早期讨论中“现有每人都能动，再新增共享步数”的判断有误。
- 棋盘以 9×10 起，可放大。棋职继承象棋几何并有战棋改造。车直线滑行、贴身攻击，马走日并受蹩腿限制，炮隔子射击，象走田受塞眼和己方区域限制、斜线远射，士可借友军调整位置，将短距移动，兵有十字移动及溅射。象是总纲 §3 对 R5 有限射程的明确例外。
- 移动与攻击可分开。普通攻击考虑地形防御与回避。满足移动吃子条件且预计伤害足够时可击杀占位，炮另按隔子规则处理。攻击成长会改变可进入的格子，平衡时同时观察击杀次数和新打开的进攻路线。
- 布阵涉及名额、编成预算、主君、羁绊盘及关卡限定。战胜通常从招募、消耗军功升星、增益中选取奖励，具体候选受已拥有角色等条件影响。最终关进入结局，败北可重布阵。当前为固定章回序列，局内奖励与组队提供变化。
- 玩家星级按角色倍率乘算后取整，敌军按星级加攻血并可单独强化。蜀线 Tune 以历史最高初始兵力作下限，基础星级在第 9、17、25、33 回提高。它是现有实现，是否保留见路线图。

## 技术地图

Unity 版本见 [ProjectVersion.txt](UnityProject/ProjectSettings/ProjectVersion.txt)，当前 2023.2.20f1c1。C#、UI Toolkit、单场景流程、ScriptableObject 资源与运行时组装的关卡。旧命名空间 WuxiaChess.Whitebox 延续至今。

下表相对 [Whitebox 脚本目录](UnityProject/Assets/Scripts/Whitebox)。

| 想查的内容 | 入口与职责 |
|---|---|
| 选主君到结局 | UI/GameFlowController.cs 切换选主、布阵、战斗、奖励和结局。UI/DiamondBoardUI.cs、UI/RewardPanel.cs、UI/EndingPanel.cs 与 GameUI.cs 提供界面 |
| 一局的状态 | Data/RunState.cs 持有主君、阵容、当前章回、军功与全队攻击加成。Data/Roster.cs 管升星，Data/SaveSystem.cs 和 RunSaveData.cs 管存取 |
| 战役内容 | Data/Campaign/CampaignStory.cs 按势力选故事，四个阵营的 Campaign 文件调用 CampaignKit.cs 创建 Data/LevelDefinition.cs。scene、epilogue 负责剧情，description 负责战术简报 |
| 棋盘与执行 | GameManager.cs 串联操作、技能、伤害、AI 和胜负。ChessBoard.cs、ChessPiece.cs 保存盘面，BoardRenderer.cs 展示，Battle/BattleSetup.cs 生成战场及增援 |
| 规则与数值 | Battle/ 下的 MovePatterns、MovementCalculator、AttackCalculator、TerrainDef、TurnManager、VictoryCondition、StatModel。核对 GameManager 的最终攻击、吃子及回合分支 |
| AI 与角色特性 | SimpleAI.cs 逐子选行动。Skills/SkillLibrary.cs 按名字解析技能，另有资产引用、光环和独立逻辑。Synergy/ 管羁绊 |
| 数据生成 | UnityProject/Assets/Editor/GameDataBootstrap.cs 生成 Resources/GameData 下的资源，Data/GameDataLibrary.cs 加载。角色名影响奖励、主将匹配和存档回查，改名需联查 |

根目录 GDD.md 的武侠、81 局是早期方案。旧实施报告和剧情草案用于追溯动机。设计意图查规则总纲和已确认的决定，实际行为查当前代码、场景、资源及测试。未决方案集中在 ROADMAP.md。
