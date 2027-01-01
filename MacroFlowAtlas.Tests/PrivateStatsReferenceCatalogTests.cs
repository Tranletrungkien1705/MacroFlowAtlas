using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using MacroFlowAtlas.Services;
using Xunit;
using System.Reflection;

namespace MacroFlowAtlas.Tests;

// Source-profile and file-shape tests only. All numeric cells and locality names/codes
// are invented. No real source pack, Program startup, DB, external network or auth.
public sealed class PrivateStatsReferenceCatalogTests
{
    private const string Qd19 = "2FD391335947AFFBFB86FA2B9438F0FDCA90694E80887E205266542C3236AEA1";
    private const string NinhBinhPdf = "C1F2AA8E50027621D42D0120FE92B4A1A5E2F71706DD5B27F222566F524993D5";
    private const string HcmcPdf = "08D63E519EE76B60FDC8948AF307B23D81B70D48E869773E87D3F9CE1268DE39";
    private const string NinhBinhId = "ninh-binh-stock-2024-2025";
    private const string HcmcId = "hcmc-current-locality-stock-2024-2025";
    private const string NinhBinhUrl = "https://thongkeninhbinh.nso.gov.vn/nien-giam-thong-ke/4";
    private const string HcmcUrl = "https://thongkehochiminh.nso.gov.vn/uploads/NIEN%20GIAM%20TP%202025_20261016104855_16a485877d7a4c18b4c8d457120e6e12.pdf";

    private static Store.Pack RealMetadata(bool hcmc) => new(
        "atlas-private-source-reference.v1", false, "review-required", hcmc ? HcmcId : NinhBinhId,
        new("Metadata fixture only", hcmc ? HcmcUrl : NinhBinhUrl, hcmc ? HcmcPdf : NinhBinhPdf,
            hcmc ? new DateOnly(2026, 10, 16) : new DateOnly(2026, 11, 4)),
        new(hcmc ? "79" : "37", "QD19/2025/QD-TTg", new DateOnly(2025, 7, 1), Qd19, "method-not-verified"), [], []);

    private static Store.Pack SyntheticHcmc()
    {
        var localities = Enumerable.Range(1, 168)
            .Select(i => new Store.Locality("98" + i.ToString("000", CultureInfo.InvariantCulture), "Synthetic locality " + i.ToString(CultureInfo.InvariantCulture))).ToArray();
        Store.Series Series(int tableNo, string measure, string unit, string period, int year, int page) =>
            new(tableNo, measure, measure, period, new DateOnly(year, 12, 31), "preliminary", unit,
                localities.Select((_, i) => new Store.Cell(
                    tableNo == 110 ? i % 5 : i % 5 + (tableNo == 108 ? 2 : 0),
                    "observed", page, page)).ToArray());
        return new("atlas-private-source-reference.v1", true, "synthetic-only", "fx-hcmc-stock",
            new("Synthetic HCMC catalog only", "https://source-example.invalid/hcmc-stock", new string('c', 64), new DateOnly(2026, 11, 1)),
            new("98", "SYNTHETIC_QD19_PLAN", new DateOnly(2025, 7, 1), new string('d', 64), "method-not-verified"),
            localities,
            [
                Series(66, "active_enterprises_with_business_outcomes", "enterprise", "2024", 2024, 230),
                Series(69, "employees_active_enterprises_with_business_outcomes", "person", "2024", 2024, 239),
                Series(103, "active_cooperatives_with_business_outcomes", "cooperative", "2024", 2024, 380),
                Series(104, "employees_active_cooperatives_with_business_outcomes", "person", "2024", 2024, 387),
                Series(106, "nonfarm_individual_business_establishments", "establishment", "2025", 2025, 395),
                Series(108, "employees_nonfarm_individual_business_establishments", "person", "2025", 2025, 403),
                Series(110, "female_employees_nonfarm_individual_business_establishments", "person", "2025", 2025, 411)
            ]);
    }

