#!/usr/bin/env python3
"""Собирает HTML-колоду и PDF презентации из `presentation-NN.md`.

Презентация в курсе хранится как Markdown: слайды разделены `---`, заголовок
слайда `#` или `##`, заметки — `<!-- notes: … -->`. Этот скрипт печатает из
того же Markdown страницу 1280×720 на слайд и PDF через Chrome, чтобы студент
получил презентацию без сборки React-колоды из `templates/presentation/`.

Запуск из корня репозитория предмета:

    python3 scripts/build_deck.py --presentation course/chapter-01/presentation-01.md \
        --lesson 1-l1
    python3 scripts/build_deck.py --all          # все презентации из plan.yml

Результат: `presentations/built/<id>/index.html` и `course.pdf`.
"""

from __future__ import annotations

import argparse
import html
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parent.parent
BUILT = ROOT / "presentations" / "built"
NOTES = re.compile(r"<!--\s*notes:(.*?)-->", re.S)
FENCE = re.compile(r"^```(\w*)\s*$")

CSS = """
:root {
  --ink: #0F2740; --accent: #14B8A6; --warn: #F59E0B;
  --code-bg: #0B1220; --paper: #F8FAFC; --muted: #64748B;
}
@page { size: 1280px 720px; margin: 0; }
* { box-sizing: border-box; }
body {
  margin: 0; background: var(--paper); color: var(--ink);
  font-family: Inter, "DejaVu Sans", Arial, sans-serif;
}
.slide {
  width: 1280px; height: 720px; padding: 64px 72px; position: relative;
  page-break-after: always; break-after: page; overflow: hidden;
  display: flex; flex-direction: column; gap: 22px;
}
.slide:last-child { page-break-after: auto; }
.slide::before {
  content: ""; position: absolute; left: 0; top: 0; width: 12px; height: 100%;
  background: var(--accent);
}
h1 { font-size: 56px; line-height: 1.1; margin: 0 0 8px; }
h2 { font-size: 44px; line-height: 1.15; margin: 0 0 8px; }
.subtitle { font-size: 26px; color: var(--muted); }
.lead { font-size: 28px; margin: 0; }
ul, ol { margin: 0; padding-left: 34px; }
li { font-size: 28px; line-height: 1.45; margin-bottom: 14px; }
code { font-family: "JetBrains Mono", "DejaVu Sans Mono", monospace;
  font-size: 24px; background: #E2E8F0; padding: 2px 6px; border-radius: 4px; }
pre { background: var(--code-bg); color: #E6EDF3; padding: 24px 28px;
  border-radius: 12px; margin: 0; overflow: hidden; }
pre code { background: none; color: inherit; font-size: 22px; line-height: 1.4;
  padding: 0; }
figure { margin: 0; display: flex; flex-direction: column; gap: 10px;
  align-items: flex-start; }
figure img { max-width: 100%; max-height: 380px; }
figcaption { font-size: 20px; color: var(--muted); font-style: italic; }
.footer { position: absolute; left: 72px; bottom: 28px; right: 72px;
  display: flex; justify-content: space-between; font-size: 18px;
  color: var(--muted); }
"""

PAGE = """<!doctype html>
<html lang="ru"><head><meta charset="utf-8">
<title>{title}</title><style>{css}</style></head>
<body>
{slides}
</body></html>
"""


def split_slides(text: str) -> list[str]:
    chunks = re.split(r"^\s*---\s*$", text, flags=re.MULTILINE)
    return [chunk.strip() for chunk in chunks if chunk.strip()]


def render_inline(text: str) -> str:
    text = html.escape(text)
    text = re.sub(r"`([^`]+)`", r"<code>\1</code>", text)
    text = re.sub(r"\*\*([^*]+)\*\*", r"<strong>\1</strong>", text)
    text = re.sub(r"(?<!\*)\*([^*]+)\*(?!\*)", r"<em>\1</em>", text)
    return text


def render_slide(chunk: str, assets: dict[str, str]) -> str:
    """Один слайд: заголовок, подзаголовок, списки, абзацы, код и картинки."""
    chunk = NOTES.sub("", chunk).strip()
    title = ""
    subtitle = ""
    body: list[str] = []
    code: list[str] = []
    in_code = False
    list_kind: str | None = None

    def close_list() -> None:
        nonlocal list_kind
        if list_kind:
            body.append(f"</{list_kind}>")
            list_kind = None

    def open_list(kind: str) -> None:
        nonlocal list_kind
        if list_kind != kind:
            close_list()
            body.append(f"<{kind}>")
            list_kind = kind

    for line in chunk.splitlines():
        fence = FENCE.match(line.strip())
        if fence:
            close_list()
            if in_code:
                body.append("<pre><code>" + html.escape("\n".join(code))
                            + "</code></pre>")
                code = []
                in_code = False
            else:
                in_code = True
            continue
        if in_code:
            code.append(line)
            continue
        stripped = line.strip()
        if not stripped:
            continue
        if stripped.startswith("# ") and not title:
            close_list()
            title = render_inline(stripped[2:])
            continue
        if stripped.startswith("## ") and not title:
            close_list()
            title = render_inline(stripped[3:])
            continue
        image = re.match(r"!\[([^\]]*)\]\(([^)]+)\)", stripped)
        if image:
            close_list()
            alt, target = image.group(1), image.group(2)
            src = assets.get(target, target)
            body.append(f'<figure><img src="{html.escape(src)}" '
                        f'alt="{html.escape(alt)}">'
                        f'<figcaption>{html.escape(alt)}</figcaption></figure>')
            continue
        ordered = re.match(r"^\d+\.\s+(.*)$", stripped)
        if ordered:
            open_list("ol")
            body.append(f"<li>{render_inline(ordered.group(1))}</li>")
            continue
        if stripped.startswith("- ") or stripped.startswith("* "):
            open_list("ul")
            body.append(f"<li>{render_inline(stripped[2:])}</li>")
            continue
        close_list()
        if not title and not subtitle:
            subtitle = render_inline(stripped)
            continue
        body.append(f'<p class="lead">{render_inline(stripped)}</p>')
    close_list()
    if in_code and code:
        body.append("<pre><code>" + html.escape("\n".join(code)) + "</code></pre>")

    parts = []
    if title:
        tag = "h1" if not subtitle else "h2"
        parts.append(f"<{tag}>{title}</{tag}>")
    if subtitle:
        parts.append(f'<div class="subtitle">{subtitle}</div>')
    parts.extend(body)
    return '<section class="slide">' + "\n".join(parts) + "</section>"


