---
object: course/chapter-01/selfwork-01.md
verdict: да
rubric: material-practice@1
object_sha: sha256:785a79ad03e964a5a324b8fced13611ba315fa32e6168014bbacc67c8b99dcc9
reviewed_at: 2026-12-10
reviewer: methodist-agent
model: deepseek (dsh)
rework: 2
return_to: none
scores:
  outcomes: 4
  walkthrough: 5
  variants: 5
  reference: 5
  criteria: 4
  environment: 4
---

# Перепроверка course/chapter-01/selfwork-01.md

Прошлый отчёт `docs/selfwork-01-recheck-1.md`: `walkthrough` 3, `reference` 4, вердикт «нет», `return_to: 1-s1`.
Оба блокера прошлого раза закрыты: шаг 2 даёт имя файла, `namespace Calc;` и `public static class Calculator`; шаг 5 содержит листинг тестов, `rm tests/Calc.Tests/UnitTest1.cs` и ожидание `Passed: 5` — сходится с четырьмя `InlineData` и одним `Fact`.
Прогон слепым студентом есть и положительный: `docs/student-run-1-s1.md`, вердикт «прошёл» — все шаги выполнены дословно, вывод `12 / 4 = 3` воспроизведён.
Эталон: в копии `solutions/selfwork-01` — `Passed! 10, Failed: 0`; мутация `"*" => left + right` даёт `Failed: 1`, то есть набор проверяет приёмку, а не реализацию.
Осталось редакционное: шаг 3 обещает тест деления на ноль, который появляется только в шаге 5 (студент обошёл его временным тестом); отступы листинга шага 2 сбиты; критериев шесть при норме 2–5; снимки не по шагам.
Ворота: `check_materials.py .` → 0, 10 предупреждений, к этому файлу ни одного.
Вердикт «да»: провалов нет (`outcomes` 4, `walkthrough` 5, `variants` 5, `reference` 5, `criteria` 4, `environment` 4 — все на пороге или выше).
