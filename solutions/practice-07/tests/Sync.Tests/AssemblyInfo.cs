using Xunit;

// Замеры времени и общий счётчик не терпят соседей: тесты идут по очереди,
// иначе четыре копии демонстрации делят ядра и сравнение становится случайным.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
