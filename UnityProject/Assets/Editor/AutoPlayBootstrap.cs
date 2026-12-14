#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WuxiaChess.Whitebox;

/// <summary>
/// 一键试玩引导：自动完成"生成数据 → 搭建流程 → 保存场景"，
/// 让打开工程后直接按运行键就能玩到完整流程。
///
/// 触发方式：
///   ① 打开 Unity 时自动检查（数据/流程缺失则自动补齐）
///   ② 菜单：工具/武侠象棋/一键准备试玩
/// </summary>
[InitializeOnLoad]
public static class AutoPlayBootstrap
{
    const string FlagPath = "Assets/Scenes/.autoplay_ready";

    static AutoPlayBootstrap()
    {
        EditorApplication.delayCall += RunOnce;
    }

    static int retryCount = 0;

    static void RunOnce()
    {
        // 已准备过则跳过（避免每次打开都重建）
        if (System.IO.File.Exists(FullPath(FlagPath))) return;

        // 延迟到编辑器完全就绪（编译中操作场景会丢数据）
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += RunOnce;
            return;
        }

        // 等 WhiteboxAutoSetup 先跑完（它负责相机/GameManager/BoardRenderer）。
        // 两者都是 InitializeOnLoad，顺序不确定，这里显式让路。
        // 最多等 20 次（约 20 帧），超时则自己继续，避免无限重试。
        if (Object.FindFirstObjectByType<Camera>() == null && retryCount < 20)
        {
            retryCount++;
            EditorApplication.delayCall += RunOnce;
            return;
        }

