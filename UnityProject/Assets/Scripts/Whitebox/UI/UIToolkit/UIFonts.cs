using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TextCore.Text;

namespace WuxiaChess.Whitebox.UI
{
    /// <summary>
    /// UI Toolkit 中文字体加载器。
    ///
    /// 背景：UI Toolkit 的 TextElement 默认字体不含中文字形，直接显示会变成方框（□）。
    /// 旧的 uGUI 代码用 Font.CreateDynamicFontFromOSFont("Arial", 14)，Arial 同样没有中文字形，
    /// 这也是"文字排布错乱/显示异常"的隐藏原因之一。
    ///
    /// 本类按平台优先级从系统字体中挑选可用的中文字体，并用 FontAsset 缓存。
    /// </summary>
    public static class UIFonts
    {
        // 各平台常见中文字体名（按优先级排列）
        static readonly string[] Candidates = new[]
        {
            // macOS
            "PingFang SC", "Heiti SC", "STHeiti", "Hiragino Sans GB", "Songti SC",
            // Windows
            "Microsoft YaHei", "微软雅黑", "SimHei", "黑体", "SimSun", "宋体", "DengXian",
            // Linux
            "Noto Sans CJK SC", "Source Han Sans SC", "WenQuanYi Micro Hei",
            // 兜底
            "Arial Unicode MS", "Arial",
        };

        static Font s_font;
        static bool s_tried;

        /// <summary>获取一个可显示中文的字体（找不到时回退到内置字体）。</summary>
        public static Font Get()
        {
            if (s_font != null) return s_font;
            if (s_tried) return s_font;   // 已尝试过且失败，避免每帧重试

            s_tried = true;

            // 1) 先查系统已安装字体名
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (var name in Candidates)
            {
                if (!installed.Contains(name)) continue;
                var f = Font.CreateDynamicFontFromOSFont(name, 32);
                if (f != null)
                {
                    s_font = f;
                    Debug.Log($"[UIFonts] 已加载系统中文字体：{name}");
                    return s_font;
                }
            }

            // 2) 系统字体名匹配不上时，直接尝试创建（部分平台名称有差异）
            foreach (var name in Candidates)
            {
                var f = Font.CreateDynamicFontFromOSFont(name, 32);
                if (f != null)
                {
                    s_font = f;
                    Debug.Log($"[UIFonts] 已加载字体（名称未在系统列表匹配）：{name}");
                    return s_font;
                }
            }

            // 3) 最终兜底：Unity 内置字体（不含中文，但保证不崩）
            s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (s_font == null) s_font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Debug.LogWarning("[UIFonts] 未找到系统中文字体，回退到内置字体（中文会显示为方框）。" +
                             $"已安装字体数：{installed.Count}");
            return s_font;
        }

        /// <summary>
        /// 把字体应用到整个 UI 树。
        ///
        /// 关键：UI Toolkit 的 unityFont **不会像 CSS 那样继承**——
        /// 只在根节点设置会导致所有子元素报 "No Font Asset has been assigned" 且不渲染文字。
        /// 因此必须递归遍历每个 TextElement 逐个设置。
        ///
        /// 同时注册 RegisterCallback 以便后续动态添加的子元素也自动获得字体
        /// （通过 AttachToPanelEvent 在元素挂载时补设）。
        /// </summary>
        public static void Apply(VisualElement root)
        {
            if (root == null) return;
            var def = GetDefinition();
            if (!def.HasValue) return;

            // 递归设置：对当前树中所有元素
            ApplyRecursive(root, def.Value);

            // 对之后动态添加的元素：监听挂载事件补设
            root.RegisterCallback<AttachToPanelEvent>(evt =>
            {
                // 新挂载的元素（含其子树）都需要字体
                ApplyRecursive(evt.target as VisualElement, def.Value);
            });
        }

