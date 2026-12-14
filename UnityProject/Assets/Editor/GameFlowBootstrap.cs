#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WuxiaChess.Whitebox;

/// <summary>
/// 一键搭建完整游戏流程（单场景 + 界面切换）。
/// 创建 GameFlowController + 选主君/布阵/战斗/奖励/结局 五个面板，并自动关联数据。
/// 菜单：工具/武侠象棋/搭建游戏流程
/// </summary>
public static class GameFlowBootstrap
{
    const string LordDir = "Assets/Resources/GameData/Lords";
    const string LevelDir = "Assets/Resources/GameData/Levels";

    [MenuItem("工具/武侠象棋/搭建游戏流程")]
    public static void Build()
    {
        // 若已存在则先提示
        if (Object.FindFirstObjectByType<GameFlowController>() != null)
        {
            EditorUtility.DisplayDialog("已存在", "场景中已有 GameFlowController，请先删除后再搭建。", "知道了");
            return;
        }

        var lords = LoadAll<LordDefinition>(LordDir);
        var levels = LoadAll<LevelDefinition>(LevelDir);

        if (lords.Count == 0 || levels.Count == 0)
        {
            EditorUtility.DisplayDialog("缺少数据",
                "没有找到主君或关卡数据。请先执行：工具 → 武侠象棋 → 生成基础数据", "知道了");
            return;
        }

        // 根物体
        var root = new GameObject("GameFlow");
        var flow = root.AddComponent<GameFlowController>();

        // 五个面板作为子物体
        var lordGo = new GameObject("LordSelectPanel");
        lordGo.transform.SetParent(root.transform, false);
        var lordUI = lordGo.AddComponent<LordSelectUI>();
        lordUI.lords = lords;
        lordUI.levelSequence = levels.OrderBy(l => l.isFinalLevel ? 1 : 0).ToList();

        var deployGo = new GameObject("DeployPanel");
        deployGo.transform.SetParent(root.transform, false);
        deployGo.AddComponent<DiamondBoardUI>();   // 菱形羁绊盘

        var rewardGo = new GameObject("RewardPanel");
        rewardGo.transform.SetParent(root.transform, false);
        rewardGo.AddComponent<RewardPanel>();

        var endingGo = new GameObject("EndingPanel");
        endingGo.transform.SetParent(root.transform, false);
        endingGo.AddComponent<EndingPanel>();

        // 战斗面板：复用场景里的 GameManager + GameUI（若没有则创建）
        var battleGo = new GameObject("BattlePanel");
        battleGo.transform.SetParent(root.transform, false);

        var gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            var gmGo = new GameObject("GameManager");
            gm = gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<BoardRenderer>();
            gmGo.AddComponent<GameUI>();
        }
        gm.transform.SetParent(battleGo.transform, true);

        // 关联到控制器
        flow.lordSelectPanel = lordUI;
        flow.deployPanel = deployGo;
        flow.battlePanel = battleGo;
        flow.rewardPanel = rewardGo;
        flow.endingPanel = endingGo;
        flow.availableLords = lords;
        flow.levelSequence = levels.OrderBy(l => l.isFinalLevel ? 1 : 0).ToList();

        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        Debug.Log($"[武侠象棋] 游戏流程已搭建：{lords.Count} 主君 / {levels.Count} 关卡");
    }

    static List<T> LoadAll<T>(string dir) where T : ScriptableObject
    {
        var result = new List<T>();
        if (!AssetDatabase.IsValidFolder(dir)) return result;
        foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { dir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) result.Add(asset);
        }
        result.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        return result;
    }
}
#endif
