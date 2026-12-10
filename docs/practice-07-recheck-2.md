---
object: course/chapter-03/practice-07.md
verdict: нет
rubric: material-practice@1
object_sha: sha256:197ed2aecf334d9001ddbb7fe966ed5c88aad25839534dd46c564f87ee17b5cf
reviewed_at: 2026-12-10
reviewer: methodist-agent
model: deepseek (dsh)
rework: 2
return_to: 3-p7
scores:
  outcomes: 5
  walkthrough: 4
  variants: 5
  reference: 4
  criteria: 5
  environment: 4
---

# Перепроверка course/chapter-03/practice-07.md

Прошлый отчёт `docs/practice-07-recheck-2.md`: вердикт «да», но с шестью открытыми пунктами.
Закрыто: `rm tests/Sync.Tests/UnitTest1.cs` (стр. 56) — восемь тестов теперь достижимы; фраза «остальные четыре» заменена счётом «вместе с тестом шага 4 их восемь», итог сходится (7 методов, 8 случаев).
Не закрыто, `walkthrough` 4: шаг 5 по-прежнему проверяется тестом `Interlocked_counter_counts_all_increments` из шага 6 (стр. 321–322), своей команды у шага нет.
Не закрыто, `reference` 4: «уберите `lock` и убедитесь, что тест стабильно краснеет» (стр. 269–271) — копия эталона без `lock` в `TryWithdraw` осталась зелёной в 9 прогонах из 10, то есть обещание ложное, а совет уводит студента к выводу «замок не нужен».
Не закрыто: `TransferTo` не отвергает неположительную сумму (так же и в эталоне), а критерий на 20 баллов требует «отказ при нехватке средств и при неположительной сумме»; снимки не по шагам.
Ворота: `check_materials.py .` → 0, 10 предупреждений, к этому файлу ни одного.
Вердикт «нет»: `walkthrough` 4 и `reference` 4 при порогах 5.
