using CashDesk;
using Xunit;

namespace Sync.Tests;

public class AccountTests
{
    [Fact]
    public void Five_withdrawals_empty_the_balance()
    {
        var account = new Account(1000m);

        for (int i = 0; i < 5; i++)
        {
            Assert.True(account.TryWithdraw($"касса {i}", 200m));
        }

        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Withdrawal_above_balance_is_refused()
    {
        var account = new Account(100m);

        Assert.False(account.TryWithdraw("касса", 200m));
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void Concurrent_withdrawals_never_go_negative()
    {
        var account = new Account(1000m);
        var tasks = new List<Task>();
        for (int i = 0; i < 20; i++)
        {
            tasks.Add(Task.Run(() => account.TryWithdraw("касса", 200m)));
        }

        Task.WaitAll(tasks.ToArray());

        Assert.Equal(0m, account.Balance);
        Assert.Equal(5, account.SuccessCount);
        Assert.Equal(20, account.LogCount);
    }

    [Fact]
    public void Interlocked_counter_counts_all_increments()
    {
        var counter = new Counter();
        var tasks = new List<Task>();
        for (int i = 0; i < 4; i++)
        {
            tasks.Add(Task.Run(() =>
            {
                for (int step = 0; step < 25_000; step++)
                {
                    counter.Increment();
                }
            }));
        }

        Task.WaitAll(tasks.ToArray());

        Assert.Equal(100_000, counter.Value);
    }

    [Fact]
    public void Transfer_moves_money_between_accounts()
    {
        var from = new Account(500m);
        var to = new Account(0m);

        from.TransferTo(to, "перевод", 150m);

        Assert.Equal(350m, from.Balance);
        Assert.Equal(150m, to.Balance);
    }

    [Fact]
    public void Transfer_above_balance_throws()
    {
        var from = new Account(100m);
        var to = new Account(0m);

        Assert.Throws<InvalidOperationException>(
            () => from.TransferTo(to, "перевод", 500m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Non_positive_transfer_is_rejected(decimal amount)
    {
        var from = new Account(500m);
        var to = new Account(0m);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => from.TransferTo(to, "перевод", amount));
        Assert.Equal(500m, from.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Non_positive_amount_is_refused(decimal amount)
    {
        var account = new Account(100m);

        Assert.False(account.TryWithdraw("касса", amount));
        Assert.Equal(100m, account.Balance);
    }
}
