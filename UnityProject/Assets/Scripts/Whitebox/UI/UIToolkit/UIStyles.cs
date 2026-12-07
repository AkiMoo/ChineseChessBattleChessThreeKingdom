using UnityEngine;
using UnityEngine.UIElements;

namespace WuxiaChess.Whitebox.UI
{
    /// <summary>
    /// 程序化样式工具。
    ///
    /// 为什么不用 USS 文件？
    ///   UI Toolkit 的 StyleSheet 只能通过资源引用加载，无法在运行时从字符串解析。
    ///   本项目是"纯代码搭建、无预制体"风格，若强依赖 .uss 资源引用，
    ///   一旦资源移动/丢失就会导致界面完全无样式（比旧 uGUI 更脆弱）。
    ///
    /// 因此这里用 C# 扩展方法构建样式，语义与 WuxiaTheme.uss 保持一致，
    /// 两者可共存：.uss 供 UI Builder 可视化调试，代码保证运行时一定生效。
    /// </summary>
    public static class UIStyles
    {
        // ===== 调色板 =====
        public static readonly Color PanelBg      = new Color(0.102f, 0.102f, 0.122f, 0.92f);
        public static readonly Color PanelBorder  = new Color(0.851f, 0.702f, 0.302f, 0.60f);
        public static readonly Color TextLight    = new Color(0.949f, 0.929f, 0.878f);
        public static readonly Color TextDim      = new Color(0.651f, 0.620f, 0.580f);
        public static readonly Color AccentGold   = new Color(0.949f, 0.780f, 0.302f);
        public static readonly Color AccentRed    = new Color(0.851f, 0.302f, 0.322f);
        public static readonly Color AccentGreen  = new Color(0.482f, 0.788f, 0.482f);
        public static readonly Color AccentBlue   = new Color(0.541f, 0.706f, 0.910f);
        public static readonly Color AccentOrange = new Color(0.910f, 0.643f, 0.302f);
        public static readonly Color OverlayBg    = new Color(0.071f, 0.071f, 0.094f, 0.98f);
        public static readonly Color CardBg       = new Color(0.149f, 0.149f, 0.180f, 0.96f);

        // ===== 通用 =====

        /// <summary>铺满父容器（绝对定位四边贴齐）。</summary>
        public static T Stretch<T>(this T e) where T : VisualElement
        {
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.top = 0; e.style.right = 0; e.style.bottom = 0;
            return e;
        }

        /// <summary>
        /// 全屏不透明遮罩背景。
        /// 标记 fullscreen-overlay 类：UIPointerGuard 会忽略它，
        /// 使战斗 HUD 面板之外的空白区域不阻挡棋盘点击。
        /// </summary>
        public static VisualElement MakeOverlay(Color? color = null)
        {
            var ve = new VisualElement();
            ve.Stretch();
            ve.AddToClassList("fullscreen-overlay");
            ve.style.backgroundColor = color ?? OverlayBg;
            return ve;
        }

        /// <summary>标准面板容器（深色底 + 金边 + 圆角）。</summary>
        public static VisualElement MakePanel()
        {
            var ve = new VisualElement();
            ve.style.backgroundColor = PanelBg;
            ve.SetBorder(PanelBorder, 1);
            ve.SetRadius(6);
            return ve;
        }

        public static T SetBorder<T>(this T e, Color c, float w = 1f) where T : VisualElement
        {
            e.style.borderLeftWidth = w;   e.style.borderRightWidth = w;
            e.style.borderTopWidth = w;    e.style.borderBottomWidth = w;
            e.style.borderLeftColor = c;   e.style.borderRightColor = c;
            e.style.borderTopColor = c;    e.style.borderBottomColor = c;
            return e;
        }

        public static T SetRadius<T>(this T e, float r) where T : VisualElement
        {
            e.style.borderTopLeftRadius = r;     e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r;  e.style.borderBottomRightRadius = r;
            return e;
        }

        public static T SetMargin<T>(this T e, float t, float r, float b, float l) where T : VisualElement
        {
            e.style.marginTop = t; e.style.marginRight = r;
            e.style.marginBottom = b; e.style.marginLeft = l;
            return e;
        }

        public static T SetMargin<T>(this T e, float all) where T : VisualElement
            => e.SetMargin(all, all, all, all);

        public static T SetPadding<T>(this T e, float t, float r, float b, float l) where T : VisualElement
        {
            e.style.paddingTop = t; e.style.paddingRight = r;
            e.style.paddingBottom = b; e.style.paddingLeft = l;
            return e;
        }

        public static T SetPadding<T>(this T e, float all) where T : VisualElement
            => e.SetPadding(all, all, all, all);

        // ===== 文字 =====

        /// <summary>正文标签（自动换行，不溢出）。</summary>
        public static Label MakeText(string text, int size = 17, Color? color = null)
        {
            var lbl = new Label(text);
            lbl.style.fontSize = size;
            lbl.style.color = color ?? TextLight;
            lbl.style.whiteSpace = WhiteSpace.Normal;   // 关键：自动换行
            lbl.style.marginBottom = 2;
            UIFonts.ApplyTo(lbl);   // 动态创建的元素必须显式注入字体
            return lbl;
        }

