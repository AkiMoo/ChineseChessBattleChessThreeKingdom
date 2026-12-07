#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 移除场景里的 Directional Light（Unity 默认"太阳"平行光）。
///
/// 背景：本项目全部视觉都是 UI Toolkit（代码绘制）+ unlit SpriteRenderer（棋盘/棋子），
/// 不使用任何受光照影响的材质，因此这个默认平行光对画面零贡献，
/// 但它在 Scene 视图里显示为"太阳"图标，容易造成误解。
///
/// 菜单：工具/武侠象棋/移除场景太阳光
/// </summary>
public static class RemoveSceneLight
{
    const string DoneKey = "WuxiaChess.SceneLightRemoved.v1";

    [MenuItem("工具/武侠象棋/移除场景太阳光")]
    public static void Remove()
    {
        int removed = 0;

        foreach (var scene in EditorSceneManager.GetAllScenes())
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                // 只处理场景根节点上的平行光
                var light = root.GetComponent<Light>();
                if (light != null && light.type == LightType.Directional)
                {
                    Debug.Log($"[清理] 移除场景 '{scene.name}' 中的平行光：{root.name}");
                    Object.DestroyImmediate(root);
                    removed++;
                }
            }
        }

        if (removed > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[清理] 已移除 {removed} 个平行光并保存场景");
        }
        else
        {
            Debug.Log("[清理] 未发现需要移除的平行光");
        }

        AssetDatabase.SaveAssets();
    }

    /// <summary>首次加载时自动执行一次（用 SessionState 避免每次重编译都跑）。</summary>
    [InitializeOnLoadMethod]
    static void AutoRemoveOnLoad()
    {
        if (SessionState.GetBool(DoneKey, false)) return;
        SessionState.SetBool(DoneKey, true);
        EditorApplication.delayCall += Remove;
    }
}
#endif
