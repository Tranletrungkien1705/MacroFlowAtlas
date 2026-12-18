using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Data;

public static partial class MacroSeeder
{
    /// <summary>
    /// Nạp dữ liệu chuẩn hóa cho phân ngành cấp 2, chỉ số 2 trục (Quỹ đạo Toàn cầu &amp; Bối cảnh Địa phương),
    /// 20+ chuyển đổi thay thế ngành có URL bằng chứng thực và hồ sơ tri thức kinh tế toàn văn.
    /// </summary>
    private static async Task SeedIntelligenceAsync(AppDbContext db)
    {
        if (!await db.SubIndustries.AnyAsync())
        {
            db.SubIndustries.AddRange(BuildSubIndustries());
            await db.SaveChangesAsync();
        }

        if (!await db.SubIndustryMetrics.AnyAsync())
        {
            var subMetrics = BuildSubIndustryMetrics();
            await BatchInsertAsync(db, subMetrics);
        }

        if (!await db.IndustryTransitions.AnyAsync())
        {
            db.IndustryTransitions.AddRange(BuildIndustryTransitions());
            await db.SaveChangesAsync();
        }

        if (!await db.EconomicKnowledgeDocs.AnyAsync())
        {
            var docs = BuildKnowledgeDocs();
            db.EconomicKnowledgeDocs.AddRange(docs);
            await db.SaveChangesAsync();
        }

        if (!await db.EmergingIndustrySignals.AnyAsync())
        {
            db.EmergingIndustrySignals.AddRange(BuildEmergingSignals());
            await db.SaveChangesAsync();
        }
    }

    private static List<SubIndustry> BuildSubIndustries()
    {
        var list = new List<SubIndustry>
        {
        // ECONOMY (4)
        new() { Code = "FINTECH", SectorCode = "ECONOMY", Name = "Fintech & Thanh toán Số", Description = "Ví điện tử, ngân hàng mở (Open Banking), chấm điểm tín dụng AI.", CapitalIntensity = "Trung bình", PolicySensitivity = 76, AutomationRiskPct = 22, MaturityStage = "Growing", AvgMarginPct = 28, EntryBarrier = "Trung bình" },
        new() { Code = "CRYPTO_WEB3", SectorCode = "ECONOMY", Name = "Tài sản số, Tokenization & Web3", Description = "Hạ tầng tài sản số toàn cầu, Tokenization tài sản thực (RWA) và thanh toán xuyên biên giới.", CapitalIntensity = "Thấp", PolicySensitivity = 88, AutomationRiskPct = 25, MaturityStage = "Emerging", AvgMarginPct = 32, EntryBarrier = "Thấp" },
        new() { Code = "DIGITAL_BANKING", SectorCode = "ECONOMY", Name = "Ngân hàng Số & Quản lý Gia sản", Description = "Ngân hàng thuần số, cho vay bán lẻ tự động và bảo hiểm số.", CapitalIntensity = "Cao", PolicySensitivity = 82, AutomationRiskPct = 26, MaturityStage = "Growing", AvgMarginPct = 32, EntryBarrier = "Cao" },
        new() { Code = "SUPPLY_CHAIN_FINANCE", SectorCode = "ECONOMY", Name = "Tài chính Chuỗi cung ứng (SCF)", Description = "Bao thanh toán điện tử, tài trợ vốn lưu động cho nhà máy xuất khẩu và KCN.", CapitalIntensity = "Cao", PolicySensitivity = 68, AutomationRiskPct = 18, MaturityStage = "Emerging", AvgMarginPct = 26, EntryBarrier = "Cao" },

        // CONSTRUCTION (4)
        new() { Code = "INFRASTRUCTURE_HIGHWAY", SectorCode = "CONSTRUCTION", Name = "Hạ tầng Giao thông & Cao tốc", Description = "Cao tốc Bắc-Nam, cảng nước sâu, metro và sân bay quốc tế.", CapitalIntensity = "Rất cao", PolicySensitivity = 92, AutomationRiskPct = 12, MaturityStage = "Growing", AvgMarginPct = 16, EntryBarrier = "Cao" },
        new() { Code = "INDUSTRIAL_PARKS", SectorCode = "CONSTRUCTION", Name = "Bất động sản Khu công nghiệp", Description = "Hạ tầng KCN sinh thái, nhà xưởng xây sẵn đón làn sóng FDI.", CapitalIntensity = "Rất cao", PolicySensitivity = 80, AutomationRiskPct = 10, MaturityStage = "Growing", AvgMarginPct = 34, EntryBarrier = "Cao" },
        new() { Code = "GREEN_MATERIALS", SectorCode = "CONSTRUCTION", Name = "Vật liệu Xây dựng Xanh", Description = "Thép xanh, xi măng phát thải thấp và cấu kiện lắp ghép đúc sẵn.", CapitalIntensity = "Cao", PolicySensitivity = 74, AutomationRiskPct = 20, MaturityStage = "Emerging", AvgMarginPct = 24, EntryBarrier = "Cao" },
        new() { Code = "SMART_URBAN", SectorCode = "CONSTRUCTION", Name = "Đô thị Thông minh & TOD", Description = "Khu đô thị gắn với ga metro và quản lý năng lượng tòa nhà.", CapitalIntensity = "Rất cao", PolicySensitivity = 78, AutomationRiskPct = 16, MaturityStage = "Growing", AvgMarginPct = 25, EntryBarrier = "Cao" },

        // SCIENCE (4)
        new() { Code = "AI_AUTOMATION", SectorCode = "SCIENCE", Name = "AI Tác nhân & Tự động hóa", Description = "Phần mềm AI doanh nghiệp, thị giác máy và trợ lý vận hành.", CapitalIntensity = "Trung bình", PolicySensitivity = 52, AutomationRiskPct = 14, MaturityStage = "Emerging", AvgMarginPct = 46, EntryBarrier = "Trung bình" },
        new() { Code = "SEMICONDUCTOR", SectorCode = "SCIENCE", Name = "Bán dẫn & Đóng gói Vi mạch", Description = "Thiết kế chip, kiểm thử và đóng gói bán dẫn thế hệ mới (ATP).", CapitalIntensity = "Rất cao", PolicySensitivity = 86, AutomationRiskPct = 15, MaturityStage = "Emerging", AvgMarginPct = 38, EntryBarrier = "Cao" },
        new() { Code = "CLOUD_CYBER", SectorCode = "SCIENCE", Name = "Điện toán Đám mây & An ninh mạng", Description = "Trung tâm dữ liệu chuẩn xanh (Green DC) và bảo mật dữ liệu.", CapitalIntensity = "Cao", PolicySensitivity = 70, AutomationRiskPct = 18, MaturityStage = "Growing", AvgMarginPct = 36, EntryBarrier = "Cao" },
        new() { Code = "BIOTECH", SectorCode = "SCIENCE", Name = "Công nghệ Sinh học & Gen", Description = "Công nghệ giải mã gen, enzyme công nghiệp và vật liệu sinh học.", CapitalIntensity = "Cao", PolicySensitivity = 66, AutomationRiskPct = 19, MaturityStage = "Emerging", AvgMarginPct = 41, EntryBarrier = "Cao" },

        // HEALTHCARE (4)
        new() { Code = "TELEMEDICINE", SectorCode = "HEALTHCARE", Name = "Y tế Từ xa & Hồ sơ Sức khỏe Số", Description = "Khám chữa bệnh trực tuyến, theo dõi chỉ số sinh tồn bằng IoT.", CapitalIntensity = "Trung bình", PolicySensitivity = 64, AutomationRiskPct = 20, MaturityStage = "Emerging", AvgMarginPct = 33, EntryBarrier = "Trung bình" },
        new() { Code = "BIOPHARMA", SectorCode = "HEALTHCARE", Name = "Dược phẩm Sinh học & Vaccine", Description = "Sản xuất thuốc sinh học thế hệ mới và nguyên liệu dược nội địa.", CapitalIntensity = "Cao", PolicySensitivity = 75, AutomationRiskPct = 17, MaturityStage = "Growing", AvgMarginPct = 37, EntryBarrier = "Cao" },
        new() { Code = "MEDTECH_DEVICES", SectorCode = "HEALTHCARE", Name = "Thiết bị Y tế Chẩn đoán AI", Description = "Thiết bị hình ảnh y khoa tích hợp AI và robot phẫu thuật.", CapitalIntensity = "Cao", PolicySensitivity = 68, AutomationRiskPct = 16, MaturityStage = "Growing", AvgMarginPct = 35, EntryBarrier = "Cao" },
        new() { Code = "ELDERLY_CARE", SectorCode = "HEALTHCARE", Name = "Kinh tế Bạc & Chăm sóc Người cao tuổi", Description = "Dịch vụ dưỡng lão, phục hồi chức năng và y tế gia đình.", CapitalIntensity = "Trung bình", PolicySensitivity = 58, AutomationRiskPct = 12, MaturityStage = "Emerging", AvgMarginPct = 27, EntryBarrier = "Trung bình" },

        // ENERGY (3)
        new() { Code = "SOLAR_WIND", SectorCode = "ENERGY", Name = "Điện gió Ngoài khơi & Mặt trời", Description = "Năng lượng tái tạo kết hợp hợp đồng mua bán điện trực tiếp (DPPA).", CapitalIntensity = "Rất cao", PolicySensitivity = 88, AutomationRiskPct = 14, MaturityStage = "Growing", AvgMarginPct = 26, EntryBarrier = "Cao" },
        new() { Code = "EV_BATTERY_STORAGE", SectorCode = "ENERGY", Name = "Pin Lưu trữ BESS & Hạ tầng Xe điện", Description = "Hệ thống pin tích trữ lưới điện, trạm sạc nhanh và pin thể rắn.", CapitalIntensity = "Rất cao", PolicySensitivity = 82, AutomationRiskPct = 18, MaturityStage = "Emerging", AvgMarginPct = 25, EntryBarrier = "Cao" },
        new() { Code = "CARBON_CREDITS", SectorCode = "ENERGY", Name = "Thị trường Tín chỉ Carbon & ESG", Description = "Đo kiểm phát thải, giao dịch tín chỉ carbon rừng và công nghiệp.", CapitalIntensity = "Thấp", PolicySensitivity = 84, AutomationRiskPct = 24, MaturityStage = "Emerging", AvgMarginPct = 44, EntryBarrier = "Trung bình" },

        // SERVICES (4)
        new() { Code = "CROSSBORDER_ECOM", SectorCode = "SERVICES", Name = "Thương mại Điện tử Xuyên biên giới", Description = "Xuất khẩu B2C/B2B trực tiếp qua sàn toàn cầu và kho ngoại quan.", CapitalIntensity = "Thấp", PolicySensitivity = 54, AutomationRiskPct = 28, MaturityStage = "Growing", AvgMarginPct = 24, EntryBarrier = "Thấp" },
        new() { Code = "SMART_COLD_LOGISTICS", SectorCode = "SERVICES", Name = "Logistics Thông minh & Chuỗi Lạnh", Description = "Kho vận tự động, vận tải đa phương thức và chuỗi lạnh nông sản/dược.", CapitalIntensity = "Cao", PolicySensitivity = 72, AutomationRiskPct = 21, MaturityStage = "Growing", AvgMarginPct = 27, EntryBarrier = "Trung bình" },
        new() { Code = "EDTECH", SectorCode = "SERVICES", Name = "Giáo dục Số & Đào tạo Kỹ năng AI", Description = "Nền tảng đào tạo nghề công nghệ cao, bán dẫn và kỹ năng số.", CapitalIntensity = "Thấp", PolicySensitivity = 48, AutomationRiskPct = 25, MaturityStage = "Growing", AvgMarginPct = 38, EntryBarrier = "Thấp" },
        new() { Code = "EXPERIENCE_TOURISM", SectorCode = "SERVICES", Name = "Du lịch Trải nghiệm & MICE", Description = "Du lịch nghỉ dưỡng xanh, hội nghị quốc tế và dịch vụ văn hóa.", CapitalIntensity = "Trung bình", PolicySensitivity = 55, AutomationRiskPct = 11, MaturityStage = "Growing", AvgMarginPct = 29, EntryBarrier = "Trung bình" },

        // INDUSTRY (3)
        new() { Code = "INDUSTRIAL_ROBOTICS", SectorCode = "INDUSTRY", Name = "Robotics & Tự động hóa Nhà máy", Description = "Cánh tay robot, dây chuyền thông minh trong ô tô và điện tử.", CapitalIntensity = "Cao", PolicySensitivity = 62, AutomationRiskPct = 10, MaturityStage = "Emerging", AvgMarginPct = 31, EntryBarrier = "Cao" },
        new() { Code = "PRECISION_CNC", SectorCode = "INDUSTRY", Name = "Cơ khí Chính xác & Khuôn mẫu", Description = "Gia công linh kiện hàng không, y tế và công nghiệp phụ trợ.", CapitalIntensity = "Cao", PolicySensitivity = 58, AutomationRiskPct = 22, MaturityStage = "Growing", AvgMarginPct = 23, EntryBarrier = "Trung bình" },
        new() { Code = "ELECTRONICS_ASSEMBLY", SectorCode = "INDUSTRY", Name = "Lắp ráp Điện tử Truyền thống", Description = "Gia công lắp ráp thâm dụng lao động giá trị gia tăng thấp.", CapitalIntensity = "Trung bình", PolicySensitivity = 60, AutomationRiskPct = 58, MaturityStage = "Declining", AvgMarginPct = 11, EntryBarrier = "Trung bình" },

        // AGRICULTURE (2)
        new() { Code = "AGRITECH_PRECISION", SectorCode = "AGRICULTURE", Name = "Nông nghiệp Chính xác & Drone", Description = "Cảm biến IoT đất, drone canh tác, truy xuất nguồn gốc carbon thấp.", CapitalIntensity = "Trung bình", PolicySensitivity = 64, AutomationRiskPct = 16, MaturityStage = "Emerging", AvgMarginPct = 26, EntryBarrier = "Trung bình" },
        new() { Code = "SEAFOOD_EXPORT", SectorCode = "AGRICULTURE", Name = "Thủy sản Chế biến Sâu Xuất khẩu", Description = "Nuôi trồng tuần hoàn chuẩn ASC/MSC và chế biến giá trị gia tăng.", CapitalIntensity = "Trung bình", PolicySensitivity = 60, AutomationRiskPct = 24, MaturityStage = "Growing", AvgMarginPct = 19, EntryBarrier = "Trung bình" }
        };

        list.AddRange(EconomicCompletenessSeeder.BuildAdditionalSubIndustries());
        return list;
    }

