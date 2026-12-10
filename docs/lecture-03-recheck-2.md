---
object: course/chapter-02/lecture-03.md
verdict: да
rubric: material-lecture@1
object_sha: sha256:c7c9603bcf9397d5447431a64bcced53005117b4819630b8969c8cfefa541775
reviewed_at: 2026-12-10
reviewer: methodist-agent
model: deepseek (dsh)
rework: 2
return_to: none
scores:
  topic: 5
  facts: 5
  mechanics: 5
  code: 4
  structure: 4
  sources: 4
---

# Перепроверка course/chapter-02/lecture-03.md

Прошлый отчёт `docs/lecture-03-recheck-1.md`: `facts` 4, вердикт «нет», `return_to: 2-l3`.
Блокер закрыт: в `set` теперь `nameof(Price)` (стр. 151), прогон печатает `ArgumentOutOfRangeException: Цена не может быть отрицательной (Parameter 'Price')` — совпадает с блоком; пояснение на стр. 166–169 объясняет, почему `nameof(value)` дал бы бесполезное имя, и больше не обещает стек вызова.
Пример полиморфизма прогнан отдельным файлом: `Синяя ручка: налог 4.55`, `Тетрадь 48 листов: налог 17.80`, `это ручка: Синяя ручка` — построчно как в тексте; `Notebook.Tax() => Price * 0.20m` на месте.
Осталось (ниже порогов не опускает): три объявления `Product` и два `Inventory` без оговорки «в новом файле класс другой» (`structure` 4); блок сообщения разбит на две строки без пометки о переносе, в консоли это одна строка (`code` 4).
`facts` 5: упрощение «интерфейс… без полей и конструкторов» (стр. 226) для 3 курса принимаю, остальные утверждения сверены с прогоном.
Ворота: `check_materials.py .` → 0, 10 предупреждений, 2 по файлу (заголовки повторяют план).
Вердикт «да»: `topic` 5, `facts` 5, `mechanics` 5, `structure` 4, `code` 4, `sources` 4 — все не ниже порогов.
