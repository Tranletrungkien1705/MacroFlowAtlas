using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Dịch vụ quản lý luồng dòng chảy vĩ mô, chỉ số ngành và sự kiện lịch sử từ Cổ đại đến 2036.
/// </summary>
public class MacroFlowService : IMacroFlowService
{
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo MacroFlowService.</summary>
    public MacroFlowService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<List<SectorFlowEdge>> GetFlowsAsync(
        int year,
        string? sectorCode,
        int? level = null,
        string? parentCode = null,
        string? subIndustryCode = null,
        CancellationToken ct = default)
    {
        IQueryable<SectorFlowEdge> baseQuery = _db.SectorFlowEdges.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(sectorCode) &&
            !sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sec = sectorCode.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(x => x.SectorCode == sec);
        }

        var availableYears = await baseQuery
            .Select(x => x.Year)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);

        if (availableYears.Count == 0)
        {
            return new List<SectorFlowEdge>();
        }

        bool isForecastProjection = year >= 2027;
        int targetYear;
        if (isForecastProjection)
        {
            // Neo vào mốc 2026 giàu dữ liệu nhất để chiếu cấu trúc động 2027..2036 (không dùng bản sao nhân đồng đều 1.52x)
            targetYear = availableYears.Contains(2026)
                ? 2026
                : availableYears.Where(y => y <= 2026).OrderByDescending(y => y).FirstOrDefault(availableYears.First());
        }
        else
        {
            targetYear = availableYears.Contains(year)
                ? year
                : availableYears.OrderBy(y => Math.Abs((long)y - year)).First();
        }

        var query = baseQuery.Where(x => x.Year == targetYear);

        List<SectorFlowEdge> edges;
        if (!string.IsNullOrWhiteSpace(subIndustryCode) &&
            !subIndustryCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sub = subIndustryCode.Trim().ToUpperInvariant();
            var subMatches = await query
                .Where(x => x.SubIndustryCode == sub)
                .OrderByDescending(x => x.VolumeBillionUsd)
                .ThenByDescending(x => x.FlowIntensity)
                .ToListAsync(ct);

            if (subMatches.Count > 0)
            {
                edges = subMatches;
            }
            else
            {
                // Nếu chưa có cạnh gắn subIndustryCode riêng, fallback về nhóm ngành cha của sub-industry đó
                var subInfo = await _db.SubIndustries.AsNoTracking().FirstOrDefaultAsync(x => x.Code == sub, ct);
                if (subInfo != null)
                {
                    query = _db.SectorFlowEdges.AsNoTracking()
                        .Where(x => x.Year == targetYear && x.SectorCode == subInfo.SectorCode);
                }

                edges = await query
                    .OrderByDescending(x => x.VolumeBillionUsd)
                    .ThenByDescending(x => x.FlowIntensity)
                    .ToListAsync(ct);
            }
        }
        else
        {
            edges = await query
                .OrderByDescending(x => x.VolumeBillionUsd)
                .ThenByDescending(x => x.FlowIntensity)
                .ToListAsync(ct);
        }

        var nodes = (level.HasValue || !string.IsNullOrWhiteSpace(parentCode) || isForecastProjection)
            ? await _db.GeoNodes.AsNoTracking().ToListAsync(ct)
            : new List<GeoNode>();
        var nodeMap = nodes.ToDictionary(n => n.Code, StringComparer.OrdinalIgnoreCase);

        if (isForecastProjection)
        {
            // Giữ lại các cạnh tùy chỉnh người dùng vừa thêm riêng cho đúng năm dự báo (nếu chưa có trong tập 2026)
            var baseKeys = edges
                .Select(e => $"{e.SectorCode}|{e.SourceGeoCode}|{e.TargetGeoCode}")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (availableYears.Contains(year))
            {
                var customForYear = await baseQuery
                    .Where(x => x.Year == year)
                    .ToListAsync(ct);
                foreach (var ce in customForYear)
                {
                    var key = $"{ce.SectorCode}|{ce.SourceGeoCode}|{ce.TargetGeoCode}";
                    if (!baseKeys.Contains(key))
                    {
                        edges.Add(ce);
                        baseKeys.Add(key);
                    }
                }
            }

            edges = ApplyForecastStructuralProjection(edges, year, sectorCode, subIndustryCode, nodeMap);
        }
        else
        {
            foreach (var edge in edges)
            {
                edge.Baseline2026VolumeUsdBn = Math.Round(edge.VolumeBillionUsd, 2);
                edge.VolumeChangePctVs2026 = 0;
                edge.ShiftStatus = "STABLE";
                edge.ShiftStatusLabelVi = year == 2026 ? "Mốc cơ sở 2026" : $"Lịch sử {edge.Year}";
                edge.ServiceImpactNote = BuildBaselineServiceImpactNote(edge);
            }
        }

        if (level.HasValue || !string.IsNullOrWhiteSpace(parentCode))
        {
            bool hasParent = !string.IsNullOrWhiteSpace(parentCode);
            var prefix = hasParent ? parentCode!.Trim().ToUpperInvariant() : string.Empty;

            var filtered = edges.Where(edge =>
            {
                nodeMap.TryGetValue(edge.SourceGeoCode, out var src);
                nodeMap.TryGetValue(edge.TargetGeoCode, out var tgt);
                int srcLvl = src?.Level ?? 1;
                int tgtLvl = tgt?.Level ?? 1;

                if (!hasParent)
                {
                    if (level == 1)
                    {
                        // Ở góc nhìn Toàn cầu (level = 1, không có parentCode): giữ hành lang quốc tế/khu vực, tránh nhiễu bởi các cạnh nội tỉnh
                        return srcLvl <= 1 && tgtLvl <= 1;
                    }

                    int targetLvl = level!.Value;
                    return Math.Max(srcLvl, tgtLvl) >= Math.Max(0, targetLvl - 1)
                           && Math.Min(srcLvl, tgtLvl) <= targetLvl + 1;
                }

                bool matchParent =
                    IsGeoInSubtree(edge.SourceGeoCode, src, prefix) ||
                    IsGeoInSubtree(edge.TargetGeoCode, tgt, prefix);
                if (!matchParent) return false;

                if (level.HasValue)
                {
                    int targetLevel = level.Value;
                    if (targetLevel == 2)
                    {
                        // Cấp tỉnh (Level 2): giữ cả FDI ngoại -> tỉnh (1->2), liên tỉnh (2->2) và xuất/nhập quốc gia (1<->1)
                        return Math.Max(srcLvl, tgtLvl) <= 2;
                    }

                    return Math.Max(srcLvl, tgtLvl) >= Math.Max(0, targetLevel - 1)
                           && Math.Min(srcLvl, tgtLvl) <= targetLevel + 1;
                }

                return true;
            }).ToList();

            if (hasParent && level == 2)
            {
                // Nếu nhà đầu tư nước ngoài đã có luồng tới tỉnh con (VD: US -> VN-HCM), ẩn luồng trùng về tâm quốc gia (US -> VN)
                var investorsWithProvincialTargets = filtered
                    .Where(e => !IsPrefixOrChild(e.SourceGeoCode, prefix) && IsChildOfPrefix(e.TargetGeoCode, prefix))
                    .Select(e => e.SourceGeoCode.ToUpperInvariant())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (investorsWithProvincialTargets.Count > 0)
                {
                    filtered = filtered
                        .Where(e => !(e.TargetGeoCode.Equals(prefix, StringComparison.OrdinalIgnoreCase) &&
                                      investorsWithProvincialTargets.Contains(e.SourceGeoCode.ToUpperInvariant()) &&
                                      !string.Equals(e.ShiftStatus, "EMERGING_2036", StringComparison.OrdinalIgnoreCase)))
                        .ToList();
                }
            }

            if (filtered.Count > 0)
            {
                return filtered;
            }
        }

        return edges;
    }

    private sealed record EmergingCorridorSpec(
        int SyntheticId,
        string SourceGeo,
        string TargetGeo,
        string SectorCode,
        string SubIndustryCode,
        double Base2026VolumeUsdBn,
        double TargetChange2036Pct,
        double Base2036GrowthPct,
        string ShiftStatus,
        string DirectionLabel,
        string Narrative2036,
        string ServiceImpactNote);

    private static readonly EmergingCorridorSpec[] StructuralCorridors2036 =
    {
        new(900001, "US", "VN", "SERVICES", "AI_AUTOMATION", 18.5, 265.0, 22.8, "EMERGING_2036",
            "Tuyến mới 2036: Điện toán AI & Agentic Cloud (Mỹ ➔ Việt Nam)",
            "Bùng nổ +265% so với 2026: các tập đoàn hyperscaler Mỹ mở rộng cụm GPU cloud, dịch vụ AI tác nhân và vận hành phần mềm SaaS tại Hà Nội – TP.HCM – Đà Nẵng.",
            "Nhóm Dịch vụ AI, Cloud & SaaS tăng +265%: chuyển dịch mạnh từ gia công lập trình thuần túy sang dịch vụ AI quản trị doanh nghiệp biên lợi nhuận 38–52%."),
        new(900002, "SG", "VN", "SERVICES", "FINTECH", 24.0, 158.0, 16.4, "EMERGING_2036",
            "Tuyến mới 2036: FinTech & Thanh toán Xuyên biên giới (Singapore ➔ VN)",
            "Tăng +158% so với 2026: hành lang thanh toán tức thời ASEAN Nexus, tài trợ chuỗi cung ứng số và quản trị ngân quỹ đa tiền tệ kết nối Singapore – TP.HCM.",
            "Nhóm Tài chính số & FinTech tăng +148%–158%: rút ngắn thanh toán B2B từ 3 ngày xuống <10 giây và giảm 45% chi phí giao dịch ngoại tệ."),
        new(900003, "JP", "VN", "SERVICES", "CLOUD_CYBER", 14.2, 210.0, 18.6, "EMERGING_2036",
            "Tuyến mới 2036: Dịch vụ Cloud, An ninh mạng & AI Agent (Nhật Bản ➔ VN)",
            "Tăng +210% so với 2026: doanh nghiệp Nhật Bản chuyển dịch mạnh sang vận hành hệ thống lõi trên nền tảng đám mây AI và trung tâm phát triển phần mềm tại Việt Nam.",
            "Nâng cấp toàn diện dịch vụ CNTT xuất khẩu: thay thế BPO nhập liệu truyền thống bằng dịch vụ tự động hóa AI & quản trị dữ liệu chuẩn bảo mật."),
        new(900004, "AE", "ID", "SERVICES", "FINTECH", 21.5, 148.0, 15.2, "EMERGING_2036",
            "Tuyến mới 2036: Tài chính Số & Quỹ Đầu tư Số (UAE ➔ Indonesia/ASEAN)",
            "Tăng +148% so với 2026: dòng vốn quỹ chủ quyền Trung Đông rót mạnh vào trung tâm dữ liệu, ví điện tử và hạ tầng thanh toán số Đông Nam Á.",
            "Thúc đẩy mạnh nhóm Dịch vụ Tài chính số & Thương mại điện tử khu vực ASEAN nhờ dòng vốn rẻ và thanh toán xuyên biên giới không ma sát."),
        new(900005, "US", "IN", "SERVICES", "AI_AUTOMATION", 62.0, 280.0, 24.1, "EMERGING_2036",
            "Tuyến mới 2036: Agentic AI Cloud & SaaS Toàn cầu (Mỹ ➔ Ấn Độ)",
            "Tăng đột phá +280% so với 2026: Ấn Độ và Mỹ thiết lập hành lang điện toán AI quy mô siêu lớn, thay thế hoàn toàn mô hình call-center/BPO thủ công cũ.",
            "Dịch vụ AI, Cloud & SaaS trở thành động cơ tăng trưởng số 1 toàn cầu, chiếm hơn 62% tổng giá trị gia tăng của xuất khẩu dịch vụ số."),
        new(900006, "CN", "VN", "TRANSPORT", "SMART_COLD_LOGISTICS", 28.0, 132.0, 14.2, "EMERGING_2036",
            "Tuyến mới 2036: Logistics Tự hành & Chuỗi lạnh Thông minh (TQ ➔ VN)",
            "Tăng +132% so với 2026: đường sắt liên vận khổ tiêu chuẩn, kho lạnh tự động IoT và thông quan số giúp luân chuyển linh kiện và nông sản tươi tăng tốc gấp đôi.",
            "Nhóm Logistics thông minh & Chuỗi lạnh tăng +118%–132%: kéo chi phí logistics/GDP Việt Nam từ ~16,5% xuống dưới 12%."),
        new(900007, "KR", "TH", "TRANSPORT", "SMART_COLD_LOGISTICS", 19.6, 118.0, 12.8, "EMERGING_2036",
            "Tuyến mới 2036: Fulfillment Tự động & Chuỗi lạnh ASEAN (Hàn Quốc ➔ Thái Lan)",
            "Tăng +118% so với 2026: mạng lưới kho fulfillment robot hóa và vận tải điện chặng cuối phục vụ TMĐT xuyên biên giới và chuỗi thực phẩm sạch.",
            "Logistics thông minh kết hợp TMĐT xuyên biên giới tạo biên lợi nhuận dịch vụ hậu cần cao hơn 1,6 lần so với vận tải tải trọng truyền thống."),
        new(900008, "DE", "VN", "SERVICES", "GREEN_CARBON_ESG", 11.4, 192.0, 17.5, "EMERGING_2036",
            "Tuyến mới 2036: Tư vấn Kiểm toán Carbon CBAM & ESG (EU/Đức ➔ VN)",
            "Tăng +192% so với 2026: quy định EU CBAM giai đoạn đầy đủ và hộ chiếu sản phẩm số kích hoạt thị trường dịch vụ đo lường carbon, chứng chỉ xanh và tài chính ESG.",
            "Hình thành phân khúc dịch vụ tư vấn ESG – kiểm toán phát thải cao cấp, là 'tấm vé thông hành' bắt buộc cho doanh nghiệp xuất khẩu Việt Nam."),
        new(900009, "US", "SG", "HEALTHCARE", "TELEMEDICINE", 26.0, 154.0, 15.8, "EMERGING_2036",
            "Tuyến mới 2036: Y tế Số, Chẩn đoán AI & Du lịch Y tế (Mỹ ➔ APAC)",
            "Tăng +154% so với 2026: bệnh viện thông minh, chẩn đoán hình ảnh AI từ xa và nền tảng chăm sóc sức khỏe cá nhân hóa mở rộng mạnh tại châu Á - Thái Bình Dương.",
            "Nhóm Y tế số, Du lịch y tế & Giáo dục trực tuyến tăng +154%, tận dụng xu hướng già hóa dân số và nhu cầu chăm sóc sức khỏe xuyên biên giới."),
        new(900010, "TW", "VN", "SCIENCE", "SEMICONDUCTOR", 22.5, 235.0, 20.4, "EMERGING_2036",
            "Tuyến mới 2036: Thiết kế Vi mạch & Đóng gói OSAT (Đài Loan ➔ VN)",
            "Tăng +235% so với 2026: làn sóng mở rộng công đoạn thiết kế IC, kiểm thử và đóng gói bán dẫn tiên tiến tại Bắc Ninh, Hà Nội, Đà Nẵng và TP.HCM.",
            "Kéo theo bùng nổ dịch vụ kỹ thuật cao, đào tạo kỹ sư STEM, logistics phòng sạch và dịch vụ tài chính chuỗi cung ứng công nghệ cao."),
        new(900011, "US", "MY", "SCIENCE", "SEMICONDUCTOR", 31.0, 220.0, 19.6, "EMERGING_2036",
            "Tuyến mới 2036: Bán dẫn Tiên tiến & Data Center AI (Mỹ ➔ Malaysia)",
            "Tăng +220% so với 2026: cụm OSAT Penang và siêu trung tâm dữ liệu Johor – Kulim trở thành điểm trung chuyển điện toán AI hàng đầu Đông Nam Á.",
            "Kích hoạt dịch vụ vận hành trung tâm dữ liệu, làm mát lỏng và cung ứng điện sạch DPPA tăng trưởng hai chữ số suốt thập kỷ."),
        new(900012, "SG", "ID", "SERVICES", "ECOMMERCE_CROSSBORDER", 29.0, 132.0, 14.5, "EMERGING_2036",
            "Tuyến mới 2036: TMĐT Xuyên biên giới & Livestream KOC (SG ➔ ID/ASEAN)",
            "Tăng +132% so với 2026: thương mại mạng xã hội, livestream AI đa ngôn ngữ và kho ngoại quan tức thời kết nối trực tiếp nhà sản xuất tới người tiêu dùng.",
            "Nhóm TMĐT Xuyên biên giới & Livestream KOC tăng +132%, mở kênh xuất khẩu D2C trực tiếp cho thương hiệu vừa và nhỏ bỏ qua trung gian."),
        new(900013, "VN", "US", "SERVICES", "AI_AUTOMATION", 15.8, 245.0, 21.2, "EMERGING_2036",
            "Tuyến mới 2036: Xuất khẩu Dịch vụ AI, SaaS & Kỹ sư Số (VN ➔ Mỹ)",
            "Tăng +245% so với 2026: doanh nghiệp công nghệ Việt Nam vươn lên cung cấp sản phẩm SaaS, nền tảng AI chuyên ngành và giải pháp chuyển đổi số trực tiếp cho thị trường Mỹ.",
            "Tạo nguồn thu ngoại tệ dịch vụ biên lợi nhuận cao, giảm phụ thuộc vào xuất khẩu gia công lắp ráp phần cứng biên mỏng."),
        new(900014, "KR", "VN", "SERVICES", "ECOMMERCE_CROSSBORDER", 16.4, 142.0, 14.9, "EMERGING_2036",
            "Tuyến mới 2036: TMĐT Xuyên biên giới, Nội dung Số & K-Beauty/Tech (KR ➔ VN)",
            "Tăng +142% so với 2026: bùng nổ dịch vụ giải trí số, livestream thương mại và nền tảng thanh toán xuyên biên giới Việt – Hàn.",
            "Thúc đẩy hệ sinh thái dịch vụ sáng tạo nội dung, fulfillment đơn lẻ tốc độ cao và bán lẻ đa kênh tại đô thị Việt Nam."),
        new(900015, "AU", "CN", "ENERGY", "FOSSIL_THERMAL", 46.0, -52.0, -6.8, "DECLINING",
            "Tuyến thu hẹp 2036: Vận tải Than nhiệt & Nhiên liệu Hóa thạch (Úc ➔ TQ)",
            "Thu hẹp -52% so với 2026: điện mặt trời, gió, pin lưu trữ BESS và điện hạt nhân thế hệ mới thay thế mạnh nhiệt điện than truyền thống.",
            "Dịch vụ môi giới và vận tải hàng rời nhiên liệu hóa thạch suy giảm mạnh, buộc cảng biển chuyển đổi sang logistics thiết bị điện xanh."),
        new(900016, "IN", "US", "SERVICES", "LEGACY_BPO", 38.0, -46.0, -5.9, "DECLINING",
            "Tuyến thu hẹp 2036: BPO Nhập liệu, Môi giới Giấy tờ & Call Center Thủ công (IN ➔ Mỹ)",
            "Giảm -46% so với 2026: trợ lý giọng nói AI đa ngôn ngữ và quy trình RPA/Agentic tự động thay thế phần lớn tác vụ tổng đài và nhập liệu thủ công.",
            "Cảnh báo trực diện cho nhóm Dịch vụ truyền thống: doanh nghiệp BPO/môi giới giấy tờ không chuyển đổi sang AI Ops sẽ mất gần một nửa thị phần.")
    };

    private static List<SectorFlowEdge> ApplyForecastStructuralProjection(
        List<SectorFlowEdge> baseEdges,
        int targetYear,
        string? sectorCodeFilter,
        string? subIndustryFilter,
        Dictionary<string, GeoNode> nodeMap)
    {
        double rawProgress = Math.Clamp((targetYear - 2026) / 10.0, 0.0, 1.0);
        // Đường cong chữ S nhẹ để 2031 (~48% bước chuyển) và 2036 (100% bước chuyển) tách biệt rõ ràng
        double progress = Math.Pow(rawProgress, 1.05);

        var projected = new List<SectorFlowEdge>(baseEdges.Count + StructuralCorridors2036.Length);

        foreach (var edge in baseEdges)
        {
            double baseVol = Math.Max(0.2, edge.VolumeBillionUsd);
            var (change2036Pct, status, statusLabelVi, driverTag, serviceNote) = EvaluateCorridorStructuralShift(edge);

            double effectiveChangePct = Math.Round(change2036Pct * progress, 1);
            double newVol = Math.Round(Math.Max(0.15, baseVol * (1.0 + effectiveChangePct / 100.0)), 2);

            double intensityDelta = status switch
            {
                "SURGING" => 14.0 * progress,
                "DECLINING" => -26.0 * progress,
                _ => 3.5 * progress
            };
            double newIntensity = Math.Round(Math.Clamp(edge.FlowIntensity + intensityDelta, 18.0, 99.0), 1);

            double newGrowth = status switch
            {
                "SURGING" => Math.Round(Math.Max(edge.GrowthRatePct * 1.35, 11.5 + (change2036Pct / 28.0)), 1),
                "DECLINING" => Math.Round(Math.Min(-2.4, -(Math.Abs(change2036Pct) / 9.2)), 1),
                _ => Math.Round(Math.Clamp(edge.GrowthRatePct * (0.92 + 0.12 * progress), 1.2, 8.8), 1)
            };

            string sign = effectiveChangePct >= 0 ? "+" : "";
            string shiftHeadline = status switch
            {
                "SURGING" => $"[Dự báo {targetYear} vs 2026: ▲ {sign}{effectiveChangePct:0.#}% · ${baseVol:0.#}B ➔ ${newVol:0.#}B] {driverTag}.",
                "DECLINING" => $"[Dự báo {targetYear} vs 2026: ▼ {effectiveChangePct:0.#}% · ${baseVol:0.#}B ➔ ${newVol:0.#}B] {driverTag}.",
                _ => $"[Dự báo {targetYear} vs 2026: {sign}{effectiveChangePct:0.#}% · ${baseVol:0.#}B ➔ ${newVol:0.#}B] {driverTag}."
            };

            projected.Add(new SectorFlowEdge
            {
                Id = edge.Id,
                Year = targetYear,
                SectorCode = edge.SectorCode,
                SubIndustryCode = edge.SubIndustryCode,
                SourceGeoCode = edge.SourceGeoCode,
                TargetGeoCode = edge.TargetGeoCode,
                SourceLat = edge.SourceLat,
                SourceLng = edge.SourceLng,
                TargetLat = edge.TargetLat,
                TargetLng = edge.TargetLng,
                FlowIntensity = newIntensity,
                VolumeBillionUsd = newVol,
                GrowthRatePct = newGrowth,
                DirectionLabel = edge.DirectionLabel,
                Narrative = Truncate($"{shiftHeadline} {edge.Narrative}", 600),
                Baseline2026VolumeUsdBn = Math.Round(baseVol, 2),
                VolumeChangePctVs2026 = effectiveChangePct,
                ShiftStatus = status,
                ShiftStatusLabelVi = statusLabelVi,
                ServiceImpactNote = serviceNote
            });
        }

        // Bơm các hành lang cấu trúc mới 2027–2036 (AI Cloud, FinTech, Cold-Chain, ESG, Bán dẫn OSAT & 2 tuyến truyền thống thu hẹp)
        bool hasSectorFilter = !string.IsNullOrWhiteSpace(sectorCodeFilter) &&
                               !sectorCodeFilter.Equals("ALL", StringComparison.OrdinalIgnoreCase);
        bool hasSubFilter = !string.IsNullOrWhiteSpace(subIndustryFilter) &&
                            !subIndustryFilter.Equals("ALL", StringComparison.OrdinalIgnoreCase);

        foreach (var spec in StructuralCorridors2036)
        {
            if (hasSectorFilter && !spec.SectorCode.Equals(sectorCodeFilter!.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (hasSubFilter && !spec.SubIndustryCode.Equals(subIndustryFilter!.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (!nodeMap.TryGetValue(spec.SourceGeo, out var src) || !nodeMap.TryGetValue(spec.TargetGeo, out var tgt))
            {
                continue;
            }

            double effectiveChangePct = Math.Round(spec.TargetChange2036Pct * progress, 1);
            double vol = Math.Round(Math.Max(1.2, spec.Base2026VolumeUsdBn * (1.0 + effectiveChangePct / 100.0)), 2);
            bool isDeclining = spec.ShiftStatus == "DECLINING";
            double intensity = isDeclining
                ? Math.Round(Math.Clamp(62.0 - 26.0 * progress, 24.0, 62.0), 1)
                : Math.Round(Math.Clamp(78.0 + 20.0 * progress, 76.0, 99.0), 1);
            double growth = isDeclining
                ? Math.Round(spec.Base2036GrowthPct * (0.65 + 0.35 * progress), 1)
                : Math.Round(spec.Base2036GrowthPct * (0.75 + 0.25 * progress), 1);

            string sign = effectiveChangePct >= 0 ? "+" : "";
            string labelVi = isDeclining ? "Thu hẹp / Thay thế" : "Tuyến mới 2031–2036";
            string narrative = isDeclining
                ? $"[Dự báo {targetYear} vs 2026: ▼ {effectiveChangePct:0.#}% · ${spec.Base2026VolumeUsdBn:0.#}B ➔ ${vol:0.#}B] {spec.Narrative2036}"
                : $"[Tuyến mới {targetYear} vs 2026: ✨ {sign}{effectiveChangePct:0.#}% · ${spec.Base2026VolumeUsdBn:0.#}B ➔ ${vol:0.#}B] {spec.Narrative2036}";

            projected.Add(new SectorFlowEdge
            {
                Id = spec.SyntheticId,
                Year = targetYear,
                SectorCode = spec.SectorCode,
                SubIndustryCode = spec.SubIndustryCode,
                SourceGeoCode = spec.SourceGeo,
                TargetGeoCode = spec.TargetGeo,
                SourceLat = src.Lat,
                SourceLng = src.Lng,
                TargetLat = tgt.Lat,
                TargetLng = tgt.Lng,
                FlowIntensity = intensity,
                VolumeBillionUsd = vol,
                GrowthRatePct = growth,
                DirectionLabel = spec.DirectionLabel,
                Narrative = Truncate(narrative, 600),
                Baseline2026VolumeUsdBn = Math.Round(spec.Base2026VolumeUsdBn, 2),
                VolumeChangePctVs2026 = effectiveChangePct,
                ShiftStatus = spec.ShiftStatus,
                ShiftStatusLabelVi = labelVi,
                ServiceImpactNote = spec.ServiceImpactNote
            });
        }

        return projected
            .OrderByDescending(e => e.ShiftStatus == "EMERGING_2036" ? 1 : 0)
            .ThenByDescending(e => e.VolumeBillionUsd)
            .ThenByDescending(e => e.FlowIntensity)
            .ToList();
    }

    private static (double Change2036Pct, string Status, string StatusLabelVi, string DriverTag, string ServiceImpactNote)
        EvaluateCorridorStructuralShift(SectorFlowEdge edge)
    {
        var sec = (edge.SectorCode ?? string.Empty).Trim().ToUpperInvariant();
        var sub = (edge.SubIndustryCode ?? string.Empty).Trim().ToUpperInvariant();
        var text = $"{edge.DirectionLabel} {edge.Narrative}";
        var src = (edge.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant();
        var tgt = (edge.TargetGeoCode ?? string.Empty).Trim().ToUpperInvariant();
        int hashSeed = Math.Abs(HashCode.Combine(sec, src, tgt, edge.Id));

        // 1. Nhóm tuyến truyền thống / hóa thạch / gia công biên mỏng bị thu hẹp (-28% đến -58% vào 2036)
        bool isFossilKeyword = ContainsAny(text, "dầu", "khí", "than", "hóa thạch", "oil", "gas", "coal", "crude", "lọc dầu", "nhiệt điện", "fossil", "lng", "tái định tuyến");
        bool isGreenEnergyKeyword = ContainsAny(text, "xanh", "tái tạo", "gió", "mặt trời", "hydro", "bess", "jetp", "pin", "sạch", "esg", "carbon", "lưới điện", "clean", "solar", "wind");
        bool isLegacyManualKeyword = ContainsAny(text, "lắp ráp", "dệt may", "da giày", "gia công", "thủ công", "môi giới", "bpo", "call center", "nông sản thô", "thép", "xi măng", "khai khoáng", "hàng rời");

        if ((sec == "ENERGY" && !isGreenEnergyKeyword) || (isFossilKeyword && !isGreenEnergyKeyword))
        {
            double drop = -34.0 - (hashSeed % 25); // -34% .. -58%
            return (
                drop,
                "DECLINING",
                "Thu hẹp / Thay thế",
                "Nhiên liệu hóa thạch thu hẹp mạnh do điện tái tạo, pin BESS & thuế carbon EU CBAM",
                "Dịch vụ môi giới – vận tải nhiên liệu hóa thạch suy giảm, vốn dịch chuyển sang tư vấn ESG & kiểm toán carbon."
            );
        }

        if (isLegacyManualKeyword)
        {
            double drop = -28.0 - (hashSeed % 22); // -28% .. -49%
            return (
                drop,
                "DECLINING",
                "Thu hẹp / Thay thế",
                "Phân khúc gia công thủ công / biên lợi nhuận mỏng bị tự động hóa & AI thay thế",
                "Dịch vụ truyền thống (BPO nhập liệu, môi giới giấy tờ) giảm -46%, đòi hỏi nâng cấp lên dịch vụ AI & logistics số."
            );
        }

        // 2. Nhóm tuyến bứt phá cấu trúc mạnh (+90% đến +265% vào 2036)
        if (sec == "SCIENCE" || sub is "AI_AUTOMATION" or "SEMICONDUCTOR" or "CLOUD_CYBER" ||
            ContainsAny(text, "ai", "bán dẫn", "chip", "vi mạch", "cloud", "data center", "phần mềm", "r&d", "công nghệ"))
        {
            double boost = 155.0 + (hashSeed % 110); // +155% .. +264%
            return (
                boost,
                "SURGING",
                "Bứt phá mạnh",
                "Siêu chu kỳ AI tác nhân, điện toán đám mây & bán dẫn thế hệ mới",
                "Kéo nhóm Dịch vụ AI, Cloud & Phần mềm SaaS bứt phá +265%, nâng tỷ trọng dịch vụ tri thức lên >55% GDP."
            );
        }

        if (sec == "SERVICES" || sub is "FINTECH" or "ECOMMERCE_CROSSBORDER" or "GREEN_CARBON_ESG")
        {
            bool isDigitalSvc = ContainsAny(text, "fintech", "tài chính", "số", "tmđt", "cloud", "ai", "du lịch", "công nghệ", "phần mềm", "ngân hàng", "cbd", "trung tâm");
            if (isDigitalSvc || src is "US" or "SG" or "JP" or "AE" or "GB" || tgt.StartsWith("VN", StringComparison.Ordinal))
            {
                double boost = 112.0 + (hashSeed % 84); // +112% .. +195%
                return (
                    boost,
                    "SURGING",
                    "Bứt phá mạnh",
                    "Dịch vụ hóa xuyên biên giới: FinTech, TMĐT D2C & dịch vụ doanh nghiệp AI",
                    "Ngành Dịch vụ tái cấu trúc mạnh: Dịch vụ số & Tài chính số (+148%) thế chỗ hoàn toàn dịch vụ thủ công (-46%)."
                );
            }
            // Một phần tuyến dịch vụ truyền thống thu hẹp nhẹ khi số hóa
            if (hashSeed % 5 == 0)
            {
                double drop = -26.0 - (hashSeed % 18);
                return (
                    drop,
                    "DECLINING",
                    "Thu hẹp / Thay thế",
                    "Dịch vụ trung gian truyền thống & văn phòng thủ công bị nền tảng tự động thay thế",
                    "Lao động dịch vụ phổ thông dịch chuyển sang vận hành nền tảng số, chăm sóc khách hàng AI & thương mại đa kênh."
                );
            }
        }

        if (sec == "TRANSPORT" || sub is "SMART_COLD_LOGISTICS" or "PORT_ICD_3PL" or "AVIATION_AIRCARGO")
        {
            bool isModernLogistics = ContainsAny(text, "lạnh", "thông minh", "tự động", "cảng", "hàng không", "air", "3pl", "4pl", "container", "đường sắt", "xanh");
            if (isModernLogistics || tgt.StartsWith("VN", StringComparison.Ordinal) || src is "SG" or "CN" or "KR" or "NL")
            {
                double boost = 92.0 + (hashSeed % 58); // +92% .. +149%
                return (
                    boost,
                    "SURGING",
                    "Bứt phá mạnh",
                    "Logistics tự hành, kho lạnh IoT & vận tải xanh giảm 25% chi phí chuỗi cung ứng",
                    "Nhóm Logistics thông minh, Fulfillment & Chuỗi lạnh tăng +118%, mở khóa TMĐT xuyên biên giới và xuất khẩu nông sản sâu."
                );
            }
        }

        if (sec == "HEALTHCARE" || sub == "BIOPHARMA")
        {
            double boost = 105.0 + (hashSeed % 56); // +105% .. +160%
            return (
                boost,
                "SURGING",
                "Bứt phá mạnh",
                "Kinh tế bạc, Y tế số (Telemedicine) & chẩn đoán AI bùng nổ toàn cầu",
                "Nhóm Y tế số, Du lịch y tế & Giáo dục trực tuyến tăng +154%, ít chịu biến động chu kỳ lãi suất."
            );
        }

        if (sec == "ENERGY" && isGreenEnergyKeyword)
        {
            double boost = 125.0 + (hashSeed % 68); // +125% .. +192%
            return (
                boost,
                "SURGING",
                "Bứt phá mạnh",
                "Tài chính xanh, điện gió ngoài khơi, DPPA & lưu trữ năng lượng BESS",
                "Mở ra dịch vụ tư vấn ESG, giao dịch tín chỉ carbon và vận hành lưới điện thông minh tăng tốc mạnh."
            );
        }

        if (sec == "ECONOMY")
        {
            double boost = 95.0 + (hashSeed % 62); // +95% .. +156%
            return (
                boost,
                "SURGING",
                "Bứt phá mạnh",
                "Dòng vốn FDI thế hệ mới & thanh toán liên ngân hàng tức thời mở rộng mạnh",
                "Hạ chi phí vốn cho doanh nghiệp dịch vụ số, kích hoạt làn sóng mở rộng FinTech & quản lý tài sản."
            );
        }

        // 3. Phân hóa Công nghiệp / Nông nghiệp / Xây dựng: một phần bị thu hẹp nếu tăng trưởng thấp, phần còn lại ổn định hoặc nâng cấp
        if ((sec is "INDUSTRY" or "AGRICULTURE") && (edge.GrowthRatePct < 4.8 || hashSeed % 4 == 0))
        {
            double drop = -25.0 - (hashSeed % 21); // -25% .. -45%
            return (
                drop,
                "DECLINING",
                "Thu hẹp / Thay thế",
                "Xuất khẩu thô / công nghiệp thâm dụng lao động nhường chỗ cho chuỗi giá trị xanh & tự động hóa",
                "Buộc dịch vụ logistics và thương mại chuyển sang truy xuất nguồn gốc số, chế biến sâu và chứng nhận phát thải thấp."
            );
        }

        double stableGain = 18.0 + (hashSeed % 36); // +18% .. +53%
        return (
            stableGain,
            "STABLE",
            "Ổn định",
            "Hành lang thương mại & hạ tầng cốt lõi duy trì tăng trưởng bền vững theo quy mô GDP",
            "Tạo nền cầu ổn định cho dịch vụ cảng biển, bảo hiểm hàng hóa, tài trợ thương mại L/C và dịch vụ B2B."
        );
    }

    private static string BuildBaselineServiceImpactNote(SectorFlowEdge edge) => (edge.SectorCode ?? "").ToUpperInvariant() switch
    {
        "SERVICES" => "Mốc cơ sở 2026 của Ngành Dịch vụ — kéo thanh thời gian tới 2031/2036 để xem tách lớp Dịch vụ AI (+265%) vs Dịch vụ truyền thống (-46%).",
        "SCIENCE" => "Đòn bẩy trực tiếp đẩy Dịch vụ AI, Cloud & SaaS bứt phá mạnh nhất giai đoạn 2026–2036.",
        "TRANSPORT" => "Nền tảng Logistics & chuỗi lạnh quyết định tốc độ tăng trưởng TMĐT xuyên biên giới.",
        "ECONOMY" => "Kênh dòng vốn & thanh toán trực tiếp mở rộng hệ sinh thái Tài chính số & FinTech.",
        "HEALTHCARE" => "Thúc đẩy phân khúc Y tế số, bệnh viện thông minh và du lịch y tế chất lượng cao.",
        "ENERGY" => "Chuyển dịch điện sạch quyết định khả năng thu hút Data Center AI và dịch vụ xuất khẩu đạt chuẩn ESG.",
        _ => "Tạo nhu cầu đầu vào cho dịch vụ B2B, kho vận, tài chính chuỗi cung ứng và kiểm toán xanh."
    };

    private static bool ContainsAny(string haystack, params string[] needles)
    {
        if (string.IsNullOrEmpty(haystack)) return false;
        foreach (var n in needles)
        {
            if (haystack.Contains(n, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsPrefixOrChild(string code, string prefix) =>
        code.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
        code.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase);

    private static bool IsChildOfPrefix(string code, string prefix) =>
        code.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase);

    private static bool IsGeoInSubtree(string code, GeoNode? node, string prefix) =>
        IsPrefixOrChild(code, prefix) ||
        (node?.ParentCode?.Equals(prefix, StringComparison.OrdinalIgnoreCase) ?? false);

    /// <inheritdoc />
    public async Task<List<SectorFlowEdge>> UpsertFlowBatchAsync(
        IEnumerable<FlowEdgeUpsertRequest> requests,
        CancellationToken ct = default)
    {
        var reqList = requests.ToList();
        if (reqList.Count == 0)
        {
            return new List<SectorFlowEdge>();
        }

        var nodes = await _db.GeoNodes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var saved = new List<SectorFlowEdge>();

        foreach (var req in reqList)
        {
            var srcCode = Truncate((req.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
            var tgtCode = Truncate((req.TargetGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
            nodes.TryGetValue(srcCode, out var srcNode);
            nodes.TryGetValue(tgtCode, out var tgtNode);

            double srcLat = req.SourceLat ?? srcNode?.Lat ?? 21.0285;
            double srcLng = req.SourceLng ?? srcNode?.Lng ?? 105.8542;
            double tgtLat = req.TargetLat ?? tgtNode?.Lat ?? 10.7769;
            double tgtLng = req.TargetLng ?? tgtNode?.Lng ?? 106.7009;
            string sector = Truncate(string.IsNullOrWhiteSpace(req.SectorCode)
                ? "SERVICES"
                : req.SectorCode.Trim().ToUpperInvariant(), 32);
            string? subCode = string.IsNullOrWhiteSpace(req.SubIndustryCode)
                ? null
                : Truncate(req.SubIndustryCode.Trim().ToUpperInvariant(), 48);

            var existing = await _db.SectorFlowEdges.FirstOrDefaultAsync(x =>
                x.Year == req.Year &&
                x.SectorCode == sector &&
                x.SourceGeoCode == srcCode &&
                x.TargetGeoCode == tgtCode, ct);

            string label = Truncate(string.IsNullOrWhiteSpace(req.DirectionLabel)
                ? $"{srcNode?.Name ?? srcCode} -> {tgtNode?.Name ?? tgtCode}"
                : req.DirectionLabel.Trim(), 200);

            string narrative = Truncate(string.IsNullOrWhiteSpace(req.Narrative)
                ? $"Luồng dịch chuyển {sector} năm {req.Year} quy mô {req.VolumeBillionUsd:0.##} tỷ USD."
                : req.Narrative.Trim(), 600);

            if (existing != null)
            {
                existing.SubIndustryCode = subCode ?? existing.SubIndustryCode;
                existing.SourceLat = srcLat;
                existing.SourceLng = srcLng;
                existing.TargetLat = tgtLat;
                existing.TargetLng = tgtLng;
                existing.FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100);
                existing.VolumeBillionUsd = req.VolumeBillionUsd;
                existing.GrowthRatePct = req.GrowthRatePct;
                existing.DirectionLabel = label;
                existing.Narrative = narrative;
                saved.Add(existing);
            }
            else
            {
                var created = new SectorFlowEdge
                {
                    Year = req.Year,
                    SectorCode = sector,
                    SubIndustryCode = subCode,
                    SourceGeoCode = srcCode,
                    TargetGeoCode = tgtCode,
                    SourceLat = srcLat,
                    SourceLng = srcLng,
                    TargetLat = tgtLat,
                    TargetLng = tgtLng,
                    FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100),
                    VolumeBillionUsd = req.VolumeBillionUsd,
                    GrowthRatePct = req.GrowthRatePct,
                    DirectionLabel = label,
                    Narrative = narrative
                };
                _db.SectorFlowEdges.Add(created);
                saved.Add(created);
            }
        }

        await _db.SaveChangesAsync(ct);
        return saved;
    }

    /// <inheritdoc />
    public async Task<List<SectorAnnualMetric>> GetMetricsByGeoAndYearAsync(
        string geoCode,
        int year,
        CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (!string.IsNullOrWhiteSpace(code) && visited.Add(code))
        {
            var geoYears = await _db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode.ToUpper() == code)
                .Select(x => x.Year)
                .Distinct()
                .ToListAsync(ct);

            if (geoYears.Count > 0)
            {
                int nearestYear = geoYears.Contains(year)
                    ? year
                    : geoYears.OrderBy(y => Math.Abs((long)y - year)).First();

                return await _db.SectorAnnualMetrics.AsNoTracking()
                    .Where(x => x.GeoCode.ToUpper() == code && x.Year == nearestYear)
                    .OrderBy(x => x.SectorCode)
                    .ToListAsync(ct);
            }

            var node = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code.ToUpper() == code, ct);
            code = !string.IsNullOrWhiteSpace(node?.ParentCode)
                ? node.ParentCode.Trim().ToUpperInvariant()
                : string.Empty;
        }

        return new List<SectorAnnualMetric>();
    }

    /// <inheritdoc />
    public async Task<List<HistoricalMacroEvent>> GetEventsAsync(
        int? year = null,
        string? era = null,
        string? geoCode = null,
        CancellationToken ct = default)
    {
        var query = _db.HistoricalMacroEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(era))
        {
            var e = era.Trim();
            query = query.Where(x => x.Era == e);
        }

        if (!string.IsNullOrWhiteSpace(geoCode))
        {
            var g = geoCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.GeoCode.ToUpper() == g || x.GeoCode == "WORLD" || g.StartsWith(x.GeoCode.ToUpper()));
        }

        var list = await query.OrderBy(x => x.Year).ToListAsync(ct);
        if (year.HasValue)
        {
            return list
                .OrderBy(x => Math.Abs((long)x.Year - year.Value))
                .Take(6)
                .OrderBy(x => x.Year)
                .ToList();
        }

        return list;
    }

    /// <inheritdoc />
    public async Task<List<int>> GetTimelineYearsAsync(CancellationToken ct = default)
    {
        return await _db.SectorAnnualMetrics.AsNoTracking()
            .Select(x => x.Year)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);
    }

    private static string Truncate(string input, int maxLen) =>
        input.Length <= maxLen ? input : input[..maxLen];

    /// <inheritdoc />
    public async Task<MacroPagedResponseDto<SectorFlowEdge>> GetCorridorsPagedAsync(
        int? year = null,
        string? sectorCode = null,
        string? q = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = _db.SectorFlowEdges.AsNoTracking().AsQueryable();

        if (year.HasValue)
        {
            query = query.Where(x => x.Year == year.Value);
        }

        if (!string.IsNullOrWhiteSpace(sectorCode) && !sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sec = sectorCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.SectorCode == sec);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = DbUtil.BuildContainsPattern(q.Trim());
            query = _db.Database.IsNpgsql()
                ? query.Where(x =>
                    EF.Functions.ILike(x.DirectionLabel, pattern, "\\") ||
                    EF.Functions.ILike(x.Narrative, pattern, "\\") ||
                    EF.Functions.ILike(x.SourceGeoCode, pattern, "\\") ||
                    EF.Functions.ILike(x.TargetGeoCode, pattern, "\\"))
                : query.Where(x =>
                    EF.Functions.Like(x.DirectionLabel, pattern, "\\") ||
                    EF.Functions.Like(x.Narrative, pattern, "\\") ||
                    EF.Functions.Like(x.SourceGeoCode, pattern, "\\") ||
                    EF.Functions.Like(x.TargetGeoCode, pattern, "\\"));
        }

        var safeSize = pageSize is 15 or 25 or 50 ? pageSize : 15;
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(x => x.VolumeBillionUsd)
            .ThenByDescending(x => x.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(ct);

        return new MacroPagedResponseDto<SectorFlowEdge>
        {
            Items = items,
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize,
            TotalPages = totalPages
        };
    }

    /// <inheritdoc />
    public async Task<SectorFlowEdge> CreateCorridorAsync(FlowEdgeUpsertRequest req, CancellationToken ct = default)
    {
        var nodes = await _db.GeoNodes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var srcCode = Truncate((req.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
        var tgtCode = Truncate((req.TargetGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
        nodes.TryGetValue(srcCode, out var srcNode);
        nodes.TryGetValue(tgtCode, out var tgtNode);

        var sector = Truncate(string.IsNullOrWhiteSpace(req.SectorCode)
            ? "SERVICES"
            : req.SectorCode.Trim().ToUpperInvariant(), 32);

        var created = new SectorFlowEdge
        {
            Year = req.Year,
            SectorCode = sector,
            SubIndustryCode = string.IsNullOrWhiteSpace(req.SubIndustryCode) ? null : Truncate(req.SubIndustryCode.Trim().ToUpperInvariant(), 48),
            SourceGeoCode = srcCode,
            TargetGeoCode = tgtCode,
            SourceLat = req.SourceLat ?? srcNode?.Lat ?? 21.0285,
            SourceLng = req.SourceLng ?? srcNode?.Lng ?? 105.8542,
            TargetLat = req.TargetLat ?? tgtNode?.Lat ?? 10.7769,
            TargetLng = req.TargetLng ?? tgtNode?.Lng ?? 106.7009,
            FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100),
            VolumeBillionUsd = Math.Max(0, req.VolumeBillionUsd),
            GrowthRatePct = req.GrowthRatePct,
            DirectionLabel = Truncate(string.IsNullOrWhiteSpace(req.DirectionLabel) ? $"{srcNode?.Name ?? srcCode} -> {tgtNode?.Name ?? tgtCode}" : req.DirectionLabel.Trim(), 200),
            Narrative = Truncate(string.IsNullOrWhiteSpace(req.Narrative) ? $"Hành lang {sector} năm {req.Year}." : req.Narrative.Trim(), 600)
        };

        _db.SectorFlowEdges.Add(created);
        await _db.SaveChangesAsync(ct);
        return created;
    }

    /// <inheritdoc />
    public async Task<SectorFlowEdge?> UpdateCorridorAsync(int id, FlowEdgeUpsertRequest req, CancellationToken ct = default)
    {
        var entity = await _db.SectorFlowEdges.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return null;

        var nodes = await _db.GeoNodes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var srcCode = Truncate((req.SourceGeoCode ?? entity.SourceGeoCode).Trim().ToUpperInvariant(), 64);
        var tgtCode = Truncate((req.TargetGeoCode ?? entity.TargetGeoCode).Trim().ToUpperInvariant(), 64);
        nodes.TryGetValue(srcCode, out var srcNode);
        nodes.TryGetValue(tgtCode, out var tgtNode);

        entity.Year = req.Year;
        entity.SectorCode = Truncate(string.IsNullOrWhiteSpace(req.SectorCode) ? entity.SectorCode : req.SectorCode.Trim().ToUpperInvariant(), 32);
        entity.SubIndustryCode = string.IsNullOrWhiteSpace(req.SubIndustryCode) ? entity.SubIndustryCode : Truncate(req.SubIndustryCode.Trim().ToUpperInvariant(), 48);
        entity.SourceGeoCode = srcCode;
        entity.TargetGeoCode = tgtCode;
        entity.SourceLat = req.SourceLat ?? srcNode?.Lat ?? entity.SourceLat;
        entity.SourceLng = req.SourceLng ?? srcNode?.Lng ?? entity.SourceLng;
        entity.TargetLat = req.TargetLat ?? tgtNode?.Lat ?? entity.TargetLat;
        entity.TargetLng = req.TargetLng ?? tgtNode?.Lng ?? entity.TargetLng;
        entity.FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100);
        entity.VolumeBillionUsd = Math.Max(0, req.VolumeBillionUsd);
        entity.GrowthRatePct = req.GrowthRatePct;
        entity.DirectionLabel = Truncate(string.IsNullOrWhiteSpace(req.DirectionLabel) ? $"{srcNode?.Name ?? srcCode} -> {tgtNode?.Name ?? tgtCode}" : req.DirectionLabel.Trim(), 200);
        entity.Narrative = Truncate(string.IsNullOrWhiteSpace(req.Narrative) ? entity.Narrative : req.Narrative.Trim(), 600);

        await _db.SaveChangesAsync(ct);
        return entity;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteCorridorAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.SectorFlowEdges.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return false;

        _db.SectorFlowEdges.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