    private static List<SubIndustryMetric> BuildSubIndustryMetrics()
    {
        var list = new List<SubIndustryMetric>();
        var geos = new[] { "VN", "US", "CN", "DE", "JP", "SG" };
        var years = new[] { 2024, 2026, 2030, 2036 };
        var subs = BuildSubIndustries();

        foreach (var geo in geos)
        {
            bool isVn = geo == "VN";
            foreach (var yr in years)
            {
                foreach (var s in subs)
                {
                    double score = 62;
                    double globalScore = 76;
                    double policy = 25;
                    double growth = 7.5;
                    string localNote = "Thị trường mở rộng ổn định theo cung cầu.";
                    string risk = "Thấp";
                    string rec = "THEO DÕI";
                    string rationale;

                    if (s.Code == "CRYPTO_WEB3")
                    {
                        // Nguyên tắc cốt lõi: đi theo kinh tế thế giới, KHÔNG loại bỏ vội vì luật nội địa
                        score = 64;
                        globalScore = 68;
                        policy = 15;
                        growth = 11.2;
                        localNote = isVn
                            ? "Chưa đánh giá vội theo độ trễ luật nội địa — theo dõi xu hướng thể chế hóa & RWA Tokenization toàn cầu (Mỹ, EU MiCA, Singapore, UAE)."
                            : "Đang thể chế hóa khung ETF/Stablecoin/RWA tại các trung tâm tài chính lớn.";
                        risk = "Trung bình";
                        rec = "THEO DÕI TOÀN CẦU";
                        rationale = "Kinh tế thế giới đang chuyển dịch từ đầu cơ thuần túy sang Tokenization tài sản thực (RWA) và thanh toán xuyên biên giới; cần theo dõi cởi mở theo nhịp độ quốc tế thay vì đóng khung theo luật hiện tại.";
                    }
                    else if (s.Code == "ELECTRONICS_ASSEMBLY")
                    {
                        score = 38;
                        globalScore = 36;
                        policy = -15;
                        growth = 2.1;
                        localNote = "Biên lợi nhuận mỏng, chịu áp lực chuyển đổi lên chuỗi giá trị cao.";
                        risk = "Cao";
                        rec = "TRÁNH / CHUYỂN ĐỔI";
                        rationale = "Gia công lắp ráp đơn thuần bị cạnh tranh chi phí và tự động hóa thay thế toàn cầu; cần chuyển dịch lên Bán dẫn hoặc Cơ khí chính xác.";
                    }
                    else if (isVn && s.Code is "INFRASTRUCTURE_HIGHWAY" or "INDUSTRIAL_PARKS" or "GREEN_MATERIALS" or "SMART_COLD_LOGISTICS" or "SEMICONDUCTOR" or "AI_AUTOMATION" or "SUPPLY_CHAIN_FINANCE" or "SOLAR_WIND" or "PORT_ICD_3PL" or "MARITIME_SHIPPING" or "RAIL_FREIGHT")
                    {
                        score = s.Code switch
                        {
                            "SEMICONDUCTOR" => 93,
                            "AI_AUTOMATION" => 91,
                            "SMART_COLD_LOGISTICS" => 89,
                            "INDUSTRIAL_PARKS" => 88,
                            "INFRASTRUCTURE_HIGHWAY" => 87,
                            "GREEN_MATERIALS" => 85,
                            "SUPPLY_CHAIN_FINANCE" => 84,
                            _ => 82
                        };
                        globalScore = score + 2;
                        policy = 80;
                        growth = yr >= 2030 ? 14.5 : 11.8;
                        localNote = "Hưởng lợi kép từ giải ngân đầu tư công và làn sóng FDI công nghệ cao.";
                        risk = "Thấp";
                        rec = "NÊN ĐẦU TƯ";
                        rationale = $"Cộng hưởng mạnh giữa xu thế toàn cầu và động lực hạ tầng/công nghiệp Việt Nam giai đoạn {yr}.";
                    }
                    else if (s.Code is "AI_AUTOMATION" or "SEMICONDUCTOR" or "EV_BATTERY_STORAGE" or "CARBON_CREDITS" or "CLOUD_CYBER" or "BIOPHARMA" or "CRITICAL_MINERALS" or "AEROSPACE_DEFENSE" or "NUCLEAR_HYDROGEN" or "MARITIME_SHIPPING" or "AVIATION_AIRCARGO")
                    {
                        score = 86;
                        globalScore = 90;
                        policy = 70;
                        growth = 13.0;
                        localNote = "Động lực tăng trưởng toàn cầu giai đoạn 2026–2036.";
                        risk = "Thấp";
                        rec = "NÊN ĐẦU TƯ";
                        rationale = $"Trụ cột cạnh tranh công nghệ và chuyển đổi xanh toàn cầu tại {geo}.";
                    }
                    else
                    {
                        score = s.MaturityStage == "Emerging" ? 76 : 66;
                        globalScore = score + 4;
                        policy = 35;
                        growth = s.MaturityStage == "Emerging" ? 10.4 : 6.8;
                        localNote = "Tăng trưởng ổn định theo mở rộng dịch vụ và tiêu dùng.";
                        risk = "Thấp";
                        rec = score >= 74 ? "NÊN ĐẦU TƯ" : "THEO DÕI";
                        rationale = $"Tăng trưởng tích cực theo xu hướng dịch vụ hóa và số hóa ({s.Name}).";
                    }

                    list.Add(new SubIndustryMetric
                    {
                        GeoCode = geo,
                        SubIndustryCode = s.Code,
                        Year = yr,
                        GrowthRatePct = Math.Round(growth, 2),
                        InvestmentScore = Math.Round(score, 1),
                        GlobalTrajectoryScore = Math.Round(Math.Clamp(globalScore, 10, 99), 1),
                        PolicySupportScore = Math.Round(policy, 1),
                        LocalMaturityNote = localNote,
                        CrowdingOutRisk = risk,
                        Recommendation = rec,
                        Rationale = rationale
                    });
                }
            }
        }

        return list;
    }

