---
object: course/chapter-01/lecture-01.md
verdict: нет
rubric: material-lecture@1
object_sha: sha256:38a896c7cd231cbcbbfcb0e767e5cfdd8bf6a305a13e4e1d24c0f20e61c4db7f
reviewed_at: 2026-12-10
reviewer: methodist-agent
model: deepseek (dsh)
rework: 2
return_to: 1-l1
scores:
  topic: 5
  facts: 4
  mechanics: 5
  code: 5
  structure: 4
  sources: 4
---

# Перепроверка course/chapter-01/lecture-01.md

Прошлый отчёт `docs/lecture-01-recheck-1.md`: `facts` 3, вердикт «нет», три находки.
Исправлено: `unchecked((int)3_000_000_000)` с оговоркой про `CS0221` (стр. 293–295), прогон даёт −1 294 967 296; в блоке вывода возвращён префикс `OverflowException: Arithmetic operation resulted in an overflow.` (стр. 172) — совпадает с прогоном, поэтому `code` = 5.
Осталось одно и оно же вердиктообразующее: строки 66–71 приписывают `dotnet run` сообщение `MSBUILD : Couldn't find a project to run`. На SDK 10.0.402 прогон в каталоге с двумя папками даёт `Couldn't find a project to run. Ensure a project exists in <путь>, or pass the path to the project using --project.`, а `MSBUILD : error MSB1003: Specify a project or solution file` печатает `dotnet build` — проверил обе команды.
Правка одна: убрать `MSBUILD :` у `run`, оставить префикс сборке.
Ворота: `python3 scripts/check_materials.py .` → код 0, 10 предупреждений, 2 по файлу (заголовки разделов повторяют план).
Вердикт «нет»: `facts` 4 при пороге 5 — раздел, который учит различать команды, называет чужое сообщение.
