#!/usr/bin/env python3
"""Скриншот фактического прогона команды для учебного материала.

Делает снимок вывода команды в стиле `docs/visual-style.md`: тёмное окно,
моноширинный шрифт, масштаб 2x. Верстка повторяет `scripts/shot.mjs`, но не
требует Playwright: PNG рисуется из фактического вывода команды, поэтому снимок
всегда совпадает с прогоном.

Запуск:

    python3 scripts/shot_text.py --title "dotnet test" \
        --command "dotnet test --nologo" \
        --cwd solutions/practice-01 \
        --out course/chapter-01/assets/screenshots/1-p1/step-06.png

Коды возврата: 0 — снимок сделан, 2 — в выводе найден похожий на секрет текст,
3 — нет шрифта или библиотеки, 4 — команда упала (снимок всё равно рисуется,
    потому что падение — часть разбора ошибки).
"""

from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
import textwrap
from pathlib import Path

WIDTH, HEIGHT = 1600, 900
SCALE = 2
BACKGROUND = "#0d1117"
TITLE_COLOR = "#8b949e"
TEXT_COLOR = "#e6edf3"
ACCENT = "#14b8a6"

SECRET_PATTERNS = [
    re.compile(r"ghp_[A-Za-z0-9]{10,}"),
    re.compile(r"github_pat_[A-Za-z0-9_]{10,}"),
    re.compile(r"Bearer\s+[A-Za-z0-9._-]{10,}", re.IGNORECASE),
    re.compile(r"password\s*=", re.IGNORECASE),
]
FONT_CANDIDATES = [
    "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf",
    "/usr/share/fonts/truetype/liberation/LiberationMono-Regular.ttf",
    "/usr/share/fonts/TTF/DejaVuSansMono.ttf",
]


def find_font() -> str | None:
    for path in FONT_CANDIDATES:
        if Path(path).exists():
            return path
    return None


def find_secret(text: str) -> str | None:
    for pattern in SECRET_PATTERNS:
        match = pattern.search(text)
        if match:
            return match.group(0)[:12]
    return None


def capture(command: str, cwd: Path | None) -> tuple[str, int]:
    env = dict(os.environ)
    env.setdefault("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
    env.setdefault("DOTNET_NOLOGO", "1")
    env.setdefault("TERM", "dumb")
    result = subprocess.run(
        ["sh", "-c", command], cwd=str(cwd) if cwd else None,
        capture_output=True, text=True, timeout=600, env=env,
    )
    return (result.stdout or "") + (result.stderr or ""), result.returncode


def wrap_output(output: str, width: int = 92) -> list[str]:
    lines: list[str] = []
    for raw in output.rstrip().splitlines():
        if len(raw) <= width:
            lines.append(raw)
            continue
        indent = len(raw) - len(raw.lstrip())
        for piece in textwrap.wrap(raw, width=width,
                                   subsequent_indent=" " * indent) or [""]:
            lines.append(piece)
    return lines


def render(title: str, output: str, out: Path) -> None:
    from PIL import Image, ImageDraw, ImageFont

    font_path = find_font()
    if font_path is None:
        print("ERROR: нет моноширинного шрифта для снимка", file=sys.stderr)
        raise SystemExit(3)

    image = Image.new("RGB", (WIDTH, HEIGHT), BACKGROUND)
    draw = ImageDraw.Draw(image)
    title_font = ImageFont.truetype(font_path, 26)
    text_font = ImageFont.truetype(font_path, 19)
    small_font = ImageFont.truetype(font_path, 16)

    draw.rectangle([0, 0, 8, HEIGHT], fill=ACCENT)
    draw.text((44, 34), f"$ {title}", font=title_font, fill=TITLE_COLOR)

    y = 84
    for line in wrap_output(output):
        if y > HEIGHT - 40:
            draw.text((44, y), "…", font=text_font, fill=TITLE_COLOR)
            break
        draw.text((44, y), line, font=text_font, fill=TEXT_COLOR)
        y += 27

    footer = "Фактический прогон · курс МДК 01.04"
    draw.text((44, HEIGHT - 34), footer, font=small_font, fill=TITLE_COLOR)

    image = image.resize((WIDTH * SCALE, HEIGHT * SCALE), Image.LANCZOS)
    out.parent.mkdir(parents=True, exist_ok=True)
    image.save(out)


def main() -> int:
    parser = argparse.ArgumentParser(description="Снимок фактического прогона команды")
    parser.add_argument("--title", default="", help="что запускали")
    parser.add_argument("--command", required=True, help="команда")
    parser.add_argument("--cwd", default="", help="каталог запуска")
    parser.add_argument("--out", required=True, help="файл PNG")
    args = parser.parse_args()

    cwd = Path(args.cwd).resolve() if args.cwd else None
    output, code = capture(args.command, cwd)
    secret = find_secret(output)
    if secret:
        print(f"ERROR: в выводе похоже на секрет ({secret}); снимок не сделан",
              file=sys.stderr)
        return 2
    render(args.title or args.command, output, Path(args.out))
    print(f"{args.out} (код команды {code})")
    return 4 if code != 0 else 0


if __name__ == "__main__":
    raise SystemExit(main())