def copy_assets(presentation: Path, slides: list[str], folder: Path) -> dict[str, str]:
    """Копирует картинки слайдов в собранную колоду и возвращает карту путей."""
    mapping: dict[str, str] = {}
    for chunk in slides:
        for _alt, target in re.findall(r"!\[([^\]]*)\]\(([^)]+)\)", chunk):
            if target.startswith("http"):
                continue
            source = (presentation.parent / target).resolve()
            if not source.exists():
                continue
            relative = Path("assets") / source.parent.name / source.name
            destination = folder / relative
            destination.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, destination)
            mapping[target] = str(relative).replace("\\", "/")
    return mapping


def build(presentation: Path, lesson: str, title: str, code: str) -> Path:
    text = presentation.read_text(encoding="utf-8")
    if text.startswith("---"):
        end = text.find("\n---", 4)
        text = text[end + 4:] if end >= 0 else text
    slides = split_slides(text)
    out = BUILT / lesson
    out.mkdir(parents=True, exist_ok=True)
    assets = copy_assets(presentation, slides, out)
    body = "\n".join(render_slide(chunk, assets) for chunk in slides)
    total = len(slides)
    footer_less = body.replace(
        "</section>",
        f'<div class="footer"><span>{html.escape(code)} · {html.escape(title)}</span>'
        f'<span>{lesson}</span></div></section>')
    page = PAGE.format(title=html.escape(title), css=CSS, slides=footer_less)
    (out / "index.html").write_text(page, encoding="utf-8")
    return out


def print_pdf(folder: Path) -> bool:
    chrome = shutil.which("google-chrome") or shutil.which("chromium")
    if not chrome:
        print("WARN: нет Chrome — PDF не напечатан", file=sys.stderr)
        return False
    pdf = folder / "course.pdf"
    with tempfile.TemporaryDirectory() as tmp:
        result = subprocess.run(
            [chrome, "--headless", "--disable-gpu", "--no-sandbox",
             "--no-pdf-header-footer", "--virtual-time-budget=4000",
             f"--print-to-pdf={pdf}",
             (folder / "index.html").as_uri()],
            capture_output=True, text=True, timeout=180)
    if not pdf.exists():
        print(f"WARN: Chrome не напечатал PDF: {result.stderr[-300:]}",
              file=sys.stderr)
        return False
    return True


def plan_presentations() -> list[tuple[str, Path]]:
    plan = yaml.safe_load((ROOT / "plan.yml").read_text(encoding="utf-8")) or {}
    items: list[tuple[str, Path]] = []
    for section in plan.get("sections") or []:
        for lesson in section.get("lessons") or []:
            deck = str(lesson.get("presentation") or "")
            if not deck:
                continue
            path = ROOT / deck
            if path.exists() and lesson.get("planned") is False:
                items.append((str(lesson.get("id")), path))
    return items


def main() -> int:
    parser = argparse.ArgumentParser(description="Сборка HTML-колоды и PDF")
    parser.add_argument("--presentation", help="путь к presentation-NN.md")
    parser.add_argument("--lesson", help="id занятия, например 1-l1")
    parser.add_argument("--all", action="store_true", help="собрать все из plan.yml")
    parser.add_argument("--no-pdf", action="store_true", help="только HTML")
    args = parser.parse_args()

    course = yaml.safe_load((ROOT / "course.yaml").read_text(encoding="utf-8")) or {}
    meta = course.get("course") or {}
    title = f"{meta.get('code', '')} {meta.get('title', '')}".strip()
    code = str(meta.get("code", ""))

    jobs: list[tuple[str, Path]] = []
    if args.all:
        jobs = plan_presentations()
    elif args.presentation and args.lesson:
        jobs = [(args.lesson, ROOT / args.presentation)]
    else:
        parser.error("нужен --all или пара --presentation/--lesson")

    built = 0
    for lesson, path in jobs:
        if not path.exists():
            print(f"WARN: нет файла {path.relative_to(ROOT)}", file=sys.stderr)
            continue
        folder = build(path, lesson, title, code)
        made_pdf = False if args.no_pdf else print_pdf(folder)
        built += 1
        print(f"Колода: {folder.relative_to(ROOT)}/index.html"
              + ("; course.pdf" if made_pdf else ""))
    print(f"Собрано презентаций: {built}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