    private static List<IndustryTransition> BuildIndustryTransitions() => new()
    {
        // Việt Nam (7)
        new()
        {
            GeoCode = "VN", FromYear = 2015, ToYear = 2036,
            FromSectorCode = "ECONOMY", FromSubIndustryCode = null, FromIndustryName = "Tài chính Tín dụng Phân mảnh & Trung gian Giấy",
            ToSectorCode = "ECONOMY", ToSubIndustryCode = "SUPPLY_CHAIN_FINANCE", ToIndustryName = "Tài chính Chuỗi cung ứng Số & Hạ tầng Vốn KCN",
            SubstitutionType = "Định hướng chính sách", CapitalShiftPct = 76.0, WorkforceShiftPct = 44.0,
            Mechanism = "Chuyển dịch tín dụng từ cho vay truyền thống dựa trên tài sản đảm bảo bất động sản sang tài trợ chuỗi cung ứng B2B, bao thanh toán điện tử và hạ tầng khu công nghiệp.",
            EvidenceTitle = "World Bank Vietnam Economic Update (Taking Stock)",
            EvidenceUrl = "https://www.worldbank.org/en/country/vietnam",
            FutureActionAdvice = "Phát triển nền tảng tài chính chuỗi cung ứng gắn với dữ liệu hóa đơn điện tử và xuất khẩu."
        },
        new()
        {
            GeoCode = "VN", FromYear = 2020, ToYear = 2036,
            FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY", FromIndustryName = "Gia công Lắp ráp Thâm dụng Lao động",
            ToSectorCode = "SCIENCE", ToSubIndustryCode = "SEMICONDUCTOR", ToIndustryName = "Đóng gói Kiểm thử Bán dẫn & AI",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 68.0, WorkforceShiftPct = 51.0,
            Mechanism = "Chi phí nhân công tăng và nhu cầu chuỗi cung ứng chip toàn cầu thúc đẩy dịch chuyển từ lắp ráp đơn giản sang thiết kế vi mạch, đóng gói ATP và tự động hóa AI.",
            EvidenceTitle = "OECD Economic Surveys: Viet Nam",
            EvidenceUrl = "https://www.oecd.org/en/topics/sub-issues/economic-surveys/viet-nam-economic-snapshot.html",
            FutureActionAdvice = "Đầu tư đào tạo kỹ sư vi mạch, phần mềm nhúng AI và chuỗi phụ trợ cơ khí chính xác."
        },
        new()
        {
            GeoCode = "VN", FromYear = 2018, ToYear = 2035,
            FromSectorCode = "ENERGY", FromSubIndustryCode = null, FromIndustryName = "Nhiệt điện Than Truyền thống",
            ToSectorCode = "ENERGY", ToSubIndustryCode = "SOLAR_WIND", ToIndustryName = "Điện gió Ngoài khơi, Lưu trữ BESS & Tín chỉ Carbon",
            SubstitutionType = "Chuyển đổi xanh", CapitalShiftPct = 74.0, WorkforceShiftPct = 46.5,
            Mechanism = "Cơ chế chuyển dịch năng lượng công bằng (JETP) và Quy hoạch điện VIII cắt giảm dần điện than mới, thay thế bằng điện gió ngoài khơi, DPPA và thị trường tín chỉ carbon.",
            EvidenceTitle = "IEA Viet Nam Energy Profile & JETP",
            EvidenceUrl = "https://www.iea.org/countries/viet-nam",
            FutureActionAdvice = "Tham gia chuỗi cung ứng cơ khí điện gió, lưu trữ pin BESS và tư vấn kiểm kê khí nhà kính ESG."
        },
        new()
        {
            GeoCode = "VN", FromYear = 2016, ToYear = 2032,
            FromSectorCode = "SERVICES", FromSubIndustryCode = null, FromIndustryName = "Bán lẻ Truyền thống & Kho bãi Thủ công",
            ToSectorCode = "SERVICES", ToSubIndustryCode = "SMART_COLD_LOGISTICS", ToIndustryName = "TMĐT Xuyên biên giới & Logistics Chuỗi lạnh",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 71.0, WorkforceShiftPct = 58.0,
            Mechanism = "Hệ thống cao tốc mới và cảng nước sâu kết hợp sàn TMĐT biến mô hình phân phối nhiều tầng thành logistics chuỗi lạnh tự động và xuất khẩu trực tiếp.",
            EvidenceTitle = "UNCTAD Digital Economy & Trade Report",
            EvidenceUrl = "https://unctad.org/topic/ecommerce-and-digital-economy",
            FutureActionAdvice = "Đầu tư kho lạnh đạt chuẩn gần vùng nguyên liệu ĐBSCL, cảng Hải Phòng và Cát Lái."
        },
        new()
        {
            GeoCode = "VN", FromYear = 2022, ToYear = 2036,
            FromSectorCode = "CONSTRUCTION", FromSubIndustryCode = null, FromIndustryName = "Vật liệu Xây dựng Phát thải cao",
            ToSectorCode = "CONSTRUCTION", ToSubIndustryCode = "GREEN_MATERIALS", ToIndustryName = "Vật liệu Xanh & Hạ tầng Cao tốc/Metro",
            SubstitutionType = "Định hướng chính sách", CapitalShiftPct = 66.5, WorkforceShiftPct = 39.0,
            Mechanism = "Giải ngân đầu tư công cao tốc Bắc-Nam, sân bay Long Thành và tiêu chuẩn CBAM châu Âu buộc ngành vật liệu chuyển sang thép xanh, xi măng ít phát thải.",
            EvidenceTitle = "World Bank Infrastructure & Decarbonization",
            EvidenceUrl = "https://www.worldbank.org/en/topic/transport",
            FutureActionAdvice = "Cung ứng vật liệu xanh, bê tông đúc sẵn và giải pháp BIM cho dự án hạ tầng công."
        },
        new()
        {
            GeoCode = "VN", FromYear = 1986, ToYear = 2026,
            FromSectorCode = "AGRICULTURE", FromSubIndustryCode = null, FromIndustryName = "Canh tác Nông nghiệp Tự cấp Phân mảnh",
            ToSectorCode = "AGRICULTURE", ToSubIndustryCode = "AGRITECH_PRECISION", ToIndustryName = "Nông nghiệp Chính xác & Thủy sản Xuất khẩu Sâu",
            SubstitutionType = "Chuyển dịch chuỗi cung ứng", CapitalShiftPct = 62.0, WorkforceShiftPct = 49.0,
            Mechanism = "Từ Đổi mới 1986 tới nay, lao động rời ruộng manh mún sang nông nghiệp hàng hóa ứng dụng drone, truy xuất nguồn gốc và chế biến xuất khẩu.",
            EvidenceTitle = "Cục Thống kê Việt Nam (NSO / GSO)",
            EvidenceUrl = "https://www.nso.gov.vn/",
            FutureActionAdvice = "Chuẩn hóa vùng nguyên liệu phát thải thấp để giữ thị phần xuất khẩu EU/Mỹ."
        },
        new()
        {
            GeoCode = "VN", FromYear = 2020, ToYear = 2036,
            FromSectorCode = "HEALTHCARE", FromSubIndustryCode = null, FromIndustryName = "Phòng khám Thủ công Ghi chép Giấy",
            ToSectorCode = "HEALTHCARE", ToSubIndustryCode = "TELEMEDICINE", ToIndustryName = "Y tế Từ xa, AI Chẩn đoán & Kinh tế Bạc",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 59.0, WorkforceShiftPct = 37.0,
            Mechanism = "Già hóa dân số nhanh và bệnh án điện tử quốc gia thúc đẩy bùng nổ dịch vụ y tế từ xa, chăm sóc người cao tuổi và thiết bị chẩn đoán AI.",
            EvidenceTitle = "WHO Digital Health Strategy",
            EvidenceUrl = "https://www.who.int/health-topics/digital-health",
            FutureActionAdvice = "Phát triển phòng khám kết hợp Telemedicine và dịch vụ chăm sóc sức khỏe tại nhà."
        },

        // Hoa Kỳ (4)
        new()
        {
            GeoCode = "US", FromYear = 2015, ToYear = 2036,
            FromSectorCode = "SERVICES", FromSubIndustryCode = null, FromIndustryName = "Phần mềm SaaS Thuần thủ công & BPO",
            ToSectorCode = "SCIENCE", ToSubIndustryCode = "AI_AUTOMATION", ToIndustryName = "AI Tác nhân & Tự động hóa Doanh nghiệp",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 84.0, WorkforceShiftPct = 53.0,
            Mechanism = "AI tạo sinh và AI Agents thay thế quy trình nhập liệu, CSKH tuyến 1 và lập trình cơ bản, tái phân bổ vốn sang hạ tầng điện toán AI.",
            EvidenceTitle = "WEF Future of Jobs Report",
            EvidenceUrl = "https://www.weforum.org/publications/the-future-of-jobs-report-2025/",
            FutureActionAdvice = "Chuyển dịch mô hình kinh doanh sang tích hợp AI tự chủ và bảo mật dữ liệu đám mây."
        },
        new()
        {
            GeoCode = "US", FromYear = 2020, ToYear = 2035,
            FromSectorCode = "INDUSTRY", FromSubIndustryCode = null, FromIndustryName = "Sản xuất Phụ thuộc Chuỗi ngoài khơi đơn lẻ",
            ToSectorCode = "SCIENCE", ToSubIndustryCode = "SEMICONDUCTOR", ToIndustryName = "Bán dẫn Nội địa (CHIPS Act) & Robotics",
            SubstitutionType = "Chuyển dịch chuỗi cung ứng", CapitalShiftPct = 77.0, WorkforceShiftPct = 41.0,
            Mechanism = "Đạo luật CHIPS và IRA kéo hàng trăm tỷ USD xây dựng nhà máy chip và pin nội địa kèm robot tự động.",
            EvidenceTitle = "IMF World Economic Outlook",
            EvidenceUrl = "https://www.imf.org/en/Publications/WEO",
            FutureActionAdvice = "Nắm bắt cơ hội cung ứng thiết bị phụ trợ và phần mềm vận hành nhà máy thông minh."
        },
        new()
        {
            GeoCode = "US", FromYear = 2010, ToYear = 2034,
            FromSectorCode = "ENERGY", FromSubIndustryCode = null, FromIndustryName = "Nhiệt điện Nhiên liệu Hóa thạch Cũ",
            ToSectorCode = "ENERGY", ToSubIndustryCode = "EV_BATTERY_STORAGE", ToIndustryName = "Lưu trữ Pin BESS & Điện sạch cho Data Center",
            SubstitutionType = "Chuyển đổi xanh", CapitalShiftPct = 73.0, WorkforceShiftPct = 44.0,
            Mechanism = "Nhu cầu điện khổng lồ từ trung tâm dữ liệu AI buộc các tập đoàn công nghệ ký hợp đồng điện sạch và pin lưu trữ quy mô lớn.",
            EvidenceTitle = "IEA Electricity & Data Centres Analysis",
            EvidenceUrl = "https://www.iea.org/energy-system/buildings/data-centres-and-data-transmission-networks",
            FutureActionAdvice = "Đầu tư vào hệ thống làm mát trung tâm dữ liệu và lưu trữ năng lượng."
        },
        new()
        {
            GeoCode = "US", FromYear = 1870, ToYear = 1945,
            FromSectorCode = "AGRICULTURE", FromSubIndustryCode = null, FromIndustryName = "Kinh tế Nông nghiệp & Thủ công Thế kỷ 19",
            ToSectorCode = "INDUSTRY", ToSubIndustryCode = null, ToIndustryName = "Công nghiệp Điện khí hóa & Dịch vụ Tài chính",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 82.0, WorkforceShiftPct = 65.0,
            Mechanism = "Điện khí hóa dây chuyền sản xuất hàng loạt và mạng lưới đường sắt giải phóng lao động nông nghiệp sang nhà máy và dịch vụ đô thị.",
            EvidenceTitle = "IMF Historical Structural Transformation",
            EvidenceUrl = "https://www.imf.org/en/Research",
            FutureActionAdvice = "Bài học lịch sử: Hạ tầng năng lượng + giao thông luôn đi trước một chu kỳ bùng nổ dịch vụ."
        },

        // Toàn cầu / Mỹ / Singapore: Tokenization & Tài chính Số (1)
        new()
        {
            GeoCode = "US", FromYear = 2022, ToYear = 2036,
            FromSectorCode = "ECONOMY", FromSubIndustryCode = null, FromIndustryName = "Thanh toán Liên ngân hàng Độ trễ cao (T+2)",
            ToSectorCode = "ECONOMY", ToSubIndustryCode = "CRYPTO_WEB3", ToIndustryName = "Tokenization Tài sản Thực (RWA) & Thanh toán Tức thời",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 64.0, WorkforceShiftPct = 35.0,
            Mechanism = "Các định chế tài chính toàn cầu (BlackRock, MAS Singapore, EU MiCA) thử nghiệm token hóa trái phiếu, quỹ tiền tệ và thanh toán xuyên biên giới gần như tức thời.",
            EvidenceTitle = "BIS Unified Ledger & Tokenisation Report",
            EvidenceUrl = "https://www.bis.org/publ/arpdf/ar2023e3.htm",
            FutureActionAdvice = "Theo dõi sát chuẩn RWA và thanh toán xuyên biên giới toàn cầu thay vì đánh giá cực đoan."
        },

        // Trung Quốc (3)
        new()
        {
            GeoCode = "CN", FromYear = 2018, ToYear = 2035,
            FromSectorCode = "CONSTRUCTION", FromSubIndustryCode = null, FromIndustryName = "Bất động sản Nhà ở Thừa cung truyền thống",
            ToSectorCode = "INDUSTRY", ToSubIndustryCode = "INDUSTRIAL_ROBOTICS", ToIndustryName = "Công nghiệp Robotics, Xe điện & Pin Lưu trữ",
            SubstitutionType = "Định hướng chính sách", CapitalShiftPct = 79.0, WorkforceShiftPct = 52.0,
            Mechanism = "Thu hẹp đòn bẩy bất động sản nhà ở, chuyển dòng vốn quốc gia sang 'Lực lượng sản xuất chất lượng mới': EV, pin, điện mặt trời và robot công nghiệp.",
            EvidenceTitle = "World Bank China Economic Update",
            EvidenceUrl = "https://www.worldbank.org/en/country/china/overview",
            FutureActionAdvice = "Cảnh giác cạnh tranh dư công suất từ Trung Quốc ở mảng lắp ráp; tận dụng linh kiện tự động hóa."
        },
        new()
        {
            GeoCode = "CN", FromYear = 2015, ToYear = 2032,
            FromSectorCode = "SERVICES", FromSubIndustryCode = null, FromIndustryName = "Thương mại Trung gian Truyền thống",
            ToSectorCode = "SERVICES", ToSubIndustryCode = "CROSSBORDER_ECOM", ToIndustryName = "TMĐT Xuyên biên giới & Thanh toán Số",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 75.0, WorkforceShiftPct = 56.0,
            Mechanism = "Nền tảng livestream và chuỗi cung ứng thẳng từ nhà máy thay thế kênh phân phối truyền thống.",
            EvidenceTitle = "UNCTAD World Investment Report",
            EvidenceUrl = "https://unctad.org/topic/investment/world-investment-report",
            FutureActionAdvice = "Xây dựng thương hiệu bản địa và chuỗi lạnh/dịch vụ hậu mãi để cạnh tranh với hàng xuyên biên giới."
        },
        new()
        {
            GeoCode = "CN", FromYear = 2021, ToYear = 2036,
            FromSectorCode = "ECONOMY", FromSubIndustryCode = null, FromIndustryName = "Thanh toán Tiền mặt & Ví Khép kín",
            ToSectorCode = "ECONOMY", ToSubIndustryCode = "DIGITAL_BANKING", ToIndustryName = "Tiền tệ Số Ngân hàng TW (e-CNY) & Thanh toán Mở",
            SubstitutionType = "Định hướng chính sách", CapitalShiftPct = 88.0, WorkforceShiftPct = 61.0,
            Mechanism = "Thúc đẩy hạ tầng thanh toán số chủ quyền e-CNY và tích hợp xuyên biên giới trong thanh toán thương mại.",
            EvidenceTitle = "BIS Annual Economic Report",
            EvidenceUrl = "https://www.bis.org/publ/arpdf/ar2024e.htm",
            FutureActionAdvice = "Chuẩn hóa giao thức thanh toán số tương thích liên thông ngân hàng."
        },

        // Đức & Châu Âu (3)
        new()
        {
            GeoCode = "DE", FromYear = 2020, ToYear = 2036,
            FromSectorCode = "INDUSTRY", FromSubIndustryCode = null, FromIndustryName = "Ô tô Động cơ Đốt trong Truyền thống",
            ToSectorCode = "ENERGY", ToSubIndustryCode = "EV_BATTERY_STORAGE", ToIndustryName = "Xe điện, Hydro Xanh & Cơ khí Chính xác 4.0",
            SubstitutionType = "Chuyển đổi xanh", CapitalShiftPct = 76.0, WorkforceShiftPct = 47.0,
            Mechanism = "Lộ trình giảm phát thải 2035 và cơ chế CBAM thúc đẩy chuyển đổi toàn bộ chuỗi cung ứng sang điện hóa và số hóa.",
            EvidenceTitle = "OECD Economic Surveys: Germany",
            EvidenceUrl = "https://www.oecd.org/en/countries/germany.html",
            FutureActionAdvice = "Doanh nghiệp xuất khẩu sang EU bắt buộc chuẩn hóa chứng chỉ phát thải CBAM."
        },
        new()
        {
            GeoCode = "DE", FromYear = 1760, ToYear = 1870,
            FromSectorCode = "AGRICULTURE", FromSubIndustryCode = null, FromIndustryName = "Thủ công Phường hội Trung cổ",
            ToSectorCode = "INDUSTRY", ToSubIndustryCode = null, ToIndustryName = "Cơ khí Hơi nước, Hóa chất & Đường sắt",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 80.0, WorkforceShiftPct = 62.0,
            Mechanism = "Cách mạng Công nghiệp thay thế sản xuất thủ công bằng nhà máy tập trung và dịch vụ tín dụng công nghiệp.",
            EvidenceTitle = "OECD Insights: Historical Growth",
            EvidenceUrl = "https://www.oecd.org/",
            FutureActionAdvice = "Công nghệ lõi luôn tái định hình toàn bộ bản đồ nghề nghiệp trong vòng 1–2 thế hệ."
        },
        new()
        {
            GeoCode = "DE", FromYear = 2022, ToYear = 2036,
            FromSectorCode = "ENERGY", FromSubIndustryCode = null, FromIndustryName = "Khí đốt Đường ống Phụ thuộc Đơn nguồn",
            ToSectorCode = "ENERGY", ToSubIndustryCode = "SOLAR_WIND", ToIndustryName = "Điện gió Biển Bắc & Lưới điện Thông minh",
            SubstitutionType = "Chuyển dịch chuỗi cung ứng", CapitalShiftPct = 72.0, WorkforceShiftPct = 38.0,
            Mechanism = "Cú sốc năng lượng 2022 buộc Đức đẩy nhanh REPowerEU, thay thế khí đốt nhập khẩu bằng năng lượng tái tạo và lưu trữ.",
            EvidenceTitle = "IEA Germany Energy Policy Review",
            EvidenceUrl = "https://www.iea.org/countries/germany",
            FutureActionAdvice = "Tăng cường đầu tư vào công nghệ lưới điện thông minh và tiết kiệm năng lượng công nghiệp."
        },

        // Nhật Bản & Singapore & ASEAN (3)
        new()
        {
            GeoCode = "JP", FromYear = 2015, ToYear = 2036,
            FromSectorCode = "SERVICES", FromSubIndustryCode = null, FromIndustryName = "Dịch vụ Thâm dụng Nhân lực Phổ thông",
            ToSectorCode = "HEALTHCARE", ToSubIndustryCode = "ELDERLY_CARE", ToIndustryName = "Kinh tế Bạc, Robot Chăm sóc & MedTech AI",
            SubstitutionType = "Thay thế công nghệ", CapitalShiftPct = 70.0, WorkforceShiftPct = 49.0,
            Mechanism = "Thiếu hụt lao động do già hóa buộc Nhật Bản đưa robot dịch vụ, cảm biến chăm sóc và công nghệ y sinh vào lấp khoảng trống nhân lực.",
            EvidenceTitle = "World Bank Japan Overview & Ageing Study",
            EvidenceUrl = "https://www.worldbank.org/en/country/japan",
            FutureActionAdvice = "Mô hình dịch vụ người cao tuổi Nhật Bản là bản xem trước cho Việt Nam giai đoạn 2030–2040."
        },
        new()
        {
            GeoCode = "SG", FromYear = 2020, ToYear = 2036,
            FromSectorCode = "SERVICES", FromSubIndustryCode = null, FromIndustryName = "Trung chuyển Hàng hóa Truyền thống",
            ToSectorCode = "ENERGY", ToSubIndustryCode = "CARBON_CREDITS", ToIndustryName = "Trung tâm Tài chính Xanh, RWA & Tín chỉ Carbon",
            SubstitutionType = "Chuyển đổi xanh", CapitalShiftPct = 76.0, WorkforceShiftPct = 45.0,
            Mechanism = "Singapore chuyển hóa vị thế trung tâm tài chính châu Á thành sàn giao dịch tín chỉ carbon, thử nghiệm Project Guardian (RWA) và cụm GPU AI.",
            EvidenceTitle = "IMF Singapore Article IV Consultation",
            EvidenceUrl = "https://www.imf.org/en/Countries/SGP",
            FutureActionAdvice = "Liên kết chuẩn ESG và thanh toán số chuẩn quốc tế với hub Singapore."
        },
        new()
        {
            GeoCode = "REG-SEA", FromYear = 2020, ToYear = 2036,
            FromSectorCode = "INDUSTRY", FromSubIndustryCode = "ELECTRONICS_ASSEMBLY", FromIndustryName = "Sản xuất Tập trung Đơn quốc gia",
            ToSectorCode = "CONSTRUCTION", ToSubIndustryCode = "INDUSTRIAL_PARKS", ToIndustryName = "Hệ sinh thái KCN Xanh & Bán dẫn ASEAN",
            SubstitutionType = "Chuyển dịch chuỗi cung ứng", CapitalShiftPct = 74.0, WorkforceShiftPct = 48.0,
            Mechanism = "Chiến lược China+1 biến hành lang Việt Nam - Malaysia - Indonesia - Singapore thành cụm sản xuất bán dẫn, pin EV và kho vận liên kết.",
            EvidenceTitle = "UNCTAD ASEAN Investment Report",
            EvidenceUrl = "https://unctad.org/topic/investment",
            FutureActionAdvice = "Tối ưu chuỗi cung ứng đa điểm tại ASEAN để hưởng ưu đãi thuế quan RCEP/CPTPP."
        }
    };