        /// <summary>小节标题。</summary>
        public static Label MakeSectionTitle(string text, Color? color = null)
        {
            var lbl = MakeText(text, 20, color ?? TextLight);
            lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            lbl.style.marginTop = 8;
            lbl.style.marginBottom = 4;
            return lbl;
        }

        /// <summary>大标题（页面级）。</summary>
        public static Label MakePageTitle(string text)
        {
            var lbl = MakeText(text, 38, AccentGold);
            lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            lbl.style.marginTop = 24;
            lbl.style.marginBottom = 16;
            return lbl;
        }

        // ===== 按钮 =====

        public static Button MakeButton(string text, System.Action onClick, bool primary = true)
        {
            var btn = new Button(() => onClick?.Invoke());
            btn.text = text;
            btn.style.height = 46;
            btn.style.fontSize = 19;
            btn.style.unityFontStyleAndWeight = FontStyle.Bold;
            btn.style.marginTop = 6;
            btn.SetRadius(5);
            UIFonts.ApplyTo(btn);   // Button 的 text 内部是 TextElement，需注入字体

            var bg = primary ? AccentGold : new Color(0.28f, 0.28f, 0.34f);
            var fg = primary ? new Color(0.10f, 0.08f, 0.06f) : TextLight;
            btn.style.backgroundColor = bg;
            btn.style.color = fg;

            // 悬停/按下反馈
            btn.RegisterCallback<MouseEnterEvent>(_ => btn.style.backgroundColor = Lighten(bg, 0.18f));
            btn.RegisterCallback<MouseLeaveEvent>(_ => btn.style.backgroundColor = bg);
            return btn;
        }

        /// <summary>卡片容器（可点击）。</summary>
        public static VisualElement MakeCard(System.Action onClick)
        {
            var card = new VisualElement();
            card.style.width = 300;
            card.style.marginTop = 12; card.style.marginBottom = 12;
            card.style.marginLeft = 12; card.style.marginRight = 12;
            card.SetPadding(16);
            card.style.backgroundColor = CardBg;
            card.SetBorder(new Color(0.851f, 0.702f, 0.302f, 0.4f), 1);
            card.SetRadius(8);

            card.RegisterCallback<MouseEnterEvent>(_ =>
            {
                card.style.backgroundColor = new Color(0.204f, 0.204f, 0.243f, 0.98f);
                card.SetBorder(AccentGold, 1);
            });
            card.RegisterCallback<MouseLeaveEvent>(_ =>
            {
                card.style.backgroundColor = CardBg;
                card.SetBorder(new Color(0.851f, 0.702f, 0.302f, 0.4f), 1);
            });
            if (onClick != null)
                card.RegisterCallback<ClickEvent>(_ => onClick());
            return card;
        }

        /// <summary>顶部分隔线。</summary>
        public static VisualElement MakeDivider()
        {
            var d = new VisualElement();
            d.style.height = 1;
            d.style.backgroundColor = new Color(0.851f, 0.702f, 0.302f, 0.25f);
            d.style.marginTop = 8; d.style.marginBottom = 8;
            return d;
        }

        /// <summary>竖直弹性占位（把后续元素推到容器底部）。</summary>
        public static VisualElement MakeFlexSpacer()
        {
            var s = new VisualElement();
            s.style.flexGrow = 1;
            return s;
        }

        // ===== 辅助 =====

        public static Color Lighten(Color c, float amount)
        {
            return new Color(
                Mathf.Clamp01(c.r + amount),
                Mathf.Clamp01(c.g + amount),
                Mathf.Clamp01(c.b + amount),
                c.a);
        }

        /// <summary>派系配色（蜀红 / 魏蓝 / 吴绿 / 群黄褐）。</summary>
        public static Color FactionColor(Faction f)
        {
            switch (f)
            {
                case Faction.Shu: return new Color(0.851f, 0.302f, 0.251f);
                case Faction.Wei: return new Color(0.302f, 0.451f, 0.851f);
                case Faction.Wu:  return new Color(0.251f, 0.702f, 0.400f);
                default:          return new Color(0.549f, 0.451f, 0.251f);
            }
        }

        public static string FactionName(Faction f)
        {
            switch (f)
            {
                case Faction.Shu: return "蜀";
                case Faction.Wei: return "魏";
                case Faction.Wu:  return "吴";
                default:          return "群";
            }
        }

        public static string ArchetypeName(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return "车";
                case PieceArchetype.Ma:    return "马";
                case PieceArchetype.Pao:   return "炮";
                case PieceArchetype.Bing:  return "兵";
                case PieceArchetype.Xiang: return "象";
                case PieceArchetype.Shi:   return "士";
                default:                   return "将";
            }
        }

        /// <summary>Colored 富文本片段（UI Toolkit 支持 &lt;color=#hex&gt;）。</summary>
        public static string Colored(string text, Color c)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{text}</color>";
        }
    }
}
