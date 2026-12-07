# 白盒玩法验证 - 场景搭建指引

> 目标：用最短时间在 Unity 里跑起来，亲手玩到「行动点 + 不对称 + 以少敌多」的核心手感。

---

## 第一步：创建 Unity 项目

1. 打开 **Unity Hub** → 新建项目
2. 模板选 **2D (Core)** （内置渲染管线即可，白盒不需要 URP）
3. 项目名随意，如 `WuxiaChessWhitebox`
4. Unity 版本建议 **2022 LTS 或更新**（脚本已做字体兼容）

## 第二步：导入脚本

1. 在项目里创建文件夹：`Assets/Scripts/Whitebox/`
2. 把本项目根目录 **`WhiteboxScripts/`** 文件夹里的 **所有 `.cs` 文件**，复制进 `Assets/Scripts/Whitebox/`
3. 回到 Unity，它会自动编译（无报错即成功）

> 文件清单（应共 10 个）：
> `Enums.cs` `Coord.cs` `ChessPiece.cs` `ChessBoard.cs` `MoveValidator.cs` `SimpleAI.cs` `GameManager.cs` `BoardRenderer.cs` `CellClick.cs` `GameUI.cs`

## 第三步：搭建场景（约 2 分钟）

新建一个空场景（或用默认场景），做以下三件事：

### ① 主相机调整
- 选中 `Main Camera`
- **Projection** 设为 `Orthographic`（正交）
- **Size** 设为 `5`（能看到 7×8 棋盘）
- **Position** 设为 `(0, 0, -10)`
- 背景色随意，建议浅色（棋盘是暖色调）

### ② 创建游戏管理器对象
1. 在 Hierarchy 右键 → **Create Empty**，命名 `GameManager`
2. 选中它，Inspector 里 **Add Component**：
   - `Game Manager`（即 `GameManager.cs`）
   - `Game UI`（即 `GameUI.cs`，会自动带 GameManager 依赖）
3. 保持默认参数即可

### ③ 创建棋盘渲染器对象
1. 再 **Create Empty**，命名 `BoardRenderer`
2. **Add Component** → `Board Renderer`
3. 保持默认参数即可

> 不需要手动创建任何 UI、Canvas、棋子、棋盘格——全部由脚本程序化生成。

## 第四步：运行

按 **▶ Play**，你应该看到：
- 一个 7×8 的彩色棋盘，中间一行蓝色（河界）
- **下方 5 个金色方块**（你的棋子：车/马/炮/2兵，带汉字）
- **上方 8 个红色方块**（敌方棋子）
- 顶部状态栏显示「你的回合 #1 行动点：3」
- 右下「结束回合」按钮

### 操作
1. **点击你的棋子** → 出现绿色（可走）和红色（可吃）高亮格
2. **点击高亮格** → 移动 / 吃子（消耗行动点）
3. 行动点用完，或点 **结束回合** → 轮到敌方走一步
4. 全歼对方即胜利

---

## 这版验证什么

玩几局，重点感受这几个问题：

| 验证点 | 期望手感 |
|---|---|
| **行动点制** | 每回合 2 步，是否比标准象棋有节奏感，又不至于碾压？ |
| **递增消耗** | 想再用同一个子要花 2 点（耗光），是否逼你多子协同？ |
| **不对称** | 5 子打 8 子 + 我方多动一步，是否双方都有压力？ |
| **决策重量** | 棋子少、每步都关键，是否比标准象棋更聚焦？ |

如果以上回答偏正面，核心玩法成立，下一步就可以加入 **气血、技能、三选一奖励**（阶段 2）。

---

## 已知限制（白盒阶段有意省略）

- 没有气血消耗逻辑（双方气血值只显示，不影响胜负，胜负只看全歼）
- 没有技能系统
- 没有「将/帅」，胜利条件是全歼而非将杀
- 没有威胁预警高亮（敌方下回合攻击路线）
- 没有关卡选择和肉鸽元系统
- 行动点起步 2 点（后续靠关卡奖励增加）
- 连续动同一子有递增消耗（第 2 次动要花 2 点）
- 没有移动动画（瞬间移动）

这些都已在 GDD 规划，按阶段逐步加入。

---

## 常见问题

**Q：棋子上没有显示汉字？**
A：字体兼容问题。脚本已做 `LegacyRuntime.ttf` / `Arial.ttf` 兜底。若仍空白，给 `BoardRenderer.CreatePieceView` 里的 TextMesh 手动指定一个项目内字体即可。

**Q：点击格子没反应？**
A：确认主相机是 `Orthographic`，且没有其他 Collider 挡在格子前面。UI 的 Canvas 是 Screen Space Overlay，不会挡 Game 视图的点击。

**Q：想调整开局棋子配置？**
A：编辑 `GameManager.SetupAsymmetricStart()`，自由增减双方棋子。
