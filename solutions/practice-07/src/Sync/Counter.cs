namespace CashDesk;

/// <summary>Счётчик операций: атомарное увеличение без замка.</summary>
public class Counter
{
    private int _value;

    public int Value => Volatile.Read(ref _value);

    public void Increment() => Interlocked.Increment(ref _value);

    /// <summary>Незащищённое увеличение: нужно только для демонстрации гонки.</summary>
    public void AddUnsafe(int times)
    {
        for (int i = 0; i < times; i++)
        {
            _value++;
        }
    }
}
