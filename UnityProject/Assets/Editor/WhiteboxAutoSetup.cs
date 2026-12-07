#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WuxiaChess.Whitebox;

/// <summary>
/// 打开项目时自动检查并搭建白盒场景（只执行一次）。
/// 搭建后会创建一个标志文件，避免重复执行。
/// </summary>
[InitializeOnLoad]
public static class WhiteboxAutoSetup
{
    const string FlagPath = "Assets/Scenes/.whitebox_setup_done";
    static WhiteboxAutoSetup()
    {
        // 延迟到编辑器就绪后执行，避免在编译期间操作场景
        EditorApplication.update += RunOnce;
    }

    static void RunOnce()
    {
        EditorApplication.update -= RunOnce;

        // 已搭建过则跳过
        if (System.IO.File.Exists(System.IO.Path.Combine(
            System.IO.Directory.GetCurrentDirectory(), FlagPath)))
            return;

        // 仅在默认空场景且没有 GameManager 时自动搭建
        if (Object.FindFirstObjectByType<GameManager>() != null) return;

        SetupWhiteboxScene();
    }

    [MenuItem("工具/白盒/一键搭建场景 (Setup Scene)")]
    public static void SetupWhiteboxScene()
    {
        // ===== 相机 =====
        var cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";
        }
        cam.orthographic = true;
        cam.orthographicSize = 7.5f;  // 棋盘 cellSize=1.6 时适配视野
        cam.transform.position = new Vector3(0, 0, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.17f);
        cam.transform.rotation = Quaternion.identity;

        // ===== GameManager =====
        if (Object.FindFirstObjectByType<GameManager>() == null)
        {
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<GameUI>();
        }

        // ===== BoardRenderer =====
        if (Object.FindFirstObjectByType<BoardRenderer>() == null)
        {
            var brGo = new GameObject("BoardRenderer");
            brGo.AddComponent<BoardRenderer>();
        }

        // ===== 保存场景 =====
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);

        string sceneDir = "Assets/Scenes";
        if (!AssetDatabase.IsValidFolder(sceneDir))
            System.IO.Directory.CreateDirectory(
                System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), sceneDir));

        string scenePath = string.IsNullOrEmpty(scene.path)
            ? "Assets/Scenes/Main.unity"
            : scene.path;
        EditorSceneManager.SaveScene(scene, scenePath);

        // 标记已搭建
        string flagFullPath = System.IO.Path.Combine(
            System.IO.Directory.GetCurrentDirectory(), FlagPath);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(flagFullPath));
        System.IO.File.WriteAllText(flagFullPath, "done");
        AssetDatabase.Refresh();

        Debug.Log("[白盒] 场景已自动搭建完成。按顶部运行按钮 即可开始试玩！");
    }
}
#endif
