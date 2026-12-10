using Xunit;

// Замеры времени не терпят соседей: тесты идут по очереди, чтобы
// параллельный запуск не портил сравнение длительностей.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
