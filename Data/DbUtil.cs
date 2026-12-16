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
            return (true, EnforcePoolLimits(raw));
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
    /// Đảm bảo bảng và chỉ mục tồn tại (xử lý an toàn ngay cả khi tệp SQLite hoặc Postgres cũ đã có mặt trước đó).
    /// </summary>
    /// <param name="db">Ngữ cảnh DB hiện tại.</param>
    public static async Task EnsureDatabaseReadyAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        // Nếu đang dùng SQLite, thực thi lệnh bổ sung phòng hờ trường hợp DB cũ thiếu bảng/cột
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
            await db.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;");

            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""EconomicProducts"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_EconomicProducts"" PRIMARY KEY AUTOINCREMENT,
                    ""Code"" TEXT NOT NULL,
                    ""NameVi"" TEXT NOT NULL,
                    ""NameEn"" TEXT NOT NULL,
                    ""HsCode"" TEXT NOT NULL DEFAULT '',
                    ""SectorCode"" TEXT NOT NULL,
                    ""SubIndustryCode"" TEXT NOT NULL,
                    ""EraTag"" TEXT NOT NULL,
                    ""PrimaryRegions"" TEXT NOT NULL,
                    ""ExportHub"" TEXT NOT NULL DEFAULT '',
                    ""ImportHub"" TEXT NOT NULL DEFAULT '',
                    ""MarketSizeUsdBn"" REAL NOT NULL DEFAULT 0,
                    ""GrossMarginPct"" REAL NOT NULL DEFAULT 0,
                    ""Cagr2026To2036Pct"" REAL NOT NULL DEFAULT 0,
                    ""ReplacesProduct"" TEXT NOT NULL DEFAULT '',
                    ""NextGenReplacement"" TEXT NOT NULL DEFAULT '',
                    ""ValueChainSummary"" TEXT NOT NULL DEFAULT '',
                    ""ActionableOpportunityVi"" TEXT NOT NULL,
                    ""InvestmentVerdict"" TEXT NOT NULL,
                    ""EvidenceUrl"" TEXT NOT NULL,
                    ""SummaryVi"" TEXT NOT NULL
                );
            ");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_EconomicProducts_Code\" ON \"EconomicProducts\" (\"Code\");");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_EconomicProducts_SectorCode_SubIndustryCode\" ON \"EconomicProducts\" (\"SectorCode\", \"SubIndustryCode\");");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_EconomicProducts_InvestmentVerdict\" ON \"EconomicProducts\" (\"InvestmentVerdict\");");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_EconomicProducts_EraTag\" ON \"EconomicProducts\" (\"EraTag\");");

            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""MacroWatchAlertRules"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MacroWatchAlertRules"" PRIMARY KEY AUTOINCREMENT,
                    ""RuleCode"" TEXT NOT NULL,
                    ""RuleName"" TEXT NOT NULL,
                    ""AssetOrMetricCode"" TEXT NOT NULL,
                    ""Category"" TEXT NOT NULL,
                    ""Comparator"" TEXT NOT NULL,
                    ""ThresholdValue"" REAL NOT NULL DEFAULT 0,
                    ""Unit"" TEXT NOT NULL DEFAULT '',
                    ""Severity"" TEXT NOT NULL DEFAULT 'Warning',
                    ""IsEnabled"" INTEGER NOT NULL DEFAULT 1,
                    ""LastEvaluatedValue"" REAL NULL,
                    ""LastTriggeredAtUtc"" TEXT NULL,
                    ""Notes"" TEXT NOT NULL DEFAULT '',
                    ""CreatedAtUtc"" TEXT NOT NULL
                );
            ");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MacroWatchAlertRules_RuleCode\" ON \"MacroWatchAlertRules\" (\"RuleCode\");");
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""MacroTriggeredAlerts"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MacroTriggeredAlerts"" PRIMARY KEY AUTOINCREMENT,
                    ""RuleId"" INTEGER NOT NULL,
                    ""RuleCode"" TEXT NOT NULL,
                    ""RuleName"" TEXT NOT NULL,
                    ""AssetOrMetricCode"" TEXT NOT NULL,
                    ""MeasuredValue"" REAL NOT NULL,
                    ""ThresholdValue"" REAL NOT NULL,
                    ""Severity"" TEXT NOT NULL,
                    ""Message"" TEXT NOT NULL,
                    ""TriggeredAtUtc"" TEXT NOT NULL,
                    ""IsAcknowledged"" INTEGER NOT NULL DEFAULT 0
                );
            ");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_MacroTriggeredAlerts_TriggeredAtUtc\" ON \"MacroTriggeredAlerts\" (\"TriggeredAtUtc\");");

            // Guard idempotent khi file SQLite cũ thiếu cột mới (kiểm tra PRAGMA trước khi ALTER để không nuốt lỗi)
            var columnGuards = new (string Table, string Column, string AlterSql)[]
            {
                ("SectorFlowEdges", "SubIndustryCode", "ALTER TABLE \"SectorFlowEdges\" ADD COLUMN \"SubIndustryCode\" TEXT NULL;"),
                ("SubIndustryMetrics", "GlobalTrajectoryScore", "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN \"GlobalTrajectoryScore\" REAL NOT NULL DEFAULT 75;"),
                ("SubIndustryMetrics", "LocalMaturityNote", "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN \"LocalMaturityNote\" TEXT NOT NULL DEFAULT '';"),
                ("SubIndustryMetrics", "SharePct", "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN \"SharePct\" REAL NOT NULL DEFAULT 0;"),
                ("IndustryTransitions", "ModernAnalog", "ALTER TABLE \"IndustryTransitions\" ADD COLUMN \"ModernAnalog\" TEXT NOT NULL DEFAULT '';"),
                ("ScanJobLogs", "Trigger", "ALTER TABLE \"ScanJobLogs\" ADD COLUMN \"Trigger\" TEXT NOT NULL DEFAULT 'Manual';")
            };

            foreach (var (table, column, alterSql) in columnGuards)
            {
                if (!await SqliteColumnExistsAsync(db, table, column))
                {
                    await db.Database.ExecuteSqlRawAsync(alterSql);
                }
            }
        }
        else if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""EconomicProducts"" (
                    ""Id"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""Code"" character varying(48) NOT NULL,
                    ""NameVi"" character varying(180) NOT NULL,
                    ""NameEn"" character varying(180) NOT NULL,
                    ""HsCode"" character varying(32) NOT NULL DEFAULT '',
                    ""SectorCode"" character varying(32) NOT NULL,
                    ""SubIndustryCode"" character varying(48) NOT NULL,
                    ""EraTag"" character varying(64) NOT NULL,
                    ""PrimaryRegions"" character varying(240) NOT NULL,
                    ""ExportHub"" character varying(140) NOT NULL DEFAULT '',
                    ""ImportHub"" character varying(140) NOT NULL DEFAULT '',
                    ""MarketSizeUsdBn"" double precision NOT NULL DEFAULT 0,
                    ""GrossMarginPct"" double precision NOT NULL DEFAULT 0,
                    ""Cagr2026To2036Pct"" double precision NOT NULL DEFAULT 0,
                    ""ReplacesProduct"" character varying(240) NOT NULL DEFAULT '',
                    ""NextGenReplacement"" character varying(240) NOT NULL DEFAULT '',
                    ""ValueChainSummary"" character varying(600) NOT NULL DEFAULT '',
                    ""ActionableOpportunityVi"" character varying(800) NOT NULL,
                    ""InvestmentVerdict"" character varying(48) NOT NULL,
                    ""EvidenceUrl"" character varying(500) NOT NULL,
                    ""SummaryVi"" character varying(800) NOT NULL
                );
            ");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_EconomicProducts_Code\" ON \"EconomicProducts\" (\"Code\");");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_EconomicProducts_SectorCode_SubIndustryCode\" ON \"EconomicProducts\" (\"SectorCode\", \"SubIndustryCode\");");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_EconomicProducts_InvestmentVerdict\" ON \"EconomicProducts\" (\"InvestmentVerdict\");");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_EconomicProducts_EraTag\" ON \"EconomicProducts\" (\"EraTag\");");

            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""MacroWatchAlertRules"" (
                    ""Id"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""RuleCode"" character varying(48) NOT NULL,
                    ""RuleName"" character varying(180) NOT NULL,
                    ""AssetOrMetricCode"" character varying(48) NOT NULL,
                    ""Category"" character varying(32) NOT NULL,
                    ""Comparator"" character varying(12) NOT NULL,
                    ""ThresholdValue"" double precision NOT NULL DEFAULT 0,
                    ""Unit"" character varying(24) NOT NULL DEFAULT '',
                    ""Severity"" character varying(24) NOT NULL DEFAULT 'Warning',
                    ""IsEnabled"" boolean NOT NULL DEFAULT TRUE,
                    ""LastEvaluatedValue"" double precision NULL,
                    ""LastTriggeredAtUtc"" timestamp with time zone NULL,
                    ""Notes"" character varying(400) NOT NULL DEFAULT '',
                    ""CreatedAtUtc"" timestamp with time zone NOT NULL DEFAULT NOW()
                );
            ");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MacroWatchAlertRules_RuleCode\" ON \"MacroWatchAlertRules\" (\"RuleCode\");");
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""MacroTriggeredAlerts"" (
                    ""Id"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    ""RuleId"" integer NOT NULL,
                    ""RuleCode"" character varying(48) NOT NULL,
                    ""RuleName"" character varying(180) NOT NULL,
                    ""AssetOrMetricCode"" character varying(48) NOT NULL,
                    ""MeasuredValue"" double precision NOT NULL,
                    ""ThresholdValue"" double precision NOT NULL,
                    ""Severity"" character varying(24) NOT NULL,
                    ""Message"" character varying(480) NOT NULL,
                    ""TriggeredAtUtc"" timestamp with time zone NOT NULL DEFAULT NOW(),
                    ""IsAcknowledged"" boolean NOT NULL DEFAULT FALSE
                );
            ");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS \"IX_MacroTriggeredAlerts_TriggeredAtUtc\" ON \"MacroTriggeredAlerts\" (\"TriggeredAtUtc\");");

            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"SectorFlowEdges\" ADD COLUMN IF NOT EXISTS \"SubIndustryCode\" character varying(48) NULL;");
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN IF NOT EXISTS \"GlobalTrajectoryScore\" double precision NOT NULL DEFAULT 75;");
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN IF NOT EXISTS \"LocalMaturityNote\" character varying(320) NOT NULL DEFAULT '';");
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"SubIndustryMetrics\" ADD COLUMN IF NOT EXISTS \"SharePct\" double precision NOT NULL DEFAULT 0;");
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"IndustryTransitions\" ADD COLUMN IF NOT EXISTS \"ModernAnalog\" character varying(600) NOT NULL DEFAULT '';");
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"ScanJobLogs\" ADD COLUMN IF NOT EXISTS \"Trigger\" character varying(64) NOT NULL DEFAULT 'Manual';");
        }
    }

    /// <summary>
    /// Kiểm tra xem một cột đã tồn tại trong bảng SQLite hay chưa thông qua PRAGMA table_info.
    /// </summary>
    private static async Task<bool> SqliteColumnExistsAsync(AppDbContext db, string tableName, string columnName)
    {
        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync();
        }
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info(\"{tableName}\");";
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var name = reader["name"]?.ToString();
                if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }

    /// <summary>
    /// Tạo chuỗi mẫu LIKE/ILIKE an toàn sau khi thoát ký tự đại diện %, _ và \.
    /// </summary>
    public static string BuildContainsPattern(string input)
    {
        var escaped = input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        return $"%{escaped}%";
    }

    /// <summary>
    /// Áp đặt giới hạn pool chuẩn Neon PostgreSQL (Maximum Pool Size=5;Minimum Pool Size=0;Connection Idle Lifetime=60;Timeout=15;Keepalive=30).
    /// </summary>
    private static string EnforcePoolLimits(string connStr)
    {
        var csb = new Npgsql.NpgsqlConnectionStringBuilder(connStr);
        ApplyPoolDefaults(csb);
        return csb.ConnectionString;
    }

    private static void ApplyPoolDefaults(Npgsql.NpgsqlConnectionStringBuilder csb)
    {
        csb.Pooling = true;
        csb.MaxPoolSize = 5;
        csb.MinPoolSize = 0;
        csb.ConnectionIdleLifetime = 60;
        csb.Timeout = 15;
        csb.KeepAlive = 30;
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

        var csb = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = port,
            Database = database,
            Username = username,
            Password = password
        };
        ApplyPoolDefaults(csb);

        if (uriText.Contains("sslmode=require", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Contains("neon.tech", StringComparison.OrdinalIgnoreCase))
        {
            csb.SslMode = Npgsql.SslMode.Require;
        }
        return csb.ConnectionString;
    }
}