    private static List<EconomicKnowledgeDoc> BuildKnowledgeDocs() => new()
    {
        new()
        {
            Title = "Chu kỳ Lịch sử: Từ Văn minh Thủy lợi Cổ đại đến Cách mạng Công nghiệp và Kỷ nguyên Số",
            DomainPillar = "Lịch sử & Chu kỳ", Era = "Cổ đại", YearRange = "-3000–2026", Year = 1760, GeoCode = "WORLD", SectorCode = "ECONOMY",
            FullNarrative = "Mỗi bước nhảy vọt kinh tế trong lịch sử 5000 năm đều bắt đầu từ thặng dư năng lượng và hạ tầng kết nối: thủy lợi sông Nile/Lưỡng Hà tạo ra thương mại và kế toán; Con đường Tơ lụa chuẩn hóa tiền tệ và dịch vụ bảo chứng; động cơ hơi nước và điện khí hóa giải phóng lao động nông nghiệp sang công nghiệp và dịch vụ đô thị; và kỷ nguyên AI biến tri thức thành đòn bẩy năng suất mới.",
            DemandDrivers = "Thặng dư lương thực cổ đại -> Đô thị hóa công nghiệp -> Nhu cầu dịch vụ tài chính, giáo dục và y tế quy mô lớn.",
            CapitalFlowMechanism = "Vốn luôn dịch chuyển từ lĩnh vực năng suất cận biên giảm dần sang nơi hạ tầng kết nối mới (đường thủy, đường sắt, lưới điện, cáp quang AI) mở rộng quy mô thị trường.",
            PolicyContext = "Thể chế bảo vệ quyền sở hữu, chuẩn hóa tiền tệ và đầu tư hạ tầng công cộng quyết định quốc gia nào bứt phá ở mỗi chu kỳ Kondratiev.",
            GlobalTrendSummary = "Tỷ trọng dịch vụ toàn cầu tăng từ <15% thời tiền công nghiệp lên >65% GDP tại các nền kinh tế phát triển.",
            AffectedSubIndustries = "Hạ tầng Giao thông, Tài chính Chuỗi cung ứng, AI Tác nhân & Tự động hóa",
            EmergingOpportunities = "Hạ tầng dữ liệu AI, năng lượng sạch và dịch vụ tri thức xuyên biên giới là trụ cột chu kỳ 2026–2036.",
            EvidenceSource = "OECD / Maddison Historical Statistics", EvidenceUrl = "https://www.oecd.org/"
        },
        new()
        {
            Title = "Tài chính Toàn cầu, Chuỗi cung ứng & Xu hướng Tokenization Tài sản Thực (RWA)",
            DomainPillar = "Kinh tế & Tài chính", Era = "Hiện đại", YearRange = "2020–2036", Year = 2026, GeoCode = "US", SectorCode = "ECONOMY",
            FullNarrative = "Hệ thống tài chính toàn cầu đang vận động trên hai đường ray song song: (1) Mở rộng tài chính chuỗi cung ứng số và thanh toán tức thời để phục vụ thương mại thực, và (2) Thể chế hóa tài sản số qua ETF, khung pháp lý EU MiCA, Singapore Project Guardian và Tokenization tài sản thực (RWA). Vì thế, không nên đánh giá vội mảng Tài sản số & Web3 chỉ qua độ trễ pháp lý cục bộ tại một quốc gia mà cần theo dõi sát dòng vốn tổ chức toàn cầu.",
            DemandDrivers = "Nhu cầu thanh toán xuyên biên giới 24/7 giảm chi phí T+2 và tài trợ vốn lưu động cho doanh nghiệp vừa và nhỏ.",
            CapitalFlowMechanism = "Các quỹ tổ chức phân bổ vốn song song vào hạ tầng thanh toán truyền thống nâng cấp (ISO 20022/CBDC) và các sản phẩm RWA được cấp phép.",
            PolicyContext = "Mỹ, EU (MiCA), Singapore (MAS) và UAE đã hình thành khung pháp lý thử nghiệm rõ ràng; nhiều nước đang phát triển giữ trạng thái quan sát/sandbox.",
            GlobalTrendSummary = "Thị trường tài chính số toàn cầu chuyển dịch trọng tâm từ đầu cơ thuần túy sang thanh toán ổn định giá và trái phiếu/quỹ token hóa.",
            AffectedSubIndustries = "Tài sản số, Tokenization & Web3, Tài chính Chuỗi cung ứng, Ngân hàng Số",
            EmergingOpportunities = "Hạ tầng thanh toán xuyên biên giới chuẩn tuân thủ, chấm điểm tín dụng B2B và quản lý tài sản số thể chế.",
            EvidenceSource = "Bank for International Settlements (BIS) & IMF", EvidenceUrl = "https://www.bis.org/publ/arpdf/ar2023e3.htm"
        },
        new()
        {
            Title = "Đầu tư công Hạ tầng Giao thông, Khu công nghiệp Sinh thái & Vật liệu Xanh",
            DomainPillar = "Hạ tầng & Công nghiệp", Era = "Hiện đại", YearRange = "2022–2036", Year = 2026, GeoCode = "VN", SectorCode = "CONSTRUCTION",
            FullNarrative = "Làn sóng tái định vị chuỗi cung ứng China+1 biến hạ tầng cảng nước sâu, cao tốc liên vùng và khu công nghiệp chuẩn xanh thành lợi thế cạnh tranh quyết định. Đồng thời, cơ chế điều chỉnh biên giới carbon (CBAM) của EU tạo áp lực buộc ngành thép, xi măng và xây dựng chuyển nhanh sang vật liệu phát thải thấp và cấu kiện đúc sẵn.",
            DemandDrivers = "Nhu cầu mặt bằng nhà xưởng sinh thái cho dòng vốn FDI điện tử, bán dẫn và cắt giảm chi phí logistics nội địa.",
            CapitalFlowMechanism = "Ngân sách đầu tư công làm vốn mồi dẫn dắt vốn tư nhân (PPP) và vốn FDI đổ vào các hành lang kinh tế trọng điểm.",
            PolicyContext = "Ưu tiên giải ngân cao tốc, sân bay, đường sắt và quy chuẩn khu công nghiệp sinh thái.",
            GlobalTrendSummary = "Công nghiệp chế tạo toàn cầu dịch chuyển sang mô hình nhà máy tự động hóa gần cảng biển và nguồn điện sạch.",
            AffectedSubIndustries = "Hạ tầng Giao thông & Cao tốc, Bất động sản Khu công nghiệp, Vật liệu Xây dựng Xanh, Robotics",
            EmergingOpportunities = "Bất động sản KCN gắn điện mặt trời áp mái, vật liệu xây dựng tuần hoàn và dịch vụ kỹ thuật BIM/EPC xanh.",
            EvidenceSource = "World Bank Vietnam Economic Update", EvidenceUrl = "https://www.worldbank.org/en/country/vietnam"
        },
        new()
        {
            Title = "Kỷ nguyên AI Tác nhân (Agentic AI), Bán dẫn Đóng gói & Trung tâm Dữ liệu Xanh",
            DomainPillar = "Công nghệ & AI", Era = "Tương lai 10 năm", YearRange = "2024–2036", Year = 2026, GeoCode = "WORLD", SectorCode = "SCIENCE",
            FullNarrative = "Trí tuệ nhân tạo chuyển từ mô hình hỏi đáp sang AI Tác nhân tự chủ thực thi quy trình doanh nghiệp, làm thay đổi sâu sắc cấu trúc ngành phần mềm SaaS, BPO và dịch vụ tri thức. Song song đó, cuộc đua chuỗi cung ứng bán dẫn mở ra cơ hội lớn ở khâu thiết kế vi mạch và đóng gói kiểm thử tiên tiến (ATP) tại các nền kinh tế mới nổi có lực lượng kỹ sư STEM mạnh.",
            DemandDrivers = "Doanh nghiệp toàn cầu cắt giảm chi phí vận hành, tự động hóa chăm sóc khách hàng, phân tích tài chính và y tế.",
            CapitalFlowMechanism = "Dòng vốn VC/PE và chi tiêu CapEx của Big Tech tập trung kỷ lục vào GPU, trung tâm dữ liệu làm mát lỏng và công cụ AI chuyên ngành.",
            PolicyContext = "Các quốc gia ban hành chiến lược quốc gia về bán dẫn, ưu đãi thuế R&D và quy định quản trị an toàn AI.",
            GlobalTrendSummary = "Năng suất lao động ngành dịch vụ tại các quốc gia ứng dụng AI sớm tăng nhanh hơn rõ rệt so với nhóm chậm chuyển đổi.",
            AffectedSubIndustries = "AI Tác nhân & Tự động hóa, Bán dẫn & Đóng gói Vi mạch, Điện toán Đám mây & An ninh mạng",
            EmergingOpportunities = "Phần mềm AI dọc theo ngành (Vertical AI), kiểm thử đóng gói chip ATP và bảo mật dữ liệu doanh nghiệp.",
            EvidenceSource = "World Economic Forum (WEF)", EvidenceUrl = "https://www.weforum.org/publications/the-future-of-jobs-report-2025/"
        },
        new()
        {
            Title = "Chuyển dịch Năng lượng Sạch, Lưu trữ BESS, Tín chỉ Carbon & Kinh tế Bạc Y tế",
            DomainPillar = "Năng lượng & Y tế", Era = "Tương lai 10 năm", YearRange = "2023–2036", Year = 2027, GeoCode = "WORLD", SectorCode = "ENERGY",
            FullNarrative = "Hai megatrend không thể đảo ngược giai đoạn 2026–2036 là khử carbon năng lượng (điện gió, mặt trời, pin lưu trữ BESS, thị trường tín chỉ carbon) và già hóa dân số nhanh tại Đông Á – Đông Nam Á – Châu Âu. Sự giao thoa này tạo ra hai trục tăng trưởng dài hạn ít phụ thuộc chu kỳ ngắn hạn: hạ tầng điện sạch cho trung tâm dữ liệu/xe điện và hệ sinh thái y tế từ xa – chăm sóc người cao tuổi.",
            DemandDrivers = "Cam kết Net Zero 2050 của tập đoàn đa quốc gia và tốc độ gia tăng nhanh nhóm dân số trên 60 tuổi.",
            CapitalFlowMechanism = "Quỹ tài chính xanh, trái phiếu chuyển đổi và chi tiêu y tế hộ gia đình mở rộng tỷ trọng đều đặn hàng năm.",
            PolicyContext = "Cơ chế mua bán điện trực tiếp (DPPA), sàn giao dịch tín chỉ carbon và chuẩn hóa hồ sơ sức khỏe điện tử.",
            GlobalTrendSummary = "Chi phí lưu trữ pin BESS giảm mạnh giúp năng lượng tái tạo đạt tính kinh tế vượt trội điện hóa thạch ở nhiều khu vực.",
            AffectedSubIndustries = "Điện gió Ngoài khơi & Mặt trời, Pin Lưu trữ BESS, Thị trường Tín chỉ Carbon, Y tế Từ xa, Kinh tế Bạc",
            EmergingOpportunities = "Dịch vụ kiểm toán ESG/Carbon, vận hành trạm sạc & BESS, và phòng khám Telemedicine kết hợp chăm sóc tại nhà.",
            EvidenceSource = "International Energy Agency (IEA) & WHO", EvidenceUrl = "https://www.iea.org/countries/viet-nam"
        },
        new()
        {
            Title = "Việt Nam & ASEAN (2026–2036): Bứt phá Chuỗi lạnh, Nông nghiệp Chính xác & Dịch vụ Tri thức",
            DomainPillar = "Việt Nam & ASEAN", Era = "Tương lai 10 năm", YearRange = "2026–2036", Year = 2026, GeoCode = "VN", SectorCode = "SERVICES",
            FullNarrative = "Giai đoạn 2026–2036 là cửa sổ nhân khẩu học và hạ tầng vàng cuối cùng để Việt Nam vượt bẫy thu nhập trung bình: hoàn thành mạng lưới cao tốc, sân bay Long Thành, cảng nước sâu và nâng tỷ trọng Ngành Dịch vụ giá trị cao vượt 52–55% GDP. Logistics chuỗi lạnh thông minh, thương mại điện tử xuyên biên giới, nông nghiệp chính xác phát thải thấp và xuất khẩu phần mềm AI là những mũi nhọn có khả năng lan tỏa trực tiếp tới cấp quận/phường đô thị.",
            DemandDrivers = "Sức mua tầng lớp trung lưu ASEAN mở rộng và nhu cầu nông sản/thủy sản truy xuất nguồn gốc xanh từ EU/Mỹ/Nhật.",
            CapitalFlowMechanism = "Kết hợp vốn FDI khu vực ASEAN, tín dụng xanh và dòng kiều hối/vốn nội địa chảy vào dịch vụ đô thị và logistics.",
            PolicyContext = "Hiệp định CPTPP, RCEP, EVFTA mở rộng biên độ xuất khẩu hàng hóa & dịch vụ số xuyên biên giới.",
            GlobalTrendSummary = "ASEAN trở thành tâm điểm tăng trưởng nhanh nhất châu Á - Thái Bình Dương về thương mại số và dịch chuyển công nghiệp.",
            AffectedSubIndustries = "Logistics Thông minh & Chuỗi Lạnh, TMĐT Xuyên biên giới, Nông nghiệp Chính xác, Du lịch Trải nghiệm",
            EmergingOpportunities = "Kho lạnh tự động kết nối cảng, xuất khẩu nông sản carbon thấp và dịch vụ du lịch MICE/y tế chất lượng cao.",
            EvidenceSource = "UNCTAD & Tổng cục Thống kê (GSO)", EvidenceUrl = "https://unctad.org/topic/ecommerce-and-digital-economy"
        }
    };

