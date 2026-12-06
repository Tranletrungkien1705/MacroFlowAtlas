using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Data;

/// <summary>
/// Tiện ích cấu hình chuỗi kết nối và khởi tạo lược đồ cho Neon PostgreSQL và SQLite.
/// </summary>
public static class DbUtil
{
    /// <summary>
    /// Kiểm tra chuỗi kết nối thô hoặc Npgsql có trỏ tới PostgreSQL hay không.
    /// </summary>
    public static bool IsPostgres(string? rawConnection)
    {
        if (string.IsNullOrWhiteSpace(rawConnection)) return false;
        var raw = rawConnection.Trim();
        return raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
               || raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
               || (raw.Contains("Host=", StringComparison.OrdinalIgnoreCase)
                   && raw.Contains("Database=", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Kiểm tra cấu hình hiện tại có sử dụng PostgreSQL hay không.
    /// </summary>
    public static bool IsPostgres(IConfiguration configuration) => ResolveConnection(configuration).UsePostgres;

    /// <summary>
    /// Xác định chuỗi kết nối ưu tiên từ biến môi trường CONNECTION_STRING, DATABASE_URL hoặc appsettings,
    /// tự động nhận diện PostgreSQL (Neon) hoặc fallback về SQLite cục bộ.
    /// </summary>
    /// <param name="configuration">Cấu hình ứng dụng ASP.NET Core.</param>
    /// <returns>Cặp giá trị (UsePostgres, NormalizedConnectionString).</returns>
    public static (bool UsePostgres, string ConnectionString) ResolveConnection(IConfiguration configuration)
    {
        var raw = Environment.GetEnvironmentVariable("CONNECTION_STRING")
                  ?? Environment.GetEnvironmentVariable("DATABASE_URL")
                  ?? configuration.GetConnectionString("DefaultConnection")
                  ?? "Data Source=macroflow.db";

        raw = raw.Trim();
        if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return (true, ConvertPostgresUriToNpgsql(raw));
        }

        if (IsPostgres(raw))
        {
            return (true, raw);
        }

        return (false, raw);
    }

    /// <summary>
    /// Đăng ký AppDbContext vào bộ DI theo provider PostgreSQL (Neon) hoặc SQLite.
    /// </summary>
    /// <param name="services">Tập hợp dịch vụ DI.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    public static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        var (usePostgres, connStr) = ResolveConnection(configuration);

        services.AddDbContext<AppDbContext>(options =>
        {
            if (usePostgres)
            {
                options.UseNpgsql(connStr, npgsql =>
                {
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
                    npgsql.CommandTimeout(30);
                });
            }
            else
            {
                options.UseSqlite(connStr);
            }
        });
    }

    /// <summary>
    /// Đảm bảo bảng và chỉ mục tồn tại (xử lý an toàn ngay cả khi tệp SQLite cũ đã có mặt trước đó).
    /// </summary>
    /// <param name="db">Ngữ cảnh DB hiện tại.</param>
    public static async Task EnsureDatabaseReadyAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        // Nếu đang dùng SQLite, thực thi lệnh bổ sung phòng hờ trường hợp DB rỗng thiếu bảng
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
            await db.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;");

            // Guard idempotent khi file SQLite cũ thiếu cột mới
            foreach (var alterSql in new[]
            {
                "ALTER TABLE \"SectorFlowEdges\" ADD COLUMN \"SubIndustryCode\" TEXT NULL;",
                "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN \"GlobalTrajectoryScore\" REAL NOT NULL DEFAULT 75;",
                "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN \"LocalMaturityNote\" TEXT NOT NULL DEFAULT '';",
                "ALTER TABLE \"IndustryTransitions\" ADD COLUMN \"ModernAnalog\" TEXT NOT NULL DEFAULT '';",
                "ALTER TABLE \"ScanJobLogs\" ADD COLUMN \"Trigger\" TEXT NOT NULL DEFAULT 'Manual';"
            })
            {
                try
                {
                    await db.Database.ExecuteSqlRawAsync(alterSql);
                }
                catch
                {
                    // Cột hoặc bảng chưa/đã tồn tại
                }
            }
        }
        else if (db.Database.IsNpgsql())
        {
            foreach (var alterSql in new[]
            {
                "ALTER TABLE \"ScanJobLogs\" ADD COLUMN IF NOT EXISTS \"Trigger\" character varying(64) NOT NULL DEFAULT 'Manual';"
            })
            {
                try
                {
                    await db.Database.ExecuteSqlRawAsync(alterSql);
                }
                catch
                {
                    // Bỏ qua an toàn nếu bảng chưa khởi tạo xong
                }
            }
        }
    }

    /// <summary>
    /// Chuyển đổi URI chuẩn postgres://user:pass@host:port/db?sslmode=require thành chuỗi kết nối Npgsql.
    /// </summary>
    private static string ConvertPostgresUriToNpgsql(string uriText)
    {
        var uri = new Uri(uriText);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');
        var port = uri.Port > 0 ? uri.Port : 5432;

        var builder = new System.Text.StringBuilder();
        builder.Append($"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};");
        if (uriText.Contains("sslmode=require", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Contains("neon.tech", StringComparison.OrdinalIgnoreCase))
        {
            builder.Append("SSL Mode=Require;Trust Server Certificate=true;");
        }
        return builder.ToString();
    }
}
