---
object: course/chapter-04/presentation-05.md
verdict: нет
rubric: material-presentation@1
object_sha: sha256:553dc5bbdb07a07a7fb43be75b15b5ec31f1e18983be77db7e53c5606fc08928
reviewed_at: 2026-12-10
reviewer: methodist-agent
model: deepseek (dsh)
rework: 0
return_to: 4-l5
scores:
  fidelity: 3
  thesis: 4
  density: 3
  notes: 3
  visual: 2
---

# Отчёт по course/chapter-04/presentation-05.md

Проверено по рубрике `material-presentation@1`. Ключи `scores` — коды рубрики
(`fidelity`, `thesis`, `density`, `notes`, `visual`); `topic`, `facts`, `slides`,
`structure` рубрика не содержит. Соответствие теме, часам и заголовку плана
проверено отдельно.

## Что проверено

- `plan.yml`, занятие `4-l5`: заголовок «Entity Framework Core. ORM для C#»,
  2 часа, `presentation: course/chapter-04/presentation-05.md` — шапка слайда 1
  («занятие 4-l5 · 2 часа») совпадает.
- Лекция-опора `course/chapter-04/lecture-05.md` прочитана целиком: колода
  покрывает все семь разделов (зачем ORM, модель и `DbContext`, `EnsureCreated`
  против миграций, запросы со страницами, журнал SQL и `COLLATE EF_DECIMAL`,
  минимальный API, четыре дефекта ORM).
- Колода: 13 слайдов, заметки докладчика есть на **всех 13**.
- **Прогон кода слайдов 3 и 8.** Собрал ровно то, что напечатано на слайде 3
  (`ShopContext` без конструктора), и подключил это так, как показано на слайде 8
  (`builder.Services.AddDbContext<ShopContext>(options => options.UseSqlite(…))`),
  на `Microsoft.EntityFrameworkCore.Sqlite 10.0.0`, `net10.0`. Получено:

  ```text
  System.ArgumentException: 'AddDbContext' was called with configuration,
  but the context type 'ShopContext' only declares a parameterless constructor.
  This means that the configuration passed to 'AddDbContext' will never be used.
  If configuration is passed to 'AddDbContext', then 'ShopContext' should declare
  a constructor that accepts a DbContextOptions<ShopContext> and must pass it to
  the base constructor for DbContext.
  ```

  То есть два слайда одной колоды несовместимы: слайд 3 объявляет контекст без
  конструктора, слайд 4 утверждает «контекст принимает `DbContextOptions` в
  конструкторе», слайд 8 регистрирует контекст с настройками.
- Плотность измерена скриптом: слайд 3 — 13 строк кода при норме ≤12, остальное
  в норме.

## Результат ворот

- `python3 scripts/check_materials.py .` — код возврата **0**, предупреждений
  **15**. К этой колоде относится
  `WARNING 4-l5: в презентации нет визуалов: проверьте, где нужна схема`.
- `python3 scripts/check_presentation_layout.py dist/presentations` — **код 2**,
  `ERROR: нет пути dist/presentations`.
- `python3 scripts/check_presentation_visual.py presentations/4-l5` — **код 2**,
  нет HTML-файла; в каталоге только `board.excalidraw` (12 фреймов, 37 текстов,
  **0 стрелок**).
- Обязательный прогон рубрики для презентаций не выполнен ни в одном виде.

## Находки

**blocker — колода не собирается в рабочую программу.** Слайд 3 показывает
`ShopContext` без конструктора с `DbContextOptions`, слайд 8 передаёт настройки в
`AddDbContext`. Проверено прогоном: приложение падает на старте с
`ArgumentException` (текст выше). Рубрика ставит уровень 2 там, где «тезис
обещает то, чего в лекции нет»; здесь хуже — обещание есть в лекции, но
показанный код его не выполняет. В лекции (раздел 2) у контекста есть
`ShopContext(DbContextOptions<ShopContext> options) : base(options) { }`, и
докладчику придётся молча дописать его на ходу.

Замечание методиста вне этой рубрики: причина унаследована от лекции 5 — в
разделе 2 контекст объявлен с параметром, а в разделе 3 пример делает
`new ShopContext()` без аргументов, что с таким конструктором не компилируется
(`CS7036`). Пока лекция не выберет одну форму, колода будет расходиться с ней
в любую сторону; поэтому возврат идёт на занятие, а не на слайды отдельно.

**major — визуального слоя нет.** Ворота предупреждают адресно (`4-l5`): схема
«класс → `DbContext` → таблица» и «цепочка LINQ → SQL» просится рисунком. Доска
`presentations/4-l5/board.excalidraw` — рамки и подписи без стрелок.
`visual` = 2.

**minor — слайд 3 длиннее нормы по коду.** 13 строк при норме ≤12: модель
`Product` и контекст на одном слайде. Если добавить недостающий конструктор,
листинг станет ещё длиннее — модель и контекст стоит развести на два слайда.

**minor — на слайдах 6 и 7 код опирается на необъявленные `db`, `search`,
`page`, `size`.** В лекции (раздел 4) объявления есть. Для фрагмента допустимо,
но нумерация страниц — единственное место колоды, где без этих переменных
смысла нет.

**minor — заметки однотипны.** «Показать…, спросить…, время N минут» на всех 13
слайдах (`notes` = 3).

**minor — нет слайда «План лекции».** В колоде 1 он есть, здесь и в колодах 2–4
нет.

## Оценки

- `fidelity` 3 — верные факты лекции на месте (соглашение об `Id`, `DbSet<T>`,
  `EnsureCreated` против миграций, `Skip`/`Take` после `OrderBy`,
  `COLLATE EF_DECIMAL` для `decimal` в SQLite, N+1, DTO), но центральный листинг
  колоды противоречит и лекции, и собственному слайду 4, и не работает при
  прогоне. Уровень 2 не поставлен: остальные утверждения верны и проверяемы.
- `thesis` 4 — каждый слайд держится одного утверждения (ORM, модель, строка
  подключения, схема, запрос, журнал, API, DTO, дефекты).
- `density` 3 — нарушена норма «код ≤12 строк» на слайде 3.
- `notes` 3 — на всех слайдах, но пересказывают сценарий показа.
- `visual` 2 — ни одной схемы; разделы лекции покрыты полностью.

## Вердикт

`нет` по правилу рубрики: провален `fidelity` — критерий с порогом 5, оценка 3
(листинг слайдов 3 и 8 нерабочий, проверено прогоном); дополнительно провален
`visual` (порог 3, оценка 2). Возврат: `4-l5` — сначала лекция 5 должна
зафиксировать одну форму `ShopContext` (с конструктором `DbContextOptions`),
после чего колода повторяет её на слайдах 3, 4 и 8, и получает схему.
