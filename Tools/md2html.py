#!/usr/bin/env python3
"""
把 Docs 下的 Markdown 转成带样式的 HTML 阅读版。

用法：
    python3 Tools/md2html.py                     # 转换 Docs 下所有 .md
    python3 Tools/md2html.py Docs/xxx.md         # 转换指定文件

输出到 Docs/html/<原名>.html，然后可直接用浏览器打开。
"""

import os
import re
import sys
import html
import markdown


# ============ 样式 ============

CSS = """
:root {
  --bg: #faf9f6;
  --fg: #2c2a26;
  --muted: #6b665e;
  --border: #e0ddd5;
  --accent: #a8763e;
  --code-bg: #f2f0eb;
  --table-head: #f0ede6;
  --quote-bg: #f6f3ec;
}

* { box-sizing: border-box; }

body {
  margin: 0;
  padding: 0;
  background: var(--bg);
  color: var(--fg);
  font-family: -apple-system, "PingFang SC", "Hiragino Sans GB",
               "Microsoft YaHei", "Helvetica Neue", sans-serif;
  font-size: 16px;
  line-height: 1.75;
  -webkit-font-smoothing: antialiased;
}

/* 正文容器 */
.container {
  max-width: 900px;
  margin: 0 auto;
  padding: 56px 32px 120px;
}

/* 标题 */
h1 {
  font-size: 2.1em;
  font-weight: 700;
  margin: 0 0 0.6em;
  padding-bottom: 0.4em;
  border-bottom: 3px solid var(--accent);
  letter-spacing: -0.01em;
}

h2 {
  font-size: 1.55em;
  font-weight: 700;
  margin: 2.2em 0 0.7em;
  padding-left: 0.55em;
  border-left: 5px solid var(--accent);
  letter-spacing: -0.01em;
}

h3 {
  font-size: 1.2em;
  font-weight: 600;
  margin: 1.8em 0 0.6em;
  color: #3d3a34;
}

h4 {
  font-size: 1.05em;
  font-weight: 600;
  margin: 1.4em 0 0.5em;
  color: var(--muted);
}

/* 段落与列表 */
p { margin: 0.9em 0; }

ul, ol { margin: 0.9em 0; padding-left: 1.6em; }
li { margin: 0.35em 0; }
li > ul, li > ol { margin: 0.3em 0; }

/* 引用块 */
blockquote {
  margin: 1.2em 0;
  padding: 0.85em 1.2em;
  background: var(--quote-bg);
  border-left: 4px solid var(--accent);
  border-radius: 0 6px 6px 0;
  color: #4a463f;
}
blockquote p { margin: 0.35em 0; }

/* 行内代码 */
code {
  font-family: "SF Mono", Menlo, Consolas, "Liberation Mono", monospace;
  font-size: 0.87em;
  background: var(--code-bg);
  padding: 0.15em 0.42em;
  border-radius: 4px;
  color: #8a4b2a;
  border: 1px solid var(--border);
}

/* 代码块 */
pre {
  margin: 1.2em 0;
  padding: 18px 20px;
  background: #f7f5f0;
  border: 1px solid var(--border);
  border-radius: 8px;
  overflow-x: auto;
  line-height: 1.5;
}
pre code {
  background: none;
  border: none;
  padding: 0;
  color: #3a3730;
  font-size: 13px;
  white-space: pre;
}

/* 表格 */
table {
  width: 100%;
  margin: 1.3em 0;
  border-collapse: collapse;
  font-size: 0.94em;
  background: #fff;
  border-radius: 8px;
  overflow: hidden;
  box-shadow: 0 1px 3px rgba(0,0,0,0.06);
}
thead { background: var(--table-head); }
th {
  text-align: left;
  font-weight: 600;
  padding: 11px 14px;
  border-bottom: 2px solid var(--border);
  white-space: nowrap;
}
td {
  padding: 10px 14px;
  border-bottom: 1px solid var(--border);
  vertical-align: top;
}
tbody tr:last-child td { border-bottom: none; }
tbody tr:hover { background: #fbfaf7; }

/* 分隔线 */
hr {
  margin: 2.5em 0;
  border: none;
  height: 1px;
  background: var(--border);
}

/* 链接 */
a { color: var(--accent); text-decoration: none; }
a:hover { text-decoration: underline; }

/* 顶部返回栏 */
.topbar {
  position: sticky;
  top: 0;
  z-index: 10;
  background: rgba(250, 249, 246, 0.92);
  backdrop-filter: blur(8px);
  border-bottom: 1px solid var(--border);
  padding: 10px 32px;
  font-size: 0.86em;
  color: var(--muted);
}

/* 窄屏 */
@media (max-width: 720px) {
  .container { padding: 32px 18px 80px; }
  body { font-size: 15px; }
  pre { font-size: 12px; }
  table { font-size: 0.85em; }
}
"""