        static void ApplyRecursive(VisualElement ve, FontDefinition def)
        {
            if (ve == null) return;

            // 只有文本类元素需要字体，但统一设置也无副作用
            ve.style.unityFontDefinition = def;

            // 递归子元素
            foreach (var child in ve.Children())
                ApplyRecursive(child, def);
        }

        /// <summary>
        /// 为新创建的元素单独应用字体（用于运行时代码 Add 的元素）。
        /// </summary>
        public static void ApplyTo(VisualElement ve)
        {
            if (ve == null) return;
            var def = GetDefinition();
            if (def.HasValue) ve.style.unityFontDefinition = def.Value;
        }

        /// <summary>
        /// 从 Resources 加载项目内自带的中文字体资源。
        ///
        /// 用法：把任意中文 TTF/OTF（如思源黑体、Noto Sans SC）放到
        ///   Assets/Resources/Fonts/
        /// 目录下即可，文件名不限（取第一个找到的）。
        ///
        /// 为什么需要它：系统字体在打包后可能不存在，且 TextCore 对
        /// 动态字体支持有限，自带字体是唯一 100% 可靠的方案。
        /// </summary>
        static FontAsset LoadFontAssetFromResources()
        {
            // ① 优先：已是 TextCore FontAsset 的资源（在 Inspector 里把字体
            //    的 "Font Asset" 类型改为 "TextCore Font Asset" 时）
            var fa = Resources.Load<FontAsset>("Fonts/ChineseFont");
            if (fa != null) return fa;

            var all = Resources.LoadAll<FontAsset>("Fonts");
            if (all != null && all.Length > 0) return all[0];

            // ② 次选：普通 TTF 导入的 legacy Font 资源，运行时转成 FontAsset
            var font = Resources.Load<Font>("Fonts/ChineseFont");
            if (font != null)
            {
                var created = FontAsset.CreateFontAsset(font);
                if (created != null) return created;
            }

            return null;
        }

        // ===== FontAsset 缓存 =====
        // 关键：UI Toolkit（TextCore）渲染文字需要 FontAsset，而不是 legacy Font。
        // 直接给 style.unityFontDefinition 传 legacy Font，TextCore 不会自动生成
        // FontAsset，运行时会报 "Can't Generate Mesh, No Font Asset has been assigned."
        // 因此必须用 FontAsset.CreateFontAsset(Font) 显式转换。

        static FontDefinition? s_definition;

        /// <summary>获取可直接用于 style.unityFontDefinition 的字体定义。</summary>
        public static FontDefinition? GetDefinition()
        {
            if (s_definition.HasValue) return s_definition;

            // 路径 A：优先加载项目内自带的 TTF/OTF 字体资源（最可靠，打包后也一致）
            var asset = LoadFontAssetFromResources();
            if (asset != null)
            {
                s_definition = FontDefinition.FromSDFFont(asset);
                Debug.Log($"[UIFonts] 使用项目内字体资源：{asset.name}");
                return s_definition;
            }

            // 路径 B：按系统字体名让 TextCore 直接创建 FontAsset
            // 注意：不能用 Font.CreateDynamicFontFromOSFont —— 那得到的是没有字体数据的
            // 空壳 Font，TextCore 会报 "Unable to load font face"。
            foreach (var name in Candidates)
            {
                try
                {
                    var fa = FontAsset.CreateFontAsset(name, "Regular", 32);
                    if (fa != null && fa.characterTable != null)
                    {
                        s_definition = FontDefinition.FromSDFFont(fa);
                        Debug.Log($"[UIFonts] 已按系统字体名创建 FontAsset：{name}");
                        return s_definition;
                    }
                }
                catch { /* 该字体名不可用，试下一个 */ }
            }

            // 路径 C：兜底，legacy Font（中文可能不显示，但不会崩）
            var font = Get();
            if (font != null)
            {
                s_definition = FontDefinition.FromFont(font);
                Debug.LogWarning("[UIFonts] 未能创建 FontAsset，回退 legacy Font（中文可能显示为方框）");
            }
            return s_definition;
        }
    }
}
