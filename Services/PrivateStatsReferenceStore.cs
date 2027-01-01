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

    // Exact disjoint stock scopes. The data source, not this catalog, determines period/status.
    private static readonly Dictionary<int, (string Measure, string Unit)> Measures = new()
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
        var codes = new HashSet<string>(StringComparer.Ordinal);
        var tables = new HashSet<int>();
        if (!p.Localities.All(l => l is not null && Digits(l.Code, 5) && Text(l.Label, 100) && codes.Add(l.Code))) return false;
        foreach (var t in p.Series)
        {
            if (t is null || !tables.Add(t.TableNo) || !Measures.TryGetValue(t.TableNo, out var m) ||
                t.Measure != m.Measure || t.Scope != m.Measure || t.Unit != m.Unit ||
                t.Cells is null || t.Cells.Length != p.Localities.Length ||
                !Digits(t.Period, 4) || !int.TryParse(t.Period, out var year) || year is < 2024 or > 2026 ||
                t.Status is not ("as_published" or "preliminary" or "official" or "revised") ||
                (t.ReferenceDate is { } date && date.Year != year)) return false;
            if (!t.Cells.All(c => c is not null && c.PdfPageOneBased is >= 1 and <= 5000 && c.PrintedPage is >= 1 and <= 5000 &&
                (c.Presence == "observed" ? c.Value is >= 0 : c.Presence == "not_reported" && c.Value is null))) return false;
        }
        // Subset checks apply only when both series exist with the same actual period/status/reference scope.
        return Subset(p.Series, 80, 77) && Subset(p.Series, 118, 116);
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