    private static List<EmergingIndustrySignal> BuildEmergingSignals() => new()
    {
        new()
        {
            Name = "Hạ tầng Kiểm thử Bán dẫn & AI Tác nhân Doanh nghiệp",
            ParentSectorCode = "SCIENCE",
            TriggerKeywordsJson = "[\"Công nghệ & AI\", \"Bán dẫn ATP\", \"AI Tác nhân\"]",
            GeoCode = "VN", DetectedYear = 2026, MaturityStage = "Emerging", TenYearCagrPct = 18.4, ConfidenceScore = 93.0,
            ActionablePath = "Đầu tư vào dịch vụ kỹ thuật phần mềm nhúng, thiết kế vi mạch, điện toán đám mây nội địa và đào tạo kỹ sư AI/chip.",
            EvidenceUrl = "https://www.weforum.org/"
        },
        new()
        {
            Name = "Tài chính Xanh, Tín chỉ Carbon & Vật liệu Phát thải thấp",
            ParentSectorCode = "ENERGY",
            TriggerKeywordsJson = "[\"Năng lượng & Y tế\", \"CBAM EU\", \"DPPA\", \"Vật liệu Xanh\"]",
            GeoCode = "VN", DetectedYear = 2026, MaturityStage = "Emerging", TenYearCagrPct = 16.8, ConfidenceScore = 89.5,
            ActionablePath = "Xây dựng năng lực đo kiểm ESG, tư vấn chuyển đổi xanh cho nhà máy xuất khẩu và cung ứng vật liệu xây dựng xanh.",
            EvidenceUrl = "https://www.iea.org/countries/viet-nam"
        },
        new()
        {
            Name = "Logistics Chuỗi lạnh & Tài chính Chuỗi cung ứng B2B",
            ParentSectorCode = "SERVICES",
            TriggerKeywordsJson = "[\"Việt Nam & ASEAN\", \"Cao tốc Bắc-Nam\", \"Chuỗi lạnh\", \"SCF\"]",
            GeoCode = "VN", DetectedYear = 2026, MaturityStage = "Growing", TenYearCagrPct = 14.2, ConfidenceScore = 91.0,
            ActionablePath = "Phát triển kho lạnh thông minh tại các nút giao cao tốc - cảng biển kết nối tài trợ vốn lưu động số.",
            EvidenceUrl = "https://www.worldbank.org/en/country/vietnam"
        },
        new()
        {
            Name = "Tokenization Tài sản Thực (RWA) & Thanh toán Xuyên biên giới (Theo dõi Toàn cầu)",
            ParentSectorCode = "ECONOMY",
            TriggerKeywordsJson = "[\"Kinh tế & Tài chính\", \"BIS Unified Ledger\", \"EU MiCA\", \"MAS Project Guardian\"]",
            GeoCode = "WORLD", DetectedYear = 2026, MaturityStage = "Emerging", TenYearCagrPct = 15.6, ConfidenceScore = 82.0,
            ActionablePath = "Theo dõi sát chuẩn thể chế toàn cầu (Mỹ/EU/Singapore) về tài sản số hóa và thanh toán tức thời; không đánh giá vội theo độ trễ luật cục bộ.",
            EvidenceUrl = "https://www.bis.org/publ/arpdf/ar2023e3.htm"
        },
        new()
        {
            Name = "Kinh tế Bạc (Silver Economy) & Y tế Từ xa Tích hợp AI",
            ParentSectorCode = "HEALTHCARE",
            TriggerKeywordsJson = "[\"Năng lượng & Y tế\", \"Già hóa dân số\", \"Telemedicine\"]",
            GeoCode = "VN", DetectedYear = 2027, MaturityStage = "Emerging", TenYearCagrPct = 13.6, ConfidenceScore = 85.0,
            ActionablePath = "Đón đầu chu kỳ già hóa 2028–2036 bằng hệ sinh thái phòng khám số, theo dõi sức khỏe tại nhà và dưỡng lão chuẩn cao.",
            EvidenceUrl = "https://www.who.int/health-topics/digital-health"
        }
    };

