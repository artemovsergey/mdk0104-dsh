---
object: course/chapter-04/practice-12.md
verdict: нет
rubric: material-practice@1
object_sha: sha256:cd8a187553c9037b6fbd3ddd31a0a20c79512b4b3b4aa0f4aef4f624788da412
reviewed_at: 2026-12-10
reviewer: methodist-agent
model: deepseek (dsh)
rework: 2
return_to: 4-p12
scores:
  outcomes: 5
  walkthrough: 3
  variants: 4
  reference: 5
  criteria: 5
  environment: 4
---

# Перепроверка course/chapter-04/practice-12.md

Прошлый отчёт `docs/practice-12-recheck-2.md`: вердикт «нет», `return_to: 4-p12`.
Закрыто: шаг 2 даёт полные листинги `Product` и `CatalogContext` с `using`; шаг 3 закрыт скобкой класса и получил собственную проверку `dotnet build`; шаг 5 получил команду `dotnet run … | grep -c "стр."` → `2`; шаг 6 содержит все девять тестов, `rm tests/CatalogQuery.Tests/UnitTest1.cs` и `Passed: 9`, что сходится с 5 `Fact` и 2 `Theory` по два случая; фраза «дальше по образцу добавьте…» убрана.
`reference` 5: `NewContext()` эталона и текста добавляет товары по убыванию цены, поэтому без `OrderBy`/`ThenBy` `First_page_returns_cheapest_item` краснеет — сортировка набором теперь проверяется.
Не закрыто и блокирует вердикт: прогона на текущей версии нет. `docs/student-run-4-p12.md` — «не прошёл», отчёт описывает текст до правок 3060f04 / dcbef65 / 9f8105c, все шесть его находок в тексте закрыты, но подтверждения прогоном по рубрике нет.
Осталось мелкое: в ожидаемом выводе шага 6 стоит замер `Duration: 696 ms` — на другой машине будет другое число; снимки по-прежнему не по шагам (`step-01.png` в шагах 2–4, `step-02.png` в шагах 5–6).
Ворота: `check_materials.py .` → 0, 10 предупреждений, к этому файлу ни одного.
Вердикт «нет»: `walkthrough` 3 при пороге 5 — без прогона слепым студентом с вердиктом «прошёл» рубрика не даёт «да».
