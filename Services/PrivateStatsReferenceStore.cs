using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;

namespace MacroFlowAtlas.Services;

// A single manually reviewed, externally mounted stock pack. No path from HTTP,
// no refresh, DB, forecast, export, or Copilot integration.
internal sealed class PrivateStatsReferenceStore
{
    internal const int MaxBytes = 1_048_576;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        MaxDepth = 16
    };

    internal sealed record Source(string Title, string Url, string PdfSha256, DateOnly PublicationDate);
    internal sealed record Geography(string ProvinceCode, string Edition, DateOnly ValidFrom, string DirectorySha256, string RecastStatus);
    internal sealed record Locality(string Code, string Label);
    internal sealed record Cell(long? Value, string Presence, int PdfPageOneBased, int PrintedPage);
    internal sealed record Series(int TableNo, string Measure, string Scope, string Period, DateOnly? ReferenceDate,
        string Status, string Unit, Cell[] Cells);
    internal sealed record Pack(string Schema, bool Synthetic, string Rights, string Id, Source Source,
        Geography Geography, Locality[] Localities, Series[] Series);
    internal sealed record Loaded(Pack Pack, string Sha256);

    // Keep the Ninh Binh reviewed stock scopes and their existing period/status rules.
    private static readonly Dictionary<int, (string Measure, string Unit)> NinhBinhMeasures = new()
    {
        [50] = ("participants_unemployment_insurance", "person"),
        [74] = ("active_enterprises_with_business_outcomes", "enterprise"),
        [77] = ("employees_active_enterprises_with_business_outcomes", "person"),
        [80] = ("female_employees_active_enterprises_with_business_outcomes", "person"),
        [111] = ("active_cooperatives_with_business_outcomes", "cooperative"),
        [112] = ("employees_active_cooperatives_with_business_outcomes", "person"),
        [114] = ("nonfarm_individual_business_establishments", "establishment"),
        [116] = ("employees_nonfarm_individual_business_establishments", "person"),
        [118] = ("female_employees_nonfarm_individual_business_establishments", "person")
    };

    // Only metadata and schema rules are compiled. No published numeric cells, totals or locality rows.
    // A source-specific table number is not globally meaningful across yearbooks.
    internal enum SourceProfile { NinhBinh, Hcmc }

    private const string Qd19DirectorySha = "2FD391335947AFFBFB86FA2B9438F0FDCA90694E80887E205266542C3236AEA1";
    private const string NinhBinhSourceSha = "C1F2AA8E50027621D42D0120FE92B4A1A5E2F71706DD5B27F222566F524993D5";
    private const string HcmcSourceSha = "08D63E519EE76B60FDC8948AF307B23D81B70D48E869773E87D3F9CE1268DE39";
    private const string NinhBinhSourceUrl = "https://thongkeninhbinh.nso.gov.vn/nien-giam-thong-ke/4";
    private const string HcmcSourceUrl = "https://thongkehochiminh.nso.gov.vn/uploads/NIEN%20GIAM%20TP%202025_20261016104855_16a485877d7a4c18b4c8d457120e6e12.pdf";
    private static readonly Dictionary<int, (string Measure, string Unit, string Period, DateOnly ReferenceDate, int FirstPage, int LastPage)> HcmcMeasures = new()
    {
        [66] = ("active_enterprises_with_business_outcomes", "enterprise", "2024", new DateOnly(2024, 12, 31), 230, 235),
        [69] = ("employees_active_enterprises_with_business_outcomes", "person", "2024", new DateOnly(2024, 12, 31), 239, 244),
        // Table 72 has an unresolved source-total discrepancy; intentionally no entry.
        [103] = ("active_cooperatives_with_business_outcomes", "cooperative", "2024", new DateOnly(2024, 12, 31), 380, 386),
        [104] = ("employees_active_cooperatives_with_business_outcomes", "person", "2024", new DateOnly(2024, 12, 31), 387, 393),
        [106] = ("nonfarm_individual_business_establishments", "establishment", "2025", new DateOnly(2025, 12, 31), 395, 401),
        [108] = ("employees_nonfarm_individual_business_establishments", "person", "2025", new DateOnly(2025, 12, 31), 403, 409),
        [110] = ("female_employees_nonfarm_individual_business_establishments", "person", "2025", new DateOnly(2025, 12, 31), 411, 417)
    };

    // This resolves metadata only, not authority or rights. Validate() checks the
    // exact configured file/source/directory hashes and the real/synthetic rights gate first.
    internal static SourceProfile? ResolveProfile(Pack p)
    {
        if (p.Source is null || p.Geography is null) return null;
        var g = p.Geography;
        var source = p.Source;
        if (g.ValidFrom != new DateOnly(2025, 7, 1) || g.RecastStatus != "method-not-verified")
            return null;
        if (p.Synthetic)
        {
            if (g.Edition != "SYNTHETIC_QD19_PLAN" || source.PublicationDate != new DateOnly(2026, 11, 1))
                return null;
            if (p.Id == "fx-stock" && g.ProvinceCode == "99" && source.Url == "https://source-example.invalid/stock" &&
                HashEquals(source.PdfSha256, new string('a', 64)) && HashEquals(g.DirectorySha256, new string('b', 64)))
                return SourceProfile.NinhBinh;
            if (p.Id == "fx-hcmc-stock" && g.ProvinceCode == "98" && source.Url == "https://source-example.invalid/hcmc-stock" &&
                HashEquals(source.PdfSha256, new string('c', 64)) && HashEquals(g.DirectorySha256, new string('d', 64)))
                return SourceProfile.Hcmc;
            return null;
        }
        if (g.Edition != "QD19/2025/QD-TTg" || !HashEquals(g.DirectorySha256, Qd19DirectorySha))
            return null;
        if (p.Id == "ninh-binh-stock-2024-2025" && g.ProvinceCode == "37" &&
            source.Url == NinhBinhSourceUrl && HashEquals(source.PdfSha256, NinhBinhSourceSha) &&
            source.PublicationDate == new DateOnly(2026, 11, 4))
            return SourceProfile.NinhBinh;
        if (p.Id == "hcmc-current-locality-stock-2024-2025" && g.ProvinceCode == "79" &&
            source.Url == HcmcSourceUrl && HashEquals(source.PdfSha256, HcmcSourceSha) &&
            source.PublicationDate == new DateOnly(2026, 10, 16))
            return SourceProfile.Hcmc;
        return null; // no cross-source fallback or union of table numbers
    }

    private static bool HashEquals(string? actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);

    private static bool MatchesProfileSeries(SourceProfile profile, Series t)
    {
        if (profile == SourceProfile.NinhBinh)
            return NinhBinhMeasures.TryGetValue(t.TableNo, out var n) &&
                t.Measure == n.Measure && t.Scope == n.Measure && t.Unit == n.Unit;
        if (profile != SourceProfile.Hcmc || !HcmcMeasures.TryGetValue(t.TableNo, out var h))
            return false;
        return t.Measure == h.Measure && t.Scope == h.Measure && t.Unit == h.Unit &&
            t.Period == h.Period && t.ReferenceDate == h.ReferenceDate && t.Status == "preliminary" &&
            t.Cells.All(c => c.Presence == "observed" && c.Value is >= 0 &&
                c.PdfPageOneBased == c.PrintedPage && c.PrintedPage >= h.FirstPage && c.PrintedPage <= h.LastPage);
    }

    internal static async Task<Loaded?> LoadAsync(PrivateStatsReferenceSettings settings, IWebHostEnvironment env, CancellationToken ct)
    {
        try
        {
            if (!IsSafeFile(settings.PrivateRoot, settings.PackFile, env)) return null;
            await using var stream = new FileStream(settings.PackFile, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 16384, options: FileOptions.Asynchronous | FileOptions.SequentialScan);
            if (stream.Length <= 0 || stream.Length > MaxBytes) return null;
            var bytes = new byte[(int)stream.Length];
            await stream.ReadExactlyAsync(bytes, ct);
            var extra = new byte[1];
            if (await stream.ReadAsync(extra, ct) != 0 || !IsSafeFile(settings.PrivateRoot, settings.PackFile, env)) return null;
            var sha = Convert.ToHexString(SHA256.HashData(bytes));
            if (!string.Equals(sha, settings.PackSha256, StringComparison.OrdinalIgnoreCase)) return null;
            using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 });
            if (!StrictJson(doc.RootElement) || !ExactPackShape(doc.RootElement)) return null;
            var pack = doc.RootElement.Deserialize<Pack>(JsonOptions);
            return pack is not null && Validate(pack, settings, env) ? new(pack, sha) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or
            ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return null; // No file names, raw pack, or exception bodies in logs or results.
        }
    }

    internal static bool StrictJson(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            return value.EnumerateObject().All(p => keys.Add(p.Name) && StrictJson(p.Value));
        }
        return value.ValueKind != JsonValueKind.Array || value.EnumerateArray().All(StrictJson);
    }

    private static bool HasFields(JsonElement obj, params string[] names) =>
        obj.ValueKind == JsonValueKind.Object &&
        obj.EnumerateObject().Select(x => x.Name).ToHashSet(StringComparer.Ordinal).SetEquals(names);

    private static bool ExactPackShape(JsonElement p)
    {
        if (!HasFields(p, "schema", "synthetic", "rights", "id", "source", "geography", "localities", "series")) return false;
        if (!HasFields(p.GetProperty("source"), "title", "url", "pdfSha256", "publicationDate") ||
            !HasFields(p.GetProperty("geography"), "provinceCode", "edition", "validFrom", "directorySha256", "recastStatus")) return false;
        var l = p.GetProperty("localities"); var t = p.GetProperty("series");
        return l.ValueKind == JsonValueKind.Array && t.ValueKind == JsonValueKind.Array &&
            l.EnumerateArray().All(x => HasFields(x, "code", "label")) &&
            t.EnumerateArray().All(x => HasFields(x, "tableNo", "measure", "scope", "period", "referenceDate", "status", "unit", "cells") &&
                x.GetProperty("cells").ValueKind == JsonValueKind.Array &&
                x.GetProperty("cells").EnumerateArray().All(c => HasFields(c, "value", "presence", "pdfPageOneBased", "printedPage")));
    }

    private static bool Validate(Pack p, PrivateStatsReferenceSettings s, IWebHostEnvironment env)
    {
        if (p.Schema != "atlas-private-source-reference.v1" || p.Id != s.PackId ||
            p.Source is null || p.Geography is null || p.Localities is null || p.Series is null) return false;
        if (p.Synthetic ? !env.IsEnvironment("Testing") || p.Rights != "synthetic-only" : p.Rights != "approved-private-reference") return false;
        if (!Text(p.Source.Title, 200) || !HttpsPublicUrl(p.Source.Url) ||
            !IsHash(p.Source.PdfSha256) || !string.Equals(p.Source.PdfSha256, s.SourceSha256, StringComparison.OrdinalIgnoreCase) ||
            p.Source.PublicationDate.Year < 2025 || p.Source.PublicationDate > DateOnly.FromDateTime(DateTime.UtcNow)) return false;
        var g = p.Geography;
        if (!Digits(g.ProvinceCode, 2) || !IsHash(g.DirectorySha256) ||
            !string.Equals(g.DirectorySha256, s.DirectorySha256, StringComparison.OrdinalIgnoreCase) ||
            g.Edition != (p.Synthetic ? "SYNTHETIC_QD19_PLAN" : "QD19/2025/QD-TTg") ||
            g.ValidFrom != new DateOnly(2025, 7, 1) || g.RecastStatus != "method-not-verified") return false;
        if (p.Localities.Length is < 1 or > 350 || p.Series.Length is < 1 or > 9) return false;
        var profile = ResolveProfile(p);
        if (profile is null) return false;
        // The HCMC review projection is complete for exactly seven accepted scopes.
        // File hash ties the actual data to its independently reviewed projection.
        if (profile == SourceProfile.Hcmc && (p.Localities.Length != 168 || p.Series.Length != HcmcMeasures.Count))
            return false;
        var codes = new HashSet<string>(StringComparer.Ordinal);
        var tables = new HashSet<int>();
        if (!p.Localities.All(l => l is not null && Digits(l.Code, 5) && Text(l.Label, 100) && codes.Add(l.Code))) return false;
        if (profile == SourceProfile.Hcmc && p.Localities.Select(l => l.Label).Distinct(StringComparer.Ordinal).Count() != p.Localities.Length)
            return false;
        foreach (var t in p.Series)
        {
            if (t is null || !tables.Add(t.TableNo) ||
                t.Cells is null || t.Cells.Length != p.Localities.Length ||
                !Digits(t.Period, 4) || !int.TryParse(t.Period, out var year) || year is < 2024 or > 2026 ||
                t.Status is not ("as_published" or "preliminary" or "official" or "revised") ||
                (t.ReferenceDate is { } date && date.Year != year)) return false;
            if (!t.Cells.All(c => c is not null && c.PdfPageOneBased is >= 1 and <= 5000 && c.PrintedPage is >= 1 and <= 5000 &&
                (c.Presence == "observed" ? c.Value is >= 0 : c.Presence == "not_reported" && c.Value is null))) return false;
            if (!MatchesProfileSeries(profile.Value, t)) return false;
        }
        // Subset checks apply only within the selected source and matching period/status/reference scope.
        return profile == SourceProfile.Hcmc
            ? Subset(p.Series, 110, 108)
            : Subset(p.Series, 80, 77) && Subset(p.Series, 118, 116);
    }

    private static bool Subset(Series[] all, int female, int total)
    {
        var a = all.FirstOrDefault(s => s.TableNo == female);
        var b = all.FirstOrDefault(s => s.TableNo == total);
        if (a is null || b is null || a.Period != b.Period || a.ReferenceDate != b.ReferenceDate || a.Status != b.Status)
            return true;
        return a.Cells.Zip(b.Cells).All(pair => !pair.First.Value.HasValue || !pair.Second.Value.HasValue ||
            pair.First.Value.Value <= pair.Second.Value.Value);
    }

    internal static bool HttpsPublicUrl(string? raw) =>
        Uri.TryCreate(raw, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.HostNameType == UriHostNameType.Dns && string.IsNullOrEmpty(uri.UserInfo) &&
        string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);
    internal static bool IsHash(string? v) => v is { Length: 64 } && v.All(Uri.IsHexDigit);
    internal static bool Digits(string? s, int length) => s?.Length == length && s.All(c => c is >= '0' and <= '9');
    internal static bool Slug(string? v) => v is { Length: > 0 and <= 80 } && Regex.IsMatch(v, @"\A[a-z0-9][a-z0-9-]*\z", RegexOptions.CultureInvariant);
    private static bool Text(string? value, int max) => value is { Length: > 0 } && value.Length <= max &&
        value == value.Trim() && !value.Any(c => char.IsControl(c) || c is '<' or '>');

    private static bool IsSafeFile(string root, string file, IWebHostEnvironment env)
    {
        if (!Path.IsPathFullyQualified(root) || !Path.IsPathFullyQualified(file) || root.StartsWith(@"\\") || file.StartsWith(@"\\"))
            return false;
        if (OperatingSystem.IsWindows() && (UnsafeWindowsPath(root) || UnsafeWindowsPath(file))) return false;
        root = Path.TrimEndingDirectorySeparator(root);
        if (Path.GetFullPath(root) != root || Path.GetFullPath(file) != file ||
            Path.GetPathRoot(root) == root || !IsInside(file, root) || !Directory.Exists(root) ||
            !File.Exists(file) || !string.Equals(Path.GetExtension(file), ".json", StringComparison.Ordinal)) return false;
        var protectedRoots = new[] { env.ContentRootPath, env.WebRootPath, AppContext.BaseDirectory };
        foreach (var blocked in protectedRoots.Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            var safeBlocked = Path.TrimEndingDirectorySeparator(Path.GetFullPath(blocked!));
            if (SamePath(root, safeBlocked) || IsInside(root, safeBlocked) || IsInside(safeBlocked, root)) return false;
        }
        // All ancestors, including the file itself, must be normal nodes and outside a Git worktree.
        if ((File.GetAttributes(file) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0) return false;
        for (DirectoryInfo? d = new(Path.GetDirectoryName(file)!); d is not null; d = d.Parent)
        {
            if ((d.Attributes & FileAttributes.ReparsePoint) != 0 || File.Exists(Path.Combine(d.FullName, ".git")) ||
                Directory.Exists(Path.Combine(d.FullName, ".git"))) return false;
        }
        return true;
    }

    private static bool UnsafeWindowsPath(string path) => path[Path.GetPathRoot(path)!.Length..]
        .Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries)
        .Any(s => s.Contains(':') || s.EndsWith('.') || s.EndsWith(' '));

    private static bool SamePath(string a, string b) => string.Equals(a, b,
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    private static bool IsInside(string child, string parent) => child.StartsWith(parent.EndsWith(Path.DirectorySeparatorChar)
        ? parent : parent + Path.DirectorySeparatorChar,
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
