using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Bộ máy phân tích liên ngành lượng hóa tác động của 8 ngành phi dịch vụ lên sức khỏe và tăng trưởng Ngành Dịch vụ.
/// </summary>
public class ServiceImpactAnalyzer : IServiceImpactAnalyzer
{
    private readonly AppDbContext _db;
    private readonly IMacroFlowService _flowService;

    /// <summary>
    /// Ma trận hệ số co giãn truyền dẫn chuẩn từ 8 ngành phi dịch vụ sang Ngành Dịch vụ.
    /// </summary>
    private static readonly Dictionary<string, (double Weight, string Mechanism)> ElasticityMatrix =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ECONOMY"] = (0.20, "Mở rộng tổng cầu, tín dụng và sức mua tiêu dùng trực tiếp thúc đẩy bán lẻ, tài chính, du lịch."),
            ["TRANSPORT"] = (0.19, "Vận tải biển, hàng không air cargo, đường sắt liên vận và cảng nước sâu hạ chi phí chuỗi cung ứng, thúc đẩy trực tiếp thương mại, du lịch và TMĐT."),
            ["SCIENCE"] = (0.19, "Chuyển đổi số, AI, viễn thông và tự động hóa nâng biên lợi nhuận và năng suất dịch vụ."),
            ["INDUSTRY"] = (0.10, "Sản xuất công nghiệp kích hoạt nhu cầu dịch vụ B2B, cảng biển, kho vận và tài chính chuỗi cung ứng."),
            ["HEALTHCARE"] = (0.10, "Chất lượng y tế cải thiện tuổi thọ, nguồn nhân lực và phát triển dịch vụ chăm sóc sức khỏe."),
            ["CONSTRUCTION"] = (0.09, "Đô thị hóa, giao thông và bất động sản thương mại mở ra không gian cho logistics & dịch vụ đô thị."),
            ["ENERGY"] = (0.07, "An ninh năng lượng và điện xanh ổn định chi phí vận hành trung tâm dữ liệu, thương mại và vận tải."),
            ["AGRICULTURE"] = (0.06, "Nông nghiệp hàng hóa và chế biến tạo nguồn cung ổn định cho dịch vụ ẩm thực, xuất khẩu và du lịch sinh thái.")
        };

    /// <summary>
    /// Khởi tạo ServiceImpactAnalyzer.
    /// </summary>
    /// <param name="db">Ngữ cảnh DB.</param>
    /// <param name="flowService">Dịch vụ truy vấn chỉ số theo địa bàn và năm.</param>
    public ServiceImpactAnalyzer(AppDbContext db, IMacroFlowService flowService)
    {
        _db = db;
        _flowService = flowService;
    }

    /// <inheritdoc />
    public async Task<ServiceImpactAnalysisDto> AnalyzeAsync(
        string geoCode,
        int year,
        CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();
        var node = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code.ToUpper() == code, ct);
        if (node != null)
        {
            code = node.Code;
        }
        var geoName = node?.Name ?? code;

        var sectors = await _db.Sectors.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var metrics = await _flowService.GetMetricsByGeoAndYearAsync(code, year, ct);
        var metricMap = metrics.ToDictionary(m => m.SectorCode, StringComparer.OrdinalIgnoreCase);

        metricMap.TryGetValue("SERVICES", out var serviceMetric);

        var crossItems = new List<SectorDriverItemDto>();
        double weightedScoreSum = 0;
        double weightedGrowthSum = 0;

        foreach (var (secCode, (weight, mechanism)) in ElasticityMatrix)
        {
            metricMap.TryGetValue(secCode, out var m);
            sectors.TryGetValue(secCode, out var sec);

            double indexVal = m?.IndexValue ?? 120;
            double growth = m?.GrowthRatePct ?? 2.0;

            // Chuẩn hóa điểm đóng góp từ chỉ số (0..1000 -> 0..100) cộng phần thưởng/phạt theo tốc độ tăng trưởng
            double baseNorm = Math.Clamp(indexVal / 10.0, 0, 100);
            double growthDelta = Math.Clamp(growth * 1.65, -18, 24);
            double effectiveSectorHealth = Math.Clamp(baseNorm * 0.72 + (50 + growthDelta) * 0.28, 0, 100);
            double contribution = Math.Round(effectiveSectorHealth * weight, 2);

            weightedScoreSum += contribution;
            weightedGrowthSum += growth * weight;

            crossItems.Add(new SectorDriverItemDto
            {
                SectorCode = secCode,
                SectorName = sec?.Name ?? secCode,
                ColorHex = sec?.ColorHex ?? "#38bdf8",
                IndexValue = Math.Round(indexVal, 1),
                GrowthRatePct = Math.Round(growth, 2),
                ElasticityWeight = weight,
                ContributionScore = contribution,
                DriverInsight = $"{mechanism} (Chỉ số {indexVal:0.#}, tăng trưởng {growth:+0.0;-0.0;0.0}%)."
            });
        }

        double svcBaseline = serviceMetric != null
            ? Math.Clamp(serviceMetric.IndexValue / 10.0, 0, 100)
            : weightedScoreSum;

        double healthScore = Math.Round(Math.Clamp(weightedScoreSum * 0.65 + svcBaseline * 0.35, 5, 99.5), 1);
        double svcYoY = serviceMetric != null
            ? Math.Round(serviceMetric.GrowthRatePct * 0.65 + weightedGrowthSum * 0.45, 2)
            : Math.Round(weightedGrowthSum * 1.12, 2);

        var topDrivers = crossItems
            .OrderByDescending(x => x.ContributionScore + x.GrowthRatePct * 0.4)
            .Take(3)
            .ToList();

        var topRisks = crossItems
            .OrderBy(x => x.GrowthRatePct)
            .ThenBy(x => x.IndexValue)
            .Take(2)
            .ToList();

        string eraLabel = ResolveEraLabel(year);
        string yearText = year < 0 ? $"{Math.Abs(year)} TCN" : year.ToString();
        string leadDriver = topDrivers.FirstOrDefault()?.SectorName ?? "Kinh tế vĩ mô";
        string secondDriver = topDrivers.Skip(1).FirstOrDefault()?.SectorName ?? "Khoa học & Công nghệ";
        string riskSector = topRisks.FirstOrDefault()?.SectorName ?? "Năng lượng";

        string narrative =
            $"Tại {geoName} năm {yearText} ({eraLabel}), Ngành Dịch vụ đạt điểm sức khỏe {healthScore:0.0}/100 với đà tăng trưởng {svcYoY:+0.00;-0.00;0.00}%/năm. " +
            $"Động lực dẫn dắt mạnh nhất đến từ {leadDriver} và {secondDriver}, tạo hiệu ứng lan tỏa lên thương mại, tài chính và dịch vụ tri thức. " +
            $"Ở chiều ngược lại, điểm nghẽn cần theo dõi nằm ở nhóm {riskSector} (tăng trưởng {topRisks.FirstOrDefault()?.GrowthRatePct:+0.0;-0.0;0.0}%), " +
            $"đòi hỏi điều phối dòng vốn và hạ tầng đồng bộ để giữ biên độ mở rộng bền vững cho dịch vụ.";

        return new ServiceImpactAnalysisDto
        {
            GeoCode = code,
            GeoName = geoName,
            Year = year,
            ServiceHealthScore = healthScore,
            ServiceYoYGrowthPct = svcYoY,
            ServiceGdpBillionUsd = Math.Round(serviceMetric?.GdpBillionUsd ?? 0, 2),
            ServiceEmploymentSharePct = Math.Round(serviceMetric?.EmploymentSharePct ?? 0, 1),
            TopPositiveDrivers = topDrivers,
            TopRiskFactors = topRisks,
            CrossSectorElasticity = crossItems.OrderByDescending(x => x.ContributionScore).ToList(),
            ExecutiveNarrative = narrative,
            ServiceSubSectorShifts = BuildServiceSubSectorShifts(geoName)
        };
    }

    private static List<ServiceSubSectorShiftDto> BuildServiceSubSectorShifts(string geoName) => new()
    {
        new()
        {
            Code = "AI_CLOUD_SAAS",
            NameVi = "Dịch vụ AI, Cloud & Phần mềm SaaS",
            ShortTag = "Tăng mạnh nhất",
            Index2026 = 100,
            Index2031 = 218,
            Index2036 = 365,
            Change2026To2031Pct = 118,
            Change2026To2036Pct = 265,
            TrendStatus = "SURGING",
            PlainReasonVi = "Doanh nghiệp chuyển từ mua phần mềm rời rạc sang thuê trợ lý AI tác nhân, hạ tầng GPU Cloud và SaaS chuyên ngành.",
            VietnamImpactVi = $"Tại {geoName}/Việt Nam, kỹ sư phần mềm chuyển mạnh từ gia công thuần túy sang phát triển sản phẩm AI & vận hành Cloud biên lợi nhuận 38–52%.",
            ActionableOpportunityVi = "Xây dựng gói dịch vụ tích hợp AI tự động hóa quy trình (AI Ops), bảo mật dữ liệu & SaaS B2B xuất khẩu sang Mỹ/Nhật/Singapore.",
            ColorHex = "#06b6d4"
        },
        new()
        {
            Code = "DIGITAL_HEALTH_EDTECH",
            NameVi = "Y tế số, Du lịch y tế & Giáo dục trực tuyến",
            ShortTag = "Bứt phá nhu cầu",
            Index2026 = 100,
            Index2031 = 169,
            Index2036 = 254,
            Change2026To2031Pct = 69,
            Change2026To2036Pct = 154,
            TrendStatus = "SURGING",
            PlainReasonVi = "Già hóa dân số, nhu cầu khám chữa bệnh từ xa AI và học tập cá nhân hóa suốt đời tăng gấp đôi tốc độ GDP.",
            VietnamImpactVi = "Việt Nam nổi lên như điểm đến du lịch y tế – nha khoa – chăm sóc sức khỏe chi phí cạnh tranh kết hợp nền tảng đào tạo kỹ năng số.",
            ActionableOpportunityVi = "Đầu tư phòng khám kết nối Telemedicine, chăm sóc người cao tuổi và nền tảng đào tạo lại nhân lực AI/STEM.",
            ColorHex = "#f43f5e"
        },
        new()
        {
            Code = "FINTECH_DIGITAL_PAYMENTS",
            NameVi = "Tài chính số, Thanh toán xuyên biên giới & FinTech",
            ShortTag = "Dòng tiền tức thời",
            Index2026 = 100,
            Index2031 = 166,
            Index2036 = 248,
            Change2026To2031Pct = 66,
            Change2026To2036Pct = 148,
            TrendStatus = "SURGING",
            PlainReasonVi = "Thanh toán QR/Nexus xuyên biên giới, Open Banking và tài trợ chuỗi cung ứng bằng AI cắt giảm 40% chi phí tài chính.",
            VietnamImpactVi = "Thúc đẩy tài chính toàn diện cho SME Việt Nam, kết nối trực tiếp thanh toán thương mại với Singapore, Thái Lan, Hàn Quốc và UAE.",
            ActionableOpportunityVi = "Phát triển giải pháp tài trợ hóa đơn số, quản trị dòng tiền đa tiền tệ và dịch vụ kế toán – thuế tự động.",
            ColorHex = "#f59e0b"
        },
        new()
        {
            Code = "CROSSBORDER_ECOMMERCE_KOC",
            NameVi = "Thương mại điện tử Xuyên biên giới & Livestream KOC",
            ShortTag = "Xuất khẩu D2C",
            Index2026 = 100,
            Index2031 = 158,
            Index2036 = 232,
            Change2026To2031Pct = 58,
            Change2026To2036Pct = 132,
            TrendStatus = "SURGING",
            PlainReasonVi = "Livestream AI đa ngôn ngữ và kho ngoại quan giúp nhà sản xuất bán thẳng tới người tiêu dùng quốc tế, bỏ qua nhiều khâu trung gian.",
            VietnamImpactVi = "Doanh nghiệp hàng tiêu dùng, nông sản chế biến sâu và thủ công mỹ nghệ Việt Nam mở rộng nhanh sang Mỹ, EU và ASEAN.",
            ActionableOpportunityVi = "Chuẩn hóa thương hiệu D2C, vận hành livestream đa kênh và tối ưu đóng gói chuẩn kho fulfillment quốc tế.",
            ColorHex = "#a855f7"
        },
        new()
        {
            Code = "SMART_LOGISTICS_COLDCHAIN",
            NameVi = "Logistics thông minh, Fulfillment & Chuỗi lạnh",
            ShortTag = "Xương sống mới",
            Index2026 = 100,
            Index2031 = 152,
            Index2036 = 218,
            Change2026To2031Pct = 52,
            Change2026To2036Pct = 118,
            TrendStatus = "SURGING",
            PlainReasonVi = "Kho tự động hóa robot, theo dõi container IoT và chuỗi lạnh bảo quản nông sản – dược phẩm giảm mạnh tổn thất sau thu hoạch.",
            VietnamImpactVi = "Cảng nước sâu, đường sắt liên vận và hệ thống kho lạnh miền Nam – miền Bắc trở thành mắt xích không thể thiếu của chuỗi China+1.",
            ActionableOpportunityVi = "Đầu tư kho lạnh tự động gần vùng nguyên liệu/KCN, dịch vụ 3PL/4PL tích hợp hải quan số và vận tải điện chặng cuối.",
            ColorHex = "#10b981"
        },
        new()
        {
            Code = "LEGACY_MANUAL_SERVICES",
            NameVi = "Dịch vụ truyền thống (BPO nhập liệu, Môi giới giấy tờ, Call center thủ công)",
            ShortTag = "AI thay thế",
            Index2026 = 100,
            Index2031 = 78,
            Index2036 = 54,
            Change2026To2031Pct = -22,
            Change2026To2036Pct = -46,
            TrendStatus = "DECLINING",
            PlainReasonVi = "AI giọng nói đa ngôn ngữ, OCR chứng từ tự động và nền tảng giao dịch trực tiếp thay thế nhanh các tác vụ lặp lại, giấy tờ thủ công.",
            VietnamImpactVi = "Gần một nửa việc làm nhập liệu, trực tổng đài cơ bản và môi giới giấy tờ tại các đô thị lớn buộc phải tái đào tạo trước 2031.",
            ActionableOpportunityVi = "Chủ động chuyển đổi đội ngũ sang giám sát quy trình AI (Human-in-the-loop), tư vấn chuyên sâu và chăm sóc khách hàng giá trị cao.",
            ColorHex = "#f43f5e"
        }
    };

    private static string ResolveEraLabel(int year) => year switch
    {
        < 500 => "Thời kỳ Cổ đại",
        < 1500 => "Thời kỳ Trung đại",
        < 1945 => "Thời kỳ Cận đại",
        <= 2026 => "Thời kỳ Hiện đại",
        _ => "Dự báo Tương lai 10 năm"
    };
}