    private static Store.Pack SyntheticNinhBinhMetadata() => new(
        "atlas-private-source-reference.v1", true, "synthetic-only", "fx-stock",
        new("Synthetic stats only", "https://source-example.invalid/stock", new string('a', 64), new DateOnly(2026, 11, 1)),
        new("99", "SYNTHETIC_QD19_PLAN", new DateOnly(2025, 7, 1), new string('b', 64), "method-not-verified"), [], []);

    [Fact]
    public void ExactSourceIdentity_IsMetadataOnly_RejectsUnknownAndCrossProfile()
    {
        var n = RealMetadata(false);
        var h = RealMetadata(true);
        Assert.Equal<Store.SourceProfile?>(Store.SourceProfile.NinhBinh, Store.ResolveProfile(n));
        Assert.Equal<Store.SourceProfile?>(Store.SourceProfile.Hcmc, Store.ResolveProfile(h));
        Assert.Equal<Store.SourceProfile?>(Store.SourceProfile.NinhBinh, Store.ResolveProfile(SyntheticNinhBinhMetadata()));
        Assert.Equal<Store.SourceProfile?>(Store.SourceProfile.Hcmc, Store.ResolveProfile(SyntheticHcmc()));
        Assert.Equal<Store.SourceProfile?>(Store.SourceProfile.Hcmc, Store.ResolveProfile(h with
        {
            Source = h.Source with { PdfSha256 = HcmcPdf.ToLowerInvariant() },
            Geography = h.Geography with { DirectorySha256 = Qd19.ToLowerInvariant() }
        }));
        Assert.Null(Store.ResolveProfile(h with { Id = NinhBinhId }));
        Assert.Null(Store.ResolveProfile(h with { Id = "different-source" }));
        Assert.Null(Store.ResolveProfile(h with { Geography = h.Geography with { ProvinceCode = "37" } }));
        Assert.Null(Store.ResolveProfile(h with { Source = h.Source with { PdfSha256 = NinhBinhPdf } }));
        Assert.Null(Store.ResolveProfile(h with { Source = h.Source with { Url = NinhBinhUrl } }));
        Assert.Null(Store.ResolveProfile(h with { Source = h.Source with { PublicationDate = new DateOnly(2026, 11, 4) } }));
        Assert.Null(Store.ResolveProfile(h with { Geography = h.Geography with { DirectorySha256 = new string('e', 64) } }));
        Assert.Null(Store.ResolveProfile(h with { Geography = h.Geography with { Edition = "OLD" } }));
        Assert.Null(Store.ResolveProfile(h with { Geography = h.Geography with { ValidFrom = new DateOnly(2025, 6, 30) } }));
        Assert.Null(Store.ResolveProfile(h with { Geography = h.Geography with { RecastStatus = "recast-verified" } }));
        Assert.Null(Store.ResolveProfile(h with { Synthetic = true })); // real identity cannot masquerade as a fixture
        Assert.Null(Store.ResolveProfile(n with { Source = n.Source with { PdfSha256 = HcmcPdf } }));
        Assert.Null(Store.ResolveProfile(SyntheticHcmc() with { Id = "fx-stock" }));
    }

    [Fact]
    public async Task SyntheticHcmc_ExactSevenScopesAndPresence_UsesNoPublishedCells()
    {
        var pack = SyntheticHcmc();
        var loaded = await Load(pack);
        Assert.NotNull(loaded);
        Assert.Equal(168, loaded!.Pack.Localities.Length);
        Assert.Equal(new[] { 66, 69, 103, 104, 106, 108, 110 }, loaded.Pack.Series.Select(t => t.TableNo).ToArray());
        Assert.Equal(1176, loaded.Pack.Series.Sum(t => t.Cells.Length));
        Assert.All(loaded.Pack.Series.SelectMany(t => t.Cells), c => Assert.Equal("observed", c.Presence));
        Assert.Equal<long?>(0L, loaded.Pack.Series.Single(t => t.TableNo == 66).Cells[0].Value);
        Assert.DoesNotContain(loaded.Pack.Series, t => t.TableNo == 72);
        var female = loaded.Pack.Series.Single(t => t.TableNo == 110);
        var parent = loaded.Pack.Series.Single(t => t.TableNo == 108);
        Assert.All(female.Cells.Zip(parent.Cells), pair => Assert.True(pair.First.Value.HasValue && pair.Second.Value.HasValue && pair.First.Value.Value <= pair.Second.Value.Value));
        Assert.Null(await Load(pack, environment: "Production")); // synthetic remains Testing-only
    }