        Debug.Log("[试玩引导] 首次运行，开始自动准备…");
        PrepareAll(silent: true);
    }

    [MenuItem("工具/武侠象棋/一键准备试玩")]
    public static void PrepareAllMenu() => PrepareAll(silent: false);

    /// <summary>完整准备流程。silent=true 时不弹对话框（自动触发用）。</summary>
    public static void PrepareAll(bool silent)
    {
        // ===== ① 生成数据资产 =====
        int before = CountAssets("Assets/Resources/GameData");
        GameDataBootstrap.GenerateAll();
        AssetDatabase.Refresh();
        int after = CountAssets("Assets/Resources/GameData");

        if (after == 0)
        {
            Debug.LogError("[试玩引导] 数据生成失败，Resources/GameData 下仍无资产。");
            if (!silent)
                EditorUtility.DisplayDialog("生成失败",
                    "未能生成数据资产，请查看 Console 报错。", "知道了");
            return;
        }

        Debug.Log($"[试玩引导] 数据资产：{before} → {after} 个");

        // ===== ② 确保有场景路径（后续搭建需要落盘，否则关掉就丢）=====
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            string scenePath = "Assets/Scenes/Main.unity";
            if (!System.IO.Directory.Exists(FullPath("Assets/Scenes")))
                System.IO.Directory.CreateDirectory(FullPath("Assets/Scenes"));
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[试玩引导] 场景已保存到 {scenePath}");
        }

        // ===== ③ 搭建基础场景（相机 / GameManager / BoardRenderer）=====
        // 不用 WhiteboxAutoSetup.SetupWhiteboxScene()：它会写自己的标志文件，
        // 干扰后续判断。这里只补齐缺失的组件。
        EnsureBaseScene();

        // ===== ④ 搭建游戏流程（GameFlowController + 四面板）=====
        // 注意：不能直接调 GameFlowBootstrap.Build()，因为它内部用
        // DisplayDialog 弹窗，自动触发时会卡住编辑器。这里自行搭建。
        if (Object.FindFirstObjectByType<GameFlowController>() == null)
        {
            BuildFlow();
            Debug.Log("[试玩引导] 游戏流程已搭建");
        }
        else
        {
            Debug.Log("[试玩引导] 流程已存在，跳过");
        }

        // ===== ⑤ 保存场景 =====
        var s = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(s);
        if (!string.IsNullOrEmpty(s.path))
            EditorSceneManager.SaveScene(s);

        // ===== ⑥ 写标志 =====
        System.IO.File.WriteAllText(FullPath(FlagPath), "ready");
        // 同时写 WhiteboxAutoSetup 的标志，防止它再跑一次覆盖场景
        System.IO.File.WriteAllText(FullPath("Assets/Scenes/.whitebox_setup_done"), "done");
        AssetDatabase.Refresh();

        Debug.Log("[试玩引导] ✓ 准备完成，按运行键 ▶ 即可试玩完整流程");

        if (!silent)
            EditorUtility.DisplayDialog("准备完成",
                "数据与流程已就绪。\n\n直接按运行键 ▶ 即可试玩。", "好");
    }

    /// <summary>
    /// 补齐基础场景元素：相机 / GameManager / BoardRenderer。
    /// 只补缺失的，已存在的保留（不覆盖用户改动）。
    /// </summary>
    static void EnsureBaseScene()
    {
        // 相机
        var cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";
            Debug.Log("[试玩引导] 已创建相机");
        }
        cam.orthographic = true;
        cam.orthographicSize = 7.5f;   // 初值，运行时由 BoardCameraFitter 接管
        cam.transform.position = new Vector3(0, 0, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.17f);

        // 相机自动适配可视区（避开左右 UI 侧栏遮挡）
        if (cam.GetComponent<BoardCameraFitter>() == null)
            cam.gameObject.AddComponent<BoardCameraFitter>();

        // GameManager + GameUI
        if (Object.FindFirstObjectByType<GameManager>() == null)
        {
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<GameUI>();
            Debug.Log("[试玩引导] 已创建 GameManager + GameUI");
        }

        // BoardRenderer
        if (Object.FindFirstObjectByType<BoardRenderer>() == null)
        {
            var brGo = new GameObject("BoardRenderer");
            brGo.AddComponent<BoardRenderer>();
            Debug.Log("[试玩引导] 已创建 BoardRenderer");
        }
    }

    /// <summary>
    /// 搭建游戏流程（GameFlowController + 四个面板）。
    /// 与 GameFlowBootstrap.Build() 逻辑一致，但**不弹对话框**，供自动流程调用。
    /// </summary>
    static void BuildFlow()
    {
        const string LordDir = "Assets/Resources/GameData/Lords";
        const string LevelDir = "Assets/Resources/GameData/Levels";

        var lords = LoadAll<LordDefinition>(LordDir);
        var levels = LoadAll<LevelDefinition>(LevelDir);

        if (lords.Count == 0 || levels.Count == 0)
        {
            Debug.LogError($"[试玩引导] 数据缺失：主君 {lords.Count} / 关卡 {levels.Count}。" +
                           "请先执行 工具 → 武侠象棋 → 生成基础数据");
            return;
        }

        // 关卡排序：非最终关在前，最终关在后
        var orderedLevels = levels.OrderBy(l => l.isFinalLevel ? 1 : 0).ToList();

        var root = new GameObject("GameFlow");
        var flow = root.AddComponent<GameFlowController>();

        // 选主君面板
        var lordGo = new GameObject("LordSelectPanel");
        lordGo.transform.SetParent(root.transform, false);
        var lordUI = lordGo.AddComponent<LordSelectUI>();
        lordUI.lords = lords;
        lordUI.levelSequence = orderedLevels;

        // 布阵面板（菱形羁绊盘）
        var deployGo = new GameObject("DeployPanel");
        deployGo.transform.SetParent(root.transform, false);
        deployGo.AddComponent<DiamondBoardUI>();

        // 奖励面板
        var rewardGo = new GameObject("RewardPanel");
        rewardGo.transform.SetParent(root.transform, false);
        rewardGo.AddComponent<RewardPanel>();

        // 结局面板
        var endingGo = new GameObject("EndingPanel");
        endingGo.transform.SetParent(root.transform, false);
        endingGo.AddComponent<EndingPanel>();

        // 战斗面板：复用场景里已有的 GameManager + GameUI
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

        // 关联
        flow.lordSelectPanel = lordUI;
        flow.deployPanel = deployGo;
        flow.battlePanel = battleGo;
        flow.rewardPanel = rewardGo;
        flow.endingPanel = endingGo;
        flow.availableLords = lords;
        flow.levelSequence = orderedLevels;

        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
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

    /// <summary>菜单：清除标志，下次打开工程重新准备。</summary>
    [MenuItem("工具/武侠象棋/重置试玩引导标志")]
    public static void ResetFlag()
    {
        var p = FullPath(FlagPath);
        if (System.IO.File.Exists(p))
        {
            System.IO.File.Delete(p);
            Debug.Log("[试玩引导] 标志已清除，下次打开工程将重新准备。");
        }
        else
        {
            Debug.Log("[试玩引导] 标志不存在，无需清除。");
        }
    }

    static int CountAssets(string dir)
    {
        if (!AssetDatabase.IsValidFolder(dir)) return 0;
        return AssetDatabase.FindAssets("", new[] { dir }).Length;
    }

    static string FullPath(string rel)
        => System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), rel);
}
#endif
