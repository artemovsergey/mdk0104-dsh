using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DbConfig;

public static class ShopOptions
{
    public static DbContextOptions<ShopContext> ForFile(
        string path, Action<string>? journal = null)
    {
        DbContextOptionsBuilder<ShopContext> builder = new();
        builder.UseSqlite($"Data Source={path}");
        if (journal is not null)
        {
            builder.LogTo(
                journal,
                new[] { RelationalEventId.CommandExecuted },
                LogLevel.Information);
        }

        return builder.Options;
    }
}