    private static Store.Pack EditSeries(Store.Pack p, int tableNo, Func<Store.Series, Store.Series> edit) =>
        p with { Series = p.Series.Select(t => t.TableNo == tableNo ? edit(t) : t).ToArray() };
    private static Store.Series EditFirstCell(Store.Series s, Func<Store.Cell, Store.Cell> edit) =>
        s with { Cells = s.Cells.Select((c, i) => i == 0 ? edit(c) : c).ToArray() };

    [Fact]
    public async Task SyntheticHcmc_RejectsWrongProfileAnomalyMetadataAndCoverage()
    {
        var p = SyntheticHcmc();
        var invalid = new (string Name, Store.Pack Pack)[]
        {
            ("wrong pack id", p with { Id = "fx-stock" }),
            ("wrong province", p with { Geography = p.Geography with { ProvinceCode = "79" } }),
            ("wrong source hash", p with { Source = p.Source with { PdfSha256 = new string('a', 64) } }),
            ("wrong source URL", p with { Source = p.Source with { Url = "https://source-example.invalid/stock" } }),
            ("wrong publication date", p with { Source = p.Source with { PublicationDate = new DateOnly(2026, 11, 2) } }),
            ("wrong directory hash", p with { Geography = p.Geography with { DirectorySha256 = new string('b', 64) } }),
            ("wrong rights", p with { Rights = "review-required" }),
            ("missing locality", p with { Localities = p.Localities.Take(167).ToArray() }),
            ("duplicate locality code", p with { Localities = p.Localities.Select((l, i) => i == 1 ? l with { Code = p.Localities[0].Code } : l).ToArray() }),
            ("duplicate locality label", p with { Localities = p.Localities.Select((l, i) => i == 1 ? l with { Label = p.Localities[0].Label } : l).ToArray() }),
            ("missing series", p with { Series = p.Series.Take(6).ToArray() }),
            ("duplicate series", EditSeries(p, 69, t => t with { TableNo = 66 }) ),
            ("held source table", EditSeries(p, 66, t => t with { TableNo = 72, Measure = "female_employees_active_enterprises_with_business_outcomes", Scope = "female_employees_active_enterprises_with_business_outcomes", Unit = "person" })),
            ("foreign Ninh Binh table", EditSeries(p, 66, t => t with { TableNo = 74 })),
            ("wrong measure", EditSeries(p, 69, t => t with { Measure = "worker_od" })),
            ("wrong scope", EditSeries(p, 69, t => t with { Scope = "worker_od" })),
            ("wrong unit", EditSeries(p, 66, t => t with { Unit = "person" })),
            ("wrong matching reference year", EditSeries(p, 66, t => t with { Period = "2025", ReferenceDate = new DateOnly(2025, 12, 31) })),
            ("wrong reference date", EditSeries(p, 66, t => t with { ReferenceDate = new DateOnly(2024, 7, 1) })),
            ("wrong publication status", EditSeries(p, 66, t => t with { Status = "official" })),
            ("missing cell", EditSeries(p, 66, t => t with { Cells = t.Cells.Take(167).ToArray() })),
            ("unreported cell", EditSeries(p, 66, t => EditFirstCell(t, c => c with { Presence = "not_reported", Value = null }))),
            ("missing treated as zero", EditSeries(p, 66, t => EditFirstCell(t, c => c with { Presence = "not_reported", Value = 0 }))),
            ("negative number", EditSeries(p, 66, t => EditFirstCell(t, c => c with { Value = -1 }))),
            ("different printed-PDF page", EditSeries(p, 66, t => EditFirstCell(t, c => c with { PrintedPage = 231 }))),
            ("outside source table page", EditSeries(p, 66, t => EditFirstCell(t, c => c with { PrintedPage = 236, PdfPageOneBased = 236 }))),
            ("female greater than parent", EditSeries(p, 110, t => EditFirstCell(t, c => c with { Value = 999 })))
        };
        foreach (var x in invalid)
            Assert.True(await Load(x.Pack) is null, x.Name);
        // A different but otherwise plausible observed number cannot bypass a retained file SHA.
        var changed = EditSeries(p, 66, t => EditFirstCell(t, c => c with { Value = 1 }));
        Assert.Null(await Load(changed, expectedSha: Sha(Serialize(p))));
    }

