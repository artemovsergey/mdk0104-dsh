namespace CashDesk;

/// <summary>Банковский счёт: проверка и изменение баланса под одним замком.</summary>
public class Account
{
    private readonly object _gate = new();
    private readonly List<string> _log = new();
    private decimal _balance;

    public Account(decimal balance) => _balance = balance;

    public decimal Balance
    {
        get
        {
            lock (_gate)
            {
                return _balance;
            }
        }
    }

    public int LogCount
    {
        get
        {
            lock (_gate)
            {
                return _log.Count;
            }
        }
    }

    public int SuccessCount
    {
        get
        {
            lock (_gate)
            {
                return _log.Count(item => item.Contains("списано"));
            }
        }
    }

    public bool TryWithdraw(string name, decimal amount)
    {
        lock (_gate)
        {
            if (amount <= 0 || _balance < amount)
            {
                _log.Add($"{name}: отказ");
                return false;
            }

            _balance -= amount;
            _log.Add($"{name}: списано {amount:0.00}");
            return true;
        }
    }

    public void TransferTo(Account other, string name, decimal amount)
    {
        lock (_gate)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount),
                    "Сумма перевода должна быть положительной");
            }

            if (_balance < amount)
            {
                throw new InvalidOperationException("Недостаточно средств");
            }

            _balance -= amount;
            other.Deposit(name, amount);
        }
    }

    public void Deposit(string name, decimal amount)
    {
        lock (_gate)
        {
            _balance += amount;
            _log.Add($"{name}: внесено {amount:0.00}");
        }
    }
}