HTML_TEMPLATE = """<!DOCTYPE html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title}</title>
<style>{css}</style>
</head>
<body>
<div class="topbar">{topbar}</div>
<div class="container">
{body}
</div>
</body>
</html>
"""


def convert(md_path: str, out_dir: str, nav: str = "") -> str:
    """把单个 md 文件转成 html，返回输出路径。"""
    with open(md_path, "r", encoding="utf-8") as f:
        text = f.read()

    # 提取一级标题作为页面标题
    m = re.search(r"^#\s+(.+)$", text, re.MULTILINE)
    title = m.group(1).strip() if m else os.path.basename(md_path)

    body = markdown.markdown(
        text,
        extensions=[
            "fenced_code",   # ``` 代码块
            "tables",        # 表格
            "toc",           # 目录锚点
            "sane_lists",    # 列表解析更准确
            "attr_list",
        ],
        extension_configs={
            "toc": {"permalink": False},
        },
    )

    out = HTML_TEMPLATE.format(
        title=html.escape(title),
        css=CSS,
        topbar=nav or f"{html.escape(os.path.basename(md_path))}",
        body=body,
    )

    os.makedirs(out_dir, exist_ok=True)
    name = os.path.splitext(os.path.basename(md_path))[0] + ".html"
    out_path = os.path.join(out_dir, name)

    with open(out_path, "w", encoding="utf-8") as f:
        f.write(out)

    return out_path


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

    if len(sys.argv) > 1:
        targets = [os.path.abspath(p) for p in sys.argv[1:]]
    else:
        docs = os.path.join(root, "Docs")
        targets = [
            os.path.join(docs, n)
            for n in sorted(os.listdir(docs))
            if n.endswith(".md")
        ]

    if not targets:
        print("没有找到 .md 文件")
        return

    out_dir = os.path.join(root, "Docs", "html")

    # 生成导航栏（在多个文件间跳转）
    names = [os.path.splitext(os.path.basename(p))[0] for p in targets]
    nav_parts = ['<a href="index.html">📖 文档索引</a>']
    for n in names:
        nav_parts.append(f'<a href="{html.escape(n)}.html">{html.escape(n)}</a>')
    nav = ' <span style="opacity:.35">·</span> '.join(nav_parts)

    for p in targets:
        out = convert(p, out_dir, nav=nav)
        print(f"✓ {os.path.relpath(p, root)}  →  {os.path.relpath(out, root)}")

    # 生成索引页
    items = "\n".join(
        f'<li><a href="{html.escape(n)}.html">{html.escape(n)}</a></li>' for n in names
    )
    index_body = f"<h1>文档索引</h1>\n<ul>\n{items}\n</ul>"
    index_html = HTML_TEMPLATE.format(
        title="文档索引", css=CSS, topbar="文档索引", body=index_body
    )
    index_path = os.path.join(out_dir, "index.html")
    with open(index_path, "w", encoding="utf-8") as f:
        f.write(index_html)
    print(f"✓ 索引页  →  {os.path.relpath(index_path, root)}")


if __name__ == "__main__":
    main()
