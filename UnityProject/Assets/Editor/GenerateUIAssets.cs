using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace WuxiaChess.EditorTools
{
    /// <summary>
    /// 一键生成 UI Toolkit 所需的资源：
    ///   1. Assets/UI/UIToolkit/WuxiaTheme.tss   —— ThemeStyleSheet
    ///   2. Assets/Resources/PanelSettings.asset —— PanelSettings（引用上面的 tss）
    ///
    /// 关于 .tss：
    ///   ThemeStyleSheet 继承自 StyleSheet，是"编译后的样式表"，
    ///   其 .tss 文件内容与 .uss 语法完全相同，由 Unity 的 StyleSheetImporter 导入。
    ///   因此这里把 WuxiaTheme.uss 的内容复制为 WuxiaTheme.tss，让 Unity 编译它。
    ///
    /// 为什么需要：
    ///   PanelSettings 若在运行时用 CreateInstance 创建，themeStyleSheet 为空，
    ///   Unity 会报 "No Theme Style Sheet set to PanelSettings, UI will not render properly"。
    ///
    /// 用法：菜单栏 → Tools → 生成 UI Toolkit 资源
    /// </summary>
    public static class GenerateUIAssets
    {
        const string UssPath = "Assets/UI/UIToolkit/WuxiaTheme.uss";
        const string TssPath = "Assets/UI/UIToolkit/WuxiaTheme.tss";
        const string PanelPath = "Assets/Resources/PanelSettings.asset";
        const string DoneKey = "WuxiaChess.UIAssetsGenerated.v1";

        /// <summary>
        /// 编译完成后自动检查一次：若 PanelSettings 资源缺失，则自动生成。
        /// 这样无需手动点菜单，避免"运行时创建 PanelSettings 导致无主题"的 warning。
        /// </summary>
        [InitializeOnLoadMethod]
        static void AutoGenerateOnLoad()
        {
            // 延迟到资源数据库就绪后执行
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(DoneKey, false)) return;

                if (AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath) == null)
                {
                    Generate();
                }

                SessionState.SetBool(DoneKey, true);
            };
        }

        [MenuItem("Tools/生成 UI Toolkit 资源")]
        public static void Generate()
        {
            // ---------- 1. 由 USS 生成 TSS ----------
            if (!File.Exists(UssPath))
            {
                Debug.LogError($"[GenerateUIAssets] 找不到 {UssPath}");
                return;
            }

            // 只有当 tss 不存在，或内容与 uss 不一致时才重写，避免无谓的重新导入
            string ussText = File.ReadAllText(UssPath);
            bool needWrite = true;
            if (File.Exists(TssPath) && File.ReadAllText(TssPath) == ussText)
                needWrite = false;

            if (needWrite)
            {
                File.WriteAllText(TssPath, ussText);
                AssetDatabase.ImportAsset(TssPath, ImportAssetOptions.ForceUpdate);
            }

            var tss = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(TssPath);
            if (tss == null)
            {
                Debug.LogError($"[GenerateUIAssets] {TssPath} 导入失败，请检查 USS 语法是否正确。");
                return;
            }

            // ---------- 2. 创建 / 更新 PanelSettings ----------
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            bool panelIsNew = panel == null;
            if (panelIsNew)
            {
                Directory.CreateDirectory("Assets/Resources");
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            panel.themeStyleSheet = tss;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.sortingOrder = 0;
            EditorUtility.SetDirty(panel);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[GenerateUIAssets] 完成：\n  {TssPath} ({(needWrite ? "已写入" : "无需更新")})\n" +
                      $"  {PanelPath} ({(panelIsNew ? "新建" : "更新")})");

            Selection.activeObject = panel;
            EditorGUIUtility.PingObject(panel);
        }
    }
}
