#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WuxiaChess.Whitebox;

/// <summary>
/// 一键在当前场景搭建"选主君"界面，并自动关联 GameData 里的主君与关卡。
/// 菜单：工具/武侠象棋/搭建选主君界面
/// </summary>
public static class LordSelectBootstrap
{
    const string LordDir = "Assets/Resources/GameData/Lords";
    const string LevelDir = "Assets/Resources/GameData/Levels";

    [MenuItem("工具/武侠象棋/搭建选主君界面")]
    public static void Build()
    {
        // 查找已有的选主君物体，避免重复
        var existing = Object.FindFirstObjectByType<LordSelectUI>();
        if (existing != null)
        {
            Debug.Log("[武侠象棋] 场景中已有选主君界面，跳过。");
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        // 加载主君与关卡资源
        var lords = LoadAll<LordDefinition>(LordDir);
        var levels = LoadAll<LevelDefinition>(LevelDir);

        if (lords.Count == 0)
        {
            EditorUtility.DisplayDialog("缺少数据",
                "没有找到主君数据。请先执行菜单：工具 → 武侠象棋 → 生成基础数据", "知道了");
            return;
        }

        var go = new GameObject("LordSelectUI");
        var ui = go.AddComponent<LordSelectUI>();
        ui.lords = lords;
        ui.levelSequence = levels.OrderBy(l => l.isFinalLevel ? 1 : 0).ToList();

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;

        Debug.Log($"[武侠象棋] 选主君界面已搭建：{lords.Count} 个主君，{levels.Count} 个关卡。");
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
        // 按名字排序，保证显示顺序稳定（刘备/孙权/曹操/吕布 → 蜀吴魏群）
        result.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        return result;
    }
}
#endif