    [Fact]
    public async Task ReviewRequired_RealSourceMetadataStillDenied_WithInventedCellsAndExactFileHash()
    {
        var fakeData = SyntheticHcmc();
        var h = RealMetadata(true) with { Localities = fakeData.Localities, Series = fakeData.Series };
        Assert.Equal<Store.SourceProfile?>(Store.SourceProfile.Hcmc, Store.ResolveProfile(h));
        Assert.Equal("review-required", h.Rights);
        Assert.Null(await Load(h)); // exact reviewed rights guard, no real data or approved-rights fixture
    }

    private static byte[] Serialize(Store.Pack p) => JsonSerializer.SerializeToUtf8Bytes(p, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    private static string Sha(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    private static async Task<Store.Loaded?> Load(Store.Pack p, string environment = "Testing", string? expectedSha = null)
    {
        var temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        var root = Path.Combine(temp, $"atlas-private-catalog-fx-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var file = Path.Combine(root, "stock.json");
        try
        {
            var bytes = Serialize(p);
            await File.WriteAllBytesAsync(file, bytes);
            var settings = new Store.Settings
            {
                PackId = p.Id, PrivateRoot = root, PackFile = file,
                PackSha256 = expectedSha ?? Sha(bytes), SourceSha256 = p.Source.PdfSha256,
                DirectorySha256 = p.Geography.DirectorySha256
            };
            return await Store.LoadAsync(settings, new FixtureEnvironment { EnvironmentName = environment }, CancellationToken.None);
        }
        finally
        {
            var full = Path.GetFullPath(root);
            if (Path.GetDirectoryName(full) == temp && Path.GetFileName(full).StartsWith("atlas-private-catalog-fx-", StringComparison.Ordinal) &&
                Directory.Exists(full) && (File.GetAttributes(full) & FileAttributes.ReparsePoint) == 0)
            {
                if (File.Exists(file)) File.Delete(file);
                if (!Directory.EnumerateFileSystemEntries(full).Any()) Directory.Delete(full);
            }
        }
    }

    // Keep the app's Store and record types internal. Test-only DTOs represent the wire
    // shape, then invoke the exact native methods from the real application assembly.
    // A missing or changed native type/signature throws; never substitute a validator.
    private static class Store
    {
        internal sealed record Source(string Title, string Url, string PdfSha256, DateOnly PublicationDate);
        internal sealed record Geography(string ProvinceCode, string Edition, DateOnly ValidFrom, string DirectorySha256, string RecastStatus);
        internal sealed record Locality(string Code, string Label);
        internal sealed record Cell(long? Value, string Presence, int PdfPageOneBased, int PrintedPage);
        internal sealed record Series(int TableNo, string Measure, string Scope, string Period, DateOnly? ReferenceDate,
            string Status, string Unit, Cell[] Cells);
        internal sealed record Pack(string Schema, bool Synthetic, string Rights, string Id, Source Source,
            Geography Geography, Locality[] Localities, Series[] Series);
        internal sealed record Loaded(Pack Pack, string Sha256);
        internal enum SourceProfile { NinhBinh, Hcmc }

        internal sealed class Settings
        {
            public string PackId { get; set; } = "";
            public string PrivateRoot { get; set; } = "";
            public string PackFile { get; set; } = "";
            public string PackSha256 { get; set; } = "";
            public string SourceSha256 { get; set; } = "";
            public string DirectorySha256 { get; set; } = "";
        }

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private static readonly Assembly NativeAssembly = typeof(PrivateStatsReferenceCentral).Assembly;
        private static readonly Type NativeStore = NativeAssembly
            .GetType("MacroFlowAtlas.Services.PrivateStatsReferenceStore", throwOnError: true)!;
        private static readonly Type NativeSettings = NativeAssembly
            .GetType("MacroFlowAtlas.Services.PrivateStatsReferenceSettings", throwOnError: true)!;
        private static readonly ConstructorInfo NativeSettingsCtor = NativeSettings.GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null, types: Type.EmptyTypes, modifiers: null)
            ?? throw new InvalidOperationException("Missing native catalog settings constructor");
        private static readonly PropertyInfo[] NativeSettingsProperties =
        [
            RequireSetting(nameof(Settings.PackId)),
            RequireSetting(nameof(Settings.PrivateRoot)),
            RequireSetting(nameof(Settings.PackFile)),
            RequireSetting(nameof(Settings.PackSha256)),
            RequireSetting(nameof(Settings.SourceSha256)),
            RequireSetting(nameof(Settings.DirectorySha256))
        ];
        private static readonly Type NativePack = RequireType(nameof(Pack));
        private static readonly Type NativeLoaded = RequireType(nameof(Loaded));
        private static readonly MethodInfo NativeResolve = RequireMethod(nameof(ResolveProfile),
            typeof(Nullable<>).MakeGenericType(RequireType(nameof(SourceProfile))), NativePack);
        private static readonly MethodInfo NativeLoad = RequireMethod(nameof(LoadAsync),
            typeof(Task<>).MakeGenericType(NativeLoaded), NativeSettings,
            typeof(IWebHostEnvironment), typeof(CancellationToken));
        private static readonly PropertyInfo NativeLoadResult = NativeLoad.ReturnType.GetProperty("Result",
            BindingFlags.Public | BindingFlags.Instance) ?? throw new InvalidOperationException("Missing native load result");

        private static Type RequireType(string name) =>
            NativeStore.GetNestedType(name, BindingFlags.NonPublic) ??
            throw new InvalidOperationException("Missing native catalog type: " + name);

        private static MethodInfo RequireMethod(string name, Type returns, params Type[] parameters)
        {
            var method = NativeStore.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic,
                binder: null, types: parameters, modifiers: null);
            return method is not null && method.ReturnType == returns ? method :
                throw new InvalidOperationException("Missing native catalog signature: " + name);
        }

        private static PropertyInfo RequireSetting(string name)
        {
            var property = NativeSettings.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            return property is not null && property.PropertyType == typeof(string) &&
                property.GetSetMethod()?.IsPublic == true ? property :
                throw new InvalidOperationException("Missing native catalog setting: " + name);
        }

        private static object MakeNativeSettings(Settings s)
        {
            var value = NativeSettingsCtor.Invoke(Array.Empty<object>());
            string[] values = [s.PackId, s.PrivateRoot, s.PackFile, s.PackSha256,
                s.SourceSha256, s.DirectorySha256];
            for (var i = 0; i < values.Length; i++)
                NativeSettingsProperties[i].SetValue(value, values[i]);
            return value;
        }

        internal static SourceProfile? ResolveProfile(Pack p)
        {
            var native = JsonSerializer.Deserialize(JsonSerializer.SerializeToUtf8Bytes(p, Json), NativePack, Json)
                ?? throw new InvalidOperationException("Native fixture pack deserialization returned null");
            var profile = NativeResolve.Invoke(null, new[] { native });
            return profile is null ? null : Enum.Parse<SourceProfile>(profile.ToString()!, ignoreCase: false);
        }

        internal static async Task<Loaded?> LoadAsync(Settings settings,
            IWebHostEnvironment env, CancellationToken ct)
        {
            var task = NativeLoad.Invoke(null, new object[] { MakeNativeSettings(settings), env, ct }) as Task
                ?? throw new InvalidOperationException("Native load did not return Task");
            await task;
            var loaded = NativeLoadResult.GetValue(task);
            if (loaded is null) return null;
            return JsonSerializer.Deserialize<Loaded>(
                JsonSerializer.SerializeToUtf8Bytes(loaded, NativeLoaded, Json), Json)
                ?? throw new InvalidOperationException("Native loaded fixture deserialization returned null");
        }
    }

    private sealed class FixtureEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "MacroFlowAtlas.CatalogFixture";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