    private static async Task SeedWatchlistRulesAsync(AppDbContext db)
    {
        if (await db.MacroWatchAlertRules.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;
        db.MacroWatchAlertRules.AddRange(
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-FX-USDVND",
                RuleName = "USD/VND Vượt Ngưỡng Phòng Hộ Nhập Khẩu",
                AssetOrMetricCode = "USD/VND",
                Category = "FX",
                Comparator = "GT",
                ThresholdValue = 25600,
                Unit = "VND",
                Severity = "Warning",
                IsEnabled = true,
                Notes = "Cảnh báo áp lực chi phí nhập khẩu linh kiện, máy móc & thanh toán USD.",
                CreatedAtUtc = now
            },
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-FX-CNYVND",
                RuleName = "CNY/VND Tăng Mạnh (Giá Vốn Nguồn Hàng 1688)",
                AssetOrMetricCode = "CNY/VND",
                Category = "FX",
                Comparator = "GT",
                ThresholdValue = 3500,
                Unit = "VND",
                Severity = "Critical",
                IsEnabled = true,
                Notes = "Kích hoạt kiểm tra giá vốn Dropship & chốt tỷ giá thanh toán RMB.",
                CreatedAtUtc = now
            },
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-OIL-BRENT",
                RuleName = "Dầu Brent Vượt Ngưỡng Lạm Phát Năng Lượng",
                AssetOrMetricCode = "BRENT_OIL",
                Category = "Commodity",
                Comparator = "GT",
                ThresholdValue = 82,
                Unit = "USD/thùng",
                Severity = "Warning",
                IsEnabled = true,
                Notes = "Tác động trực tiếp chi phí vận tải nội địa, nhựa, phân bón & điện.",
                CreatedAtUtc = now
            },
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-GOLD-XAU",
                RuleName = "Vàng Thế Giới (XAU) Kịch Trần Trú Ẩn Vĩ Mô",
                AssetOrMetricCode = "GOLD_XAU",
                Category = "Commodity",
                Comparator = "GTE",
                ThresholdValue = 2650,
                Unit = "USD/oz",
                Severity = "Info",
                IsEnabled = true,
                Notes = "Chỉ báo tâm lý phòng thủ toàn cầu & kỳ vọng nới lỏng tiền tệ.",
                CreatedAtUtc = now
            },
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-FREIGHT-TEU",
                RuleName = "Cước Container Đường Biển (FEU) Biến Động Mạnh",
                AssetOrMetricCode = "FREIGHT_TEU",
                Category = "Freight",
                Comparator = "GT",
                ThresholdValue = 3000,
                Unit = "USD/FEU",
                Severity = "Critical",
                IsEnabled = true,
                Notes = "Cảnh báo tắc nghẽn Biển Đỏ / kênh Suez & siết biên xuất khẩu.",
                CreatedAtUtc = now
            },
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-VN-SRV-GR",
                RuleName = "Tăng Trưởng Ngành Dịch Vụ VN Dưới Mục Tiêu",
                AssetOrMetricCode = "VN_SERVICES_GROWTH",
                Category = "Macro",
                Comparator = "LT",
                ThresholdValue = 6.0,
                Unit = "% YoY",
                Severity = "Warning",
                IsEnabled = true,
                Notes = "Theo dõi sức cầu tiêu dùng & dịch vụ xuất khẩu tại Việt Nam.",
                CreatedAtUtc = now
            },
            new MacroWatchAlertRule
            {
                RuleCode = "RULE-CRYPTO-BTC",
                RuleName = "Bitcoin Vượt Ngưỡng Thanh Khoản Web3 Toàn Cầu",
                AssetOrMetricCode = "BTC",
                Category = "FX",
                Comparator = "GT",
                ThresholdValue = 88000,
                Unit = "USD",
                Severity = "Info",
                IsEnabled = true,
                Notes = "Chỉ báo thanh khoản dòng tiền tài sản số & RWA toàn cầu.",
                CreatedAtUtc = now
            });

        await db.SaveChangesAsync();
    }

    private static async Task SeedPulseSubscriptionsAsync(AppDbContext db)
    {
        if (!await db.ReportPulseSubscriptions.AnyAsync())
        {
            var now = DateTime.UtcNow;
            var daily = PulseSchedule.Resolve("DAILY_0800", now);
            var weekly = PulseSchedule.Resolve("WEEKLY_MON_0800", now);
            var hourly = PulseSchedule.Resolve("HOURLY", now);

            var subs = new List<ReportPulseSubscription>
            {
                new()
                {
                    Code = "PULSE-DAILY-FX-VN",
                    Name = "Bản tin Sáng Tỷ giá & Dòng vốn VN",
                    Channel = "Email",
                    Recipient = "treasury@macroflowatlas.vn",
                    Frequency = daily.Frequency,
                    CronExpression = daily.CronExpression,
                    Timezone = daily.Timezone,
                    GeoScope = "VN",
                    IncludedMetricsCsv = "USD/VND,CNY/VND,VN_SERVICES_GROWTH",
                    IsEnabled = true,
                    LastSentAtUtc = now.AddHours(-12),
                    NextRunAtUtc = daily.NextRunAtUtc,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new()
                {
                    Code = "PULSE-HOURLY-FREIGHT-OIL",
                    Name = "Cảnh báo Nhanh Dầu Brent & Cước Container FEU",
                    Channel = "Telegram",
                    Recipient = "@macroflow_ops_desk",
                    Frequency = hourly.Frequency,
                    CronExpression = hourly.CronExpression,
                    Timezone = hourly.Timezone,
                    GeoScope = "WORLD",
                    IncludedMetricsCsv = "BRENT_OIL,FREIGHT_TEU,GOLD_XAU",
                    IsEnabled = true,
                    LastSentAtUtc = now.AddMinutes(-45),
                    NextRunAtUtc = hourly.NextRunAtUtc,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new()
                {
                    Code = "PULSE-WEEKLY-BOARD",
                    Name = "Tổng hợp Tuần Hành lang FDI & Dịch chuyển 2036",
                    Channel = "InApp",
                    Recipient = "ban-giam-doc@macroflowatlas.vn",
                    Frequency = weekly.Frequency,
                    CronExpression = weekly.CronExpression,
                    Timezone = weekly.Timezone,
                    GeoScope = "VN",
                    IncludedMetricsCsv = "USD/VND,CNY/VND,BRENT_OIL,GOLD_XAU,FREIGHT_TEU,VN_SERVICES_GROWTH",
                    IsEnabled = true,
                    LastSentAtUtc = now.AddDays(-3),
                    NextRunAtUtc = weekly.NextRunAtUtc,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                }
            };

            db.ReportPulseSubscriptions.AddRange(subs);
            await db.SaveChangesAsync();

            if (!await db.ScheduledDigests.AnyAsync())
            {
                db.ScheduledDigests.AddRange(
                    new ScheduledDigest
                    {
                        SubscriptionId = subs[0].Id,
                        SubscriptionCode = subs[0].Code,
                        SubscriptionName = subs[0].Name,
                        Channel = subs[0].Channel,
                        Recipient = subs[0].Recipient,
                        GeoScope = subs[0].GeoScope,
                        DigestHeadline = "BI Pulse · Tỷ giá USD/VND ổn định quanh 25,450 · CNY/VND 3,515",
                        SummaryText = "Bản tin sáng tự động: Theo dõi biên độ USD/VND, tỷ giá 1688 CNY/VND và tăng trưởng khu vực Dịch vụ Việt Nam.",
                        TriggeredAlertsCount = 1,
                        SnapshotJson = "{\"geoScope\":\"VN\",\"metrics\":[\"USD/VND\",\"CNY/VND\",\"VN_SERVICES_GROWTH\"]}",
                        DeliveryStatus = "Sent",
                        IsTest = false,
                        GeneratedAtUtc = now.AddHours(-12)
                    },
                    new ScheduledDigest
                    {
                        SubscriptionId = subs[1].Id,
                        SubscriptionCode = subs[1].Code,
                        SubscriptionName = subs[1].Name,
                        Channel = subs[1].Channel,
                        Recipient = subs[1].Recipient,
                        GeoScope = subs[1].GeoScope,
                        DigestHeadline = "BI Pulse · Cước Container FEU 3,180 USD · Brent 78.4 USD/thùng",
                        SummaryText = "Cảnh báo hàng giờ: Cước vận tải biển FEU vượt ngưỡng 3,000 USD, khuyến nghị khóa hợp đồng logistics kỳ hạn.",
                        TriggeredAlertsCount = 2,
                        SnapshotJson = "{\"geoScope\":\"WORLD\",\"metrics\":[\"BRENT_OIL\",\"FREIGHT_TEU\",\"GOLD_XAU\"]}",
                        DeliveryStatus = "Sent",
                        IsTest = false,
                        GeneratedAtUtc = now.AddMinutes(-45)
                    });
                await db.SaveChangesAsync();
            }
        }
    }
}
