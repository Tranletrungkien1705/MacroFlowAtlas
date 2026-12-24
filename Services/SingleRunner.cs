using MacroFlowAtlas.Data;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>Khi deploy cuốn chiếu có hai tiến trình cùng chạy: chỉ một tiến trình được làm việc định kỳ.</summary>
public static class SingleRunner
{
    /// <summary>Trả false khi tiến trình khác đang làm hoặc vừa làm xong.</summary>
    public static async Task<bool> TryRunAsync(
        IServiceScopeFactory scopeFactory,
        long lockKey,
        Func<AppDbContext, Task<bool>> justDone,
        Func<Task> work,
        CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!db.Database.IsNpgsql())
        {
            await work();
            return true;
        }

        await db.Database.OpenConnectionAsync(ct);
        try
        {
            if (!await ScalarAsync(db, $"SELECT pg_try_advisory_lock({lockKey})", ct)) return false;
            try
            {
                if (await justDone(db)) return false;
                await work();
                return true;
            }
            finally
            {
                await ScalarAsync(db, $"SELECT pg_advisory_unlock({lockKey})", CancellationToken.None);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task<bool> ScalarAsync(AppDbContext db, string sql, CancellationToken ct)
    {
        await using var cmd = db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText = sql;
        return await cmd.ExecuteScalarAsync(ct) is true;
    }
}
