using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Services;

public partial class IndustryLifecycleService
{
    private sealed record MaturedSeed(string Name, string SectorCode, double SharePct, double GrowthPct, double OutflowConversionPct, string ReplacedBy, string ReasonVi);
    private sealed record RisingSeed(string Name, string SectorCode, double SharePct, double GrowthPct, double InflowConversionPct, double GrossMarginPct, string ReasonVi, string EvidenceUrl);
    private sealed record EmergingSeed(string Name, string SectorCode, double BreakoutProbabilityPct, double ProjectedCagrPct, string CapitalTier, string ReplacesWhat, string ActionableOpportunityVi, string InvestmentVerdict, string EvidenceUrl);
    private sealed record DecliningSeed(string Name, string SectorCode, double SharePct, double DeclineRatePct, string AbsorbedBy, double AbsorptionRatePct, string ReasonVi);

    private sealed record CountryLifecycleProfile(
        string GeoCode,
        double BaseGdpUsdBn,
        double ConversionRatePct,
        double LaborShiftedPct,
        string TopRisingShort,
        double TopRisingGrowthPct,
        string TopEmergingName,
        string HeadlineVi,
        List<MaturedSeed> Matured,
        List<RisingSeed> Rising,
        List<EmergingSeed> Emerging,
        List<DecliningSeed> Declining
    );

    private static MaturedSeed M(string n, string s, double sh, double g, double outPct, string rep, string r) => new(n, s, sh, g, outPct, rep, r);
    private static RisingSeed R(string n, string s, double sh, double g, double inPct, double gm, string r, string u) => new(n, s, sh, g, inPct, gm, r, u);
    private static EmergingSeed E(string n, string s, double prob, double cagr, string tier, string rep, string opp, string v, string u) => new(n, s, prob, cagr, tier, rep, opp, v, u);
    private static DecliningSeed D(string n, string s, double sh, double dec, string abs, double absPct, string r) => new(n, s, sh, dec, abs, absPct, r);

    private static readonly Dictionary<string, CountryLifecycleProfile> Profiles = BuildProfiles();

    private static CountryLifecycleProfile GetProfile(string codeUpper, GeoNode node)
    {
        if (Profiles.TryGetValue(codeUpper, out var p)) return p;
        return BuildDynamicFallbackProfile(node);
    }

    private static CountryLifecycleProfile BuildDynamicFallbackProfile(GeoNode node) => new(
        node.Code, 250, 62.5, 34.0, "Kinh tế Số +15%", 15.2, "AI & Năng lượng Sạch",
        $"{node.Name} chuyển dịch từ khai khoáng/gia công truyền thống sang hạ tầng số và năng lượng sạch.",
        new()
        {
            M("Thương mại bán lẻ truyền thống", "SERVICES", 18.0, 2.1, 64.0, "Thương mại điện tử & Fintech", "Thị phần kênh vật lý bão hòa nhường chỗ cho thanh toán số."),
            M("Sản xuất thâm dụng lao động", "INDUSTRY", 15.5, 1.8, 69.0, "Tự động hóa công nghiệp", "Chi phí nhân công tăng thúc đẩy tự động hóa."),
            M("Nhiệt điện hóa thạch", "ENERGY", 12.0, -0.8, 72.0, "Điện mặt trời & Lưu trữ BESS", "Áp lực giảm phát thải toàn cầu."),
            M("Ngân hàng chi nhánh vật lý", "ECONOMY", 9.5, 2.4, 66.0, "Ngân hàng số & Ví điện tử", "Khách hàng chuyển hoàn toàn lên giao dịch di động.")
        },
        new()
        {
            R("Hạ tầng Số & Dịch vụ Đám mây", "SCIENCE", 12.5, 15.2, 74.0, 36.0, "Nhu cầu số hóa doanh nghiệp và chính phủ điện tử.", "https://www.worldbank.org/en/topic/digitaldevelopment"),
            R("Năng lượng Tái tạo & Lưới thông minh", "ENERGY", 11.0, 14.4, 71.0, 27.0, "Chi phí điện mặt trời giảm nhanh.", "https://www.iea.org/reports/world-energy-outlook-2024"),
            R("Fintech & Thanh toán Tức thì", "ECONOMY", 10.2, 16.0, 76.0, 31.0, "Tài chính toàn diện mở rộng nhanh.", "https://www.imf.org/en/Home"),
            R("Logistics Thông minh & Kho vận", "SERVICES", 11.4, 12.8, 68.0, 26.0, "Kết nối chuỗi cung ứng khu vực.", "https://www.worldbank.org/en/research/commodity-markets"),
            R("Nông nghiệp Chính xác & Chế biến Sâu", "AGRICULTURE", 9.8, 10.5, 63.0, 22.0, "Nâng cao giá trị xuất khẩu nông sản.", "https://www.fao.org/worldfoodsituation/csdb/en/")
        },
        new()
        {
            E("AI Tác nhân Doanh nghiệp (Agentic AI)", "SCIENCE", 86.0, 31.0, "Trung bình · SaaS", "Gia công quy trình thủ công", "Triển khai tự động hóa vận hành doanh nghiệp vừa và nhỏ.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
            E("Pin Lưu trữ Lưới điện (BESS) & Vi lưới", "ENERGY", 81.0, 24.5, "Cao · Hạ tầng", "Máy phát diesel dự phòng", "Cân bằng phụ tải năng lượng tái tạo.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
            E("Y tế Từ xa & Chẩn đoán AI", "HEALTHCARE", 78.0, 19.8, "Trung bình · HealthTech", "Khám ngoại trú quá tải", "Mở rộng tiếp cận y tế vùng xa.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
            E("Tín chỉ Carbon & Vật liệu Xanh", "ENERGY", 75.0, 22.0, "Thấp · ESG", "Vật liệu phát thải cao", "Đáp ứng tiêu chuẩn xuất khẩu CBAM.", "THEO DÕI", "https://www.worldbank.org/"),
            E("Tokenization Tài sản Thực (RWA) & Web3", "ECONOMY", 72.0, 25.0, "Thấp · Hạ tầng số", "Lưu ký tài sản chậm trễ", "Theo dõi thể chế hóa tài sản số chuẩn quốc tế.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm")
        },
        new()
        {
            D("Than đá & Nhiên liệu hóa thạch cũ", "ENERGY", 7.2, -5.4, "Năng lượng Tái tạo & BESS", 74.0, "Mất lợi thế chi phí trước điện mặt trời."),
            D("Gia công lắp ráp biên lợi nhuận thấp", "INDUSTRY", 8.5, -3.2, "Cơ khí chính xác & Robotics", 68.0, "Bị tự động hóa thay thế."),
            D("In ấn, bưu chính & giấy văn phòng", "SERVICES", 3.1, -6.8, "Hạ tầng Số & Đám mây", 82.0, "Chuyển đổi số toàn phần.")
        }
    );

    private static Dictionary<string, CountryLifecycleProfile> BuildProfiles()
    {
        var list = new List<CountryLifecycleProfile>
        {
            // 0. WORLD
            new("WORLD", 115000, 72.4, 41.2, "AI & Chip +31%", 31.4, "Agentic AI & Robot Hình người",
                "Kinh tế thế giới dịch chuyển mạnh từ nhiên liệu hóa thạch & lao động thủ công sang AI, Bán dẫn và Điện khí hóa.",
                new() {
                    M("Sản xuất Ô tô Động cơ Đốt trong (ICE)", "INDUSTRY", 14.2, 0.8, 76.0, "Xe điện EV & Pin thể rắn", "Thị phần xe xăng đạt đỉnh toàn cầu, dòng vốn R&D chuyển hoàn toàn sang nền tảng điện hóa."),
                    M("Nhiệt điện Than & Khai thác Hóa thạch Truyền thống", "ENERGY", 15.8, -1.2, 74.0, "Điện mặt trời, Gió ngoài khơi & BESS", "Chi phí LCOE tái tạo rẻ hơn nhiệt điện tại >85% khu vực."),
                    M("Phần mềm Doanh nghiệp On-Premise & Gia công IT Cơ bản", "SCIENCE", 11.4, 2.9, 81.0, "AI Tác nhân & Điện toán Đám mây", "SaaS truyền thống nhường chỗ cho mô hình AI tự chủ."),
                    M("Ngân hàng Bán lẻ Chi nhánh Vật lý", "ECONOMY", 12.6, 1.9, 68.0, "Fintech, Thanh toán Tức thì & RWA", "Tỷ lệ giao dịch số vượt 82% tại các đô thị lớn."),
                    M("Chuỗi Bán lẻ Siêu thị Đại trà", "SERVICES", 13.5, 2.4, 65.0, "Thương mại Điện tử Xuyên biên giới", "Bán lẻ trực tiếp D2C tối ưu hóa tồn kho bằng AI.")
                },
                new() {
                    R("Trí tuệ Nhân tạo (AI) & Hạ tầng Trung tâm Dữ liệu GPU", "SCIENCE", 9.8, 31.4, 84.0, 52.0, "Đầu tư Hyperscaler vượt 350 tỷ USD/năm kéo theo bùng nổ điện toán và làm mát.", "https://www.imf.org/en/Topics/Artificial-Intelligence"),
                    R("Bán dẫn Tiên tiến (<3nm), HBM & Đóng gói CoWoS", "SCIENCE", 7.6, 23.8, 81.0, 44.0, "Cơn khát chip AI và điện toán biên tái định hình địa chính trị công nghệ.", "https://www.worldbank.org/en/topic/digitaldevelopment"),
                    R("Xe điện (EV), Pin Lưu trữ LFP/BESS & Lưới Thông minh", "ENERGY", 8.9, 24.5, 79.0, 27.0, "Doanh số EV toàn cầu vượt 22% tổng xe mới và BESS bùng nổ 40%/năm.", "https://www.iea.org/reports/world-energy-outlook-2024"),
                    R("Dược phẩm Sinh học (GLP-1) & MedTech Chẩn đoán AI", "HEALTHCARE", 7.4, 15.6, 72.0, 41.0, "Liệu pháp chuyển hóa, miễn dịch và y học chính xác dẫn dắt y tế toàn cầu.", "https://www.who.int/"),
                    R("Logistics Tự động hóa & Chuỗi Lạnh Toàn cầu", "SERVICES", 8.2, 13.4, 70.0, 28.0, "Tái cấu trúc chuỗi cung ứng đa cực Nearshoring/Friendshoring.", "https://www.worldbank.org/en/publication/global-economic-prospects"),
                    R("Fintech Thanh toán Xuyên biên giới & Tài chính Nhúng", "ECONOMY", 8.5, 16.2, 75.0, 34.0, "Liên thông thanh toán tức thì giữa các ngân hàng trung ương.", "https://www.bis.org/")
                },
                new() {
                    E("AI Tác nhân Tự chủ (Agentic AI) & Physical AI", "SCIENCE", 94.0, 39.5, "Cao · Hạ tầng tính toán", "Quy trình tri thức & vận hành thủ công", "Đầu tư nền tảng điều phối tác nhân AI doanh nghiệp và phần mềm tự vận hành.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Robot Hình người (Humanoid) & Tự động hóa Nhà máy", "INDUSTRY", 88.0, 34.2, "Rất cao · Robotics", "Lao động lắp ráp lặp lại", "Cung ứng bộ truyền động chính xác, cảm biến lực và pin mật độ cao.", "NÊN ĐẦU TƯ", "https://www.oecd.org/"),
                    E("Lò phản ứng Hạt nhân Mô-đun Nhỏ (SMR) cho Data Center", "ENERGY", 84.0, 26.8, "Rất cao · Điện nền sạch", "Nhiệt điện khí & than dự phòng", "Chuỗi cơ khí áp lực cao và hạ tầng điện nền 24/7 cho cụm AI.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Pin Thể rắn (Solid-State) & Hydro Xanh Công nghiệp", "ENERGY", 82.0, 29.0, "Rất cao · Vật liệu mới", "Pin lithium lỏng & amoniac xám", "Mật độ năng lượng >450 Wh/kg cho hàng không và xe tải nặng.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Chỉnh sửa Gen CRISPR & Y học Trường thọ (Longevity)", "HEALTHCARE", 79.0, 23.5, "Cao · BioTech", "Điều trị triệu chứng mãn tính", "Liệu pháp gen cá thể hóa và sàng lọc ung thư sớm.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Tokenization Tài sản Thực (RWA) & Thanh toán Web3", "ECONOMY", 76.0, 27.4, "Trung bình · Hạ tầng tài chính", "Lưu ký chứng khoán T+2 & SWIFT chậm", "Theo dõi dòng vốn ETF tổ chức, Stablecoin chuẩn hóa & trái phiếu token hóa toàn cầu.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm")
                },
                new() {
                    D("Khai thác Than Nhiệt & Nhiệt điện Than Cũ", "ENERGY", 6.4, -6.2, "Điện tái tạo & Lưu trữ BESS", 78.0, "Đóng cửa sớm theo lộ trình Net Zero và mất tính cạnh tranh giá."),
                    D("Lắp ráp Điện tử Giá trị thấp Thâm dụng Lao động", "INDUSTRY", 5.8, -4.5, "Robotics & Đóng gói Bán dẫn", 74.0, "Chuyển sang dây chuyền tự động hoàn toàn."),
                    D("Dịch vụ Call Center & Nhập liệu Thủ công", "SERVICES", 4.1, -8.9, "AI Tác nhân & Chăm sóc Khách hàng Tự động", 85.0, "AI hội thoại thay thế 65–80% tác vụ lặp lại."),
                    D("Nhiên liệu Hóa thạch Đường bộ (Xăng/Diesel bán lẻ)", "ENERGY", 5.2, -3.8, "Hạ tầng Sạc nhanh & Xe điện", 71.0, "Tỷ lệ điện hóa đội xe tăng nhanh tại Trung Quốc, EU và ASEAN.")
                }),

            // 1. VIỆT NAM (VN)
            new("VN", 506, 68.4, 44.5, "Bán dẫn & AI +24%", 24.2, "Đóng gói Bán dẫn ATP & KCN Xanh",
                "Việt Nam bứt phá từ gia công lắp ráp/dệt may giá rẻ lên Bán dẫn, KCN sinh thái, AI phần mềm và Logistics cảng nước sâu.",
                new() {
                    M("Dệt may & Da giày Gia công CMT Truyền thống", "INDUSTRY", 13.5, 2.4, 71.0, "KCN Công nghệ cao & Dệt may Tuần hoàn", "Chi phí nhân công tăng & đơn hàng đòi hỏi chứng chỉ xanh."),
                    M("Lắp ráp Điện tử Phổ thông Biên mỏng", "INDUSTRY", 14.8, 3.1, 74.0, "Đóng gói Kiểm thử Chip (ATP) & PCB cao cấp", "Nâng cấp chuỗi giá trị từ lắp ráp vỏ/linh kiện sang bán dẫn."),
                    M("Bất động sản Nhà ở Đầu cơ Chu kỳ cũ", "CONSTRUCTION", 9.6, 1.5, 63.0, "BĐS Khu công nghiệp Xanh & Hạ tầng Cao tốc", "Tín dụng siết đầu cơ, nắn dòng vốn vào sản xuất và TOD."),
                    M("Nông nghiệp Quảng canh Xuất thô", "AGRICULTURE", 10.2, 2.2, 66.0, "Nông sản Chế biến sâu & Chuỗi lạnh Xuất khẩu", "Chuyển sang truy xuất nguồn gốc, sầu riêng/cà phê chất lượng cao."),
                    M("Bán lẻ Chợ Truyền thống Phân mảnh", "SERVICES", 11.0, 2.8, 69.0, "Thương mại Số, Ví điện tử & Chuỗi Lạnh", "Thanh toán QR và TMĐT tăng trưởng hai chữ số.")
                },
                new() {
                    R("Đóng gói Kiểm thử Bán dẫn (ATP) & Thiết kế Vi mạch", "SCIENCE", 7.8, 24.2, 82.0, 38.0, "Amkor, Hana Micron, Marvell, NVIDIA mở rộng cụm bán dẫn Bắc Ninh - Đà Nẵng - TP.HCM.", "https://www.worldbank.org/en/country/vietnam"),
                    R("Bất động sản Khu công nghiệp Sinh thái & Nhà xưởng Xây sẵn", "CONSTRUCTION", 11.2, 16.8, 79.0, 35.0, "Làn sóng FDI China+1 đổ mạnh vào Bắc Giang, Hải Phòng, Bình Dương, Long An.", "https://www.imf.org/en/Countries/VNM"),
                    R("Hạ tầng Giao thông Cao tốc Bắc-Nam, Sân bay Long Thành & Cảng Nước sâu", "CONSTRUCTION", 12.4, 15.4, 76.0, 18.0, "Giải ngân đầu tư công kỷ lục kéo theo logistics và vật liệu xanh.", "https://www.adb.org/countries/vietnam/main"),
                    R("Xuất khẩu Phần mềm AI, Cloud & Gia công Kỹ thuật số (FPT/Viettel)", "SERVICES", 9.1, 19.6, 77.0, 44.0, "Việt Nam đứng thứ 2 cung cấp dịch vụ CNTT cho Nhật Bản và mở rộng sang Mỹ/EU.", "https://www.weforum.org/"),
                    R("Logistics Thông minh, Chuỗi Lạnh & Thương mại Điện tử Xuyên biên giới", "SERVICES", 10.5, 16.5, 73.0, 28.0, "Cảng Cái Mép - Lạch Huyện kết nối trực tiếp tàu mẹ đi Mỹ/EU.", "https://www.worldbank.org/en/country/vietnam"),
                    R("Nông nghiệp Công nghệ cao & Thủy sản Tuần hoàn Xuất khẩu", "AGRICULTURE", 9.4, 12.8, 67.0, 23.0, "Sầu riêng, cà phê chế biến sâu và tôm chuẩn ASC chinh phục thị trường cao cấp.", "https://www.fao.org/")
                },
                new() {
                    E("Trung tâm Dữ liệu Xanh (Hyperscale Green DC) & Hạ tầng AI", "SCIENCE", 91.0, 29.4, "Rất cao · Hạ tầng số", "Lưu trữ máy chủ phân tán nhỏ lẻ", "Đón đầu Luật Công nghiệp Công nghệ số & cơ chế DPPA mua điện sạch trực tiếp.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/vietnam"),
                    E("Điện gió Ngoài khơi & Lưu trữ Pin BESS (PDP8)", "ENERGY", 87.0, 26.2, "Rất cao · Năng lượng sạch", "Nhiệt điện than nhập khẩu", "Cung ứng chân đế giàn khoan, cáp ngầm và hệ thống BESS cho KCN Net Zero.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Công nghiệp Phụ trợ Xe điện, Pin LFP & Đường sắt Tốc độ cao", "INDUSTRY", 85.0, 24.0, "Cao · Cơ khí chính xác", "Gia công phụ tùng xe máy xăng", "Tham gia chuỗi cung ứng khuôn mẫu, đúc nhôm và linh kiện đường sắt.", "NÊN ĐẦU TƯ", "https://www.adb.org/"),
                    E("Tín chỉ Carbon Rừng/Nông nghiệp & Vật liệu Xanh CBAM", "ENERGY", 80.0, 25.5, "Trung bình · ESG", "Sản xuất xi măng/thép phát thải cao", "Sàn giao dịch tín chỉ carbon thí điểm 2025–2028 giúp doanh nghiệp xuất khẩu sang EU.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Kinh tế Bạc, Du lịch Y tế & MedTech Chẩn đoán", "HEALTHCARE", 76.0, 18.4, "Trung bình · Dịch vụ y tế", "Y tế khám chữa bệnh truyền thống", "Phát triển bệnh viện thông minh và nghỉ dưỡng chăm sóc sức khỏe tại Đà Nẵng, Phú Quốc.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Tài sản Số, Tokenization (RWA) & Sandbox Fintech Quốc tế", "ECONOMY", 73.0, 26.0, "Thấp · Tài chính số", "Kênh huy động vốn ngoại bảng truyền thống", "Chính sách thận trọng tại nội địa nhưng cần theo dõi sát khung thử nghiệm IFC Đà Nẵng/TP.HCM & xu hướng RWA toàn cầu.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm")
                },
                new() {
                    D("Gia công Dệt may & Da giày Giá rẻ Thâm dụng Lao động", "INDUSTRY", 7.8, -4.6, "KCN Công nghệ cao & Thời trang bền vững", 72.0, "Chuyển dịch sang Bangladesh/Châu Phi hoặc tự động hóa nhà máy."),
                    D("Nhiệt điện Than Mới & Khai thác Than Lộ thiên", "ENERGY", 6.2, -5.1, "Điện khí LNG, Điện gió & BESS", 76.0, "Cam kết Net Zero 2050 và thiếu vốn tín dụng quốc tế cho điện than."),
                    D("Bán hàng Thô Chưa Qua Chế biến (Thủy sản/Nông sản)", "AGRICULTURE", 5.4, -3.4, "Chế biến sâu & Chuỗi lạnh Xuất khẩu", 74.0, "Biên lợi nhuận thấp và dễ bị rào cản kiểm dịch.")
                }),

            // 2. LIÊN BANG NGA (RU)
            new("RU", 2240, 76.2, 42.0, "Năng lượng Á-Âu & AI +18%", 18.5, "SMR Hạt nhân & AI Chủ quyền",
                "Nga tái định tuyến 100% hành lang năng lượng sang Trung Quốc/Ấn Độ, bùng nổ công nghiệp nội địa hóa, SPFS và hạt nhân SMR.",
                new() {
                    M("Xuất khẩu Khí đốt Đường ống hướng Tây Âu (Nord Stream)", "ENERGY", 11.4, -14.2, 86.0, "Hành lang Power of Siberia & LNG Bắc Cực sang Châu Á", "Đứt gãy thị trường EU buộc toàn bộ hạ tầng năng lượng chuyển hướng Đông."),
                    M("Lắp ráp Ô tô & Thiết bị Liên doanh Phương Tây", "INDUSTRY", 9.8, -6.5, 81.0, "Cơ khí Nội địa hóa & Liên doanh Trung Quốc", "Thay thế chuỗi cung ứng phụ tùng bằng sản xuất trong nước và nhập khẩu Á-Âu."),
                    M("Hệ thống Thanh toán SWIFT & Thẻ Quốc tế Truyền thống", "ECONOMY", 8.2, -9.4, 88.0, "Hệ thống SPFS, Mir & Thanh toán Đa tiền tệ CNY/RUB", "Chuyển sang thanh toán song phương đồng nội tệ và tài sản số B2B."),
                    M("Phần mềm Doanh nghiệp Nhập khẩu (SAP/Oracle/Microsoft)", "SCIENCE", 6.8, -8.1, 84.0, "Phần mềm Chủ quyền Nga & Cloud Nội địa", "Ngân sách nhà nước và tập đoàn lớn bắt buộc chuyển đổi sang nền tảng nội địa.")
                },
                new() {
                    R("Hành lang Năng lượng Á-Âu (Dầu Urals/ESPO & LNG sang CN/IN)", "ENERGY", 22.5, 18.5, 85.0, 39.0, "Trung Quốc và Ấn Độ hấp thụ phần lớn dầu khí xuất khẩu của Nga qua tuyến Siberia và hạm đội tàu chở dầu.", "https://www.iea.org/countries/russia"),
                    R("Cơ khí Chính xác, Robotics Công nghiệp & Thay thế Nhập khẩu", "INDUSTRY", 16.4, 16.2, 82.0, 29.0, "Đầu tư công quy mô lớn vào máy công cụ CNC, luyện kim và thiết bị khai khoáng.", "https://www.imf.org/en/Countries/RUS"),
                    R("Phần mềm Chủ quyền, An ninh mạng & AI Tiếng Nga (Yandex/Sber)", "SCIENCE", 9.8, 21.4, 83.0, 46.0, "Hệ sinh thái AI tạo sinh, điện toán đám mây và bảo mật độc lập phát triển nóng.", "https://www.worldbank.org/en/country/russia"),
                    R("Nông nghiệp Quy mô lớn & Xuất khẩu Lúa mì/Phân bón Toàn cầu", "AGRICULTURE", 10.6, 11.8, 74.0, 28.0, "Nga giữ vị thế số 1 xuất khẩu lúa mì và phân bón kali/nitơ sang Trung Đông, châu Phi, Nam Mỹ.", "https://www.fao.org/worldfoodsituation/csdb/en/"),
                    R("Logistics Hành lang Bắc-Nam (INSTC) & Tuyến Biển Bắc Cực (NSR)", "SERVICES", 9.4, 15.8, 77.0, 31.0, "Phát triển đội tàu phá băng hạt nhân và tuyến đường sắt kết nối Iran – Ấn Độ.", "https://www.imf.org/en/Countries/RUS")
                },
                new() {
                    E("Lò phản ứng Hạt nhân Mô-đun Nhỏ (SMR) & Xuất khẩu Điện Hạt nhân", "ENERGY", 91.0, 22.4, "Rất cao · Công nghệ lõi Rosatom", "Nhiệt điện khí cục bộ & phát điện vùng xa", "Cung ứng lò SMR nổi/cố định cho khai khoáng Bắc Cực, Trung Á và trung tâm tính toán.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/information-library/nuclear-fuel-cycle/nuclear-power-reactors/small-nuclear-power-reactors.aspx"),
                    E("Cụm Trung tâm Dữ liệu AI Giá điện Rẻ tại Siberia", "SCIENCE", 86.0, 26.8, "Cao · Điện nền + GPU", "Thuê hạ tầng đám mây nước ngoài", "Tận dụng thủy điện/hạt nhân chi phí thấp làm hub huấn luyện AI và tính toán.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/russia"),
                    E("Thanh toán Xuyên biên giới Crypto/CBDC Rúp Số B2B", "ECONOMY", 83.0, 28.5, "Trung bình · Tài chính số", "Thanh toán đại lý ngân hàng truyền thống", "Nga hợp pháp hóa khai thác crypto công nghiệp và thí điểm thanh toán B2B quốc tế.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Khai khoáng Đất hiếm, Titan, Niken & Pin Bắc Cực", "INDUSTRY", 79.0, 17.5, "Rất cao · Tài nguyên chiến lược", "Xuất khẩu quặng thô chưa tinh chế", "Chế biến sâu kim loại pin và hợp kim hàng không phục vụ thị trường châu Á.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/research/commodity-markets"),
                    E("Máy bay Dân dụng Nội địa & Drone Công nghiệp Bắc Cực", "INDUSTRY", 74.0, 19.2, "Rất cao · Hàng không", "Phụ thuộc đội bay nhập khẩu", "Phát triển vận tải hàng hóa vùng xa Siberia bằng UAV tầm xa.", "THEO DÕI", "https://www.imf.org/en/Countries/RUS")
                },
                new() {
                    D("Xuất khẩu Khí đốt Đường ống sang Tây Âu", "ENERGY", 4.5, -18.5, "LNG Bắc Cực & Đường ống sang Trung Quốc", 86.0, "Mất vĩnh viễn phần lớn thị phần đường ống EU."),
                    D("Bán lẻ Nhượng quyền Thương hiệu Phương Tây", "SERVICES", 5.2, -9.8, "Thương mại Điện tử Nội địa (Ozon/Wildberries)", 84.0, "Các nền tảng TMĐT nội địa chiếm lĩnh thị phần bán lẻ."),
                    D("Dịch vụ Tư vấn & Tài chính Liên thông Phương Tây", "ECONOMY", 3.4, -12.0, "Ngân hàng Số Nội địa & Trung tâm Tài chính Á-Âu", 79.0, "Tái cấu trúc hệ thống thanh toán và bảo hiểm hàng hải.")
                }),

            // 3. HOA KỲ (US)
            new("US", 30200, 74.8, 39.5, "AI & GPU +34%", 34.2, "Physical AI & Sinh học Tổng hợp",
                "Hoa Kỳ dẫn đầu làn sóng AI Tạo sinh, Tái công nghiệp hóa Bán dẫn CHIPS Act, Năng lượng Hạt nhân cho Data Center và ETF Tài sản số.",
                new() {
                    M("Phần mềm SaaS Truyền thống Chưa Tích hợp AI", "SCIENCE", 13.4, 3.2, 82.0, "AI Tác nhân & Nền tảng Cloud GPU", "Ngân sách CNTT doanh nghiệp chuyển ồ ạt sang AI Copilot và tự động hóa."),
                    M("Sản xuất Ô tô Xăng Truyền thống Detroit", "INDUSTRY", 8.6, 1.1, 71.0, "Xe Hybrid, EV & Phần mềm Xe tự hành", "Tái cấu trúc nhà máy theo đạo luật IRA."),
                    M("Bán lẻ Trung tâm Thương mại (Malls) Truyền thống", "SERVICES", 11.2, 1.4, 69.0, "Thương mại Điện tử Prime & Logistics Robot", "Kho vận tự động hóa thay thế mặt bằng bán lẻ cũ."),
                    M("Ngân hàng Khu vực Truyền thống", "ECONOMY", 10.5, 2.1, 67.0, "Fintech, Tín dụng Tư nhân & Stablecoin", "Dòng tiền gửi dịch chuyển sang quỹ thị trường tiền tệ và nền tảng số.")
                },
                new() {
                    R("Trí tuệ Nhân tạo (AI), Mô hình Nền tảng & Cụm Hyperscaler", "SCIENCE", 14.8, 34.2, 89.0, 58.0, "Microsoft, NVIDIA, OpenAI, Meta, Google dẫn dắt đầu tư hạ tầng AI toàn cầu.", "https://www.imf.org/en/Countries/USA"),
                    R("Tái nội địa hóa Nhà máy Bán dẫn (CHIPS Act) & Thiết bị Chip", "SCIENCE", 7.4, 21.6, 82.0, 45.0, "Các siêu nhà máy Fab tại Arizona, Texas và Ohio bước vào vận hành.", "https://www.worldbank.org/en/topic/digitaldevelopment"),
                    R("Dược phẩm Chuyển hóa GLP-1 & Công nghệ Sinh học Chính xác", "HEALTHCARE", 11.8, 17.5, 76.0, 48.0, "Bùng nổ chi tiêu y tế sinh học và thiết bị y tế AI.", "https://www.oecd.org/en/countries/united-states.html"),
                    R("Tài chính Tổ chức, Tín dụng Tư nhân & ETF Tài sản số Phố Wall", "ECONOMY", 16.2, 14.8, 79.0, 42.0, "Dòng vốn ETF tổ chức và số hóa tài sản RWA (BlackRock BUIDL) tăng tốc.", "https://www.bis.org/"),
                    R("Công nghiệp Quốc phòng Thế hệ mới & Hàng không Vũ trụ Thương mại", "INDUSTRY", 8.5, 16.4, 75.0, 32.0, "SpaceX, vệ tinh quỹ đạo thấp và hệ thống tự hành.", "https://www.weforum.org/")
                },
                new() {
                    E("AI Tác nhân Tự chủ (Agentic AI) & Xe Tự hành Robotaxi", "SCIENCE", 95.0, 41.0, "Rất cao · Big Tech", "Vận hành phần mềm & lái xe thủ công", "Đầu tư chuỗi cảm biến LiDAR, chip suy luận AI biên và nền tảng Agentic.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Topics/Artificial-Intelligence"),
                    E("Điện Hạt nhân SMR & Nhiệt hạch (Fusion) Cấp điện cho AI", "ENERGY", 88.0, 28.4, "Rất cao · Điện nền sạch", "Lưới điện hóa thạch quá tải", "Hợp đồng mua điện dài hạn PPA giữa tập đoàn công nghệ và nhà máy hạt nhân.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Tokenization Chứng khoán RWA & Stablecoin Chuẩn Liên bang", "ECONOMY", 84.0, 31.2, "Cao · Phố Wall", "Thanh toán T+1/T+2 truyền thống", "Theo dõi khung pháp lý Stablecoin liên bang và thanh toán tài sản token hóa.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm"),
                    E("Liệu pháp Gen CRISPR & Chống Lão hóa Tế bào", "HEALTHCARE", 82.0, 24.8, "Cao · Biotech", "Thuốc hóa dược thế hệ cũ", "Thử nghiệm lâm sàng pha III cho bệnh hiếm và ung thư.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Điện toán Lượng tử Thương mại (Quantum Computing)", "SCIENCE", 74.0, 33.0, "Rất cao · R&D sâu", "Mã hóa RSA & mô phỏng phân tử cổ điển", "Bảo mật hậu lượng tử (PQC) cho ngân hàng và quốc phòng.", "THEO DÕI", "https://www.oecd.org/")
                },
                new() {
                    D("Nhiệt điện Than & Khai thác Than Appalachian", "ENERGY", 3.1, -9.2, "Khí sạch, Mặt trời & Điện Hạt nhân SMR", 82.0, "Đóng cửa nhà máy cũ không còn hiệu quả kinh tế."),
                    D("Gia công Sản xuất Giá trị thấp Rời khỏi Nội địa", "INDUSTRY", 4.6, -4.1, "Nearshoring Mexico & Robotics Nội địa", 78.0, "Chuyển sang tự động hóa hoàn toàn hoặc Mexico/ASEAN."),
                    D("Truyền hình Cáp & Báo in Truyền thống", "SERVICES", 3.8, -7.6, "Streaming AI & Quảng cáo Số", 85.0, "Khán giả dịch chuyển sang nền tảng số.")
                }),

            // 4. TRUNG QUỐC (CN)
            new("CN", 19500, 71.5, 46.0, "EV, Pin & Robot +29%", 29.0, "Robot Hình người & Hàng không Tầm thấp",
                "Trung Quốc chuyển trục tăng trưởng từ Bất động sản/Gia công giá rẻ sang 'Lực lượng sản xuất chất lượng mới': EV, Pin, Mặt trời và Robotics.",
                new() {
                    M("Bất động sản Nhà ở Thương mại Đại trà", "CONSTRUCTION", 15.2, -4.5, 78.0, "Nhà máy Công nghệ cao, Hạ tầng Xanh & Đô thị Hóa mới", "Giải quyết dư cung căn hộ, chuyển dòng tín dụng sang sản xuất công nghệ."),
                    M("Lắp ráp Điện tử & Dệt may Gia công Giá rẻ", "INDUSTRY", 14.0, 1.2, 75.0, "Robotics Tự động hóa & Hàng xuất khẩu ASEAN/Mexico", "Dịch chuyển phân khúc giá rẻ sang Việt Nam, Ấn Độ, Mexico."),
                    M("Sản xuất Ô tô Động cơ Đốt trong Liên doanh", "INDUSTRY", 10.5, -5.8, 84.0, "Xe Năng lượng Mới (NEV) BYD/Xiaomi/Geely", "Thị phần xe điện NEV vượt 50% doanh số nội địa."),
                    M("Hạ tầng Đường sắt Cao tốc & Xi măng Đại trà", "CONSTRUCTION", 9.8, 1.6, 68.0, "Lưới điện Siêu cao áp (UHV) & Vật liệu Pin", "Độ phủ hạ tầng cơ bản đã bão hòa.")
                },
                new() {
                    R("Xe Năng lượng Mới (NEV), Pin LFP/Natri & Hệ sinh thái BYD", "ENERGY", 13.6, 29.0, 86.0, 26.0, "Trung Quốc kiểm soát >70% chuỗi cung ứng pin toàn cầu và bùng nổ xuất khẩu EV.", "https://www.iea.org/countries/china"),
                    R("Điện Mặt trời, Tua-bin Gió & Lưu trữ Điện Lưới", "ENERGY", 11.2, 24.8, 82.0, 22.0, "Công suất lắp đặt năng lượng tái tạo hàng năm vượt phần còn lại của thế giới cộng lại.", "https://www.iea.org/"),
                    R("Robotics Công nghiệp & Tự động hóa Nhà máy Đen (Dark Factories)", "INDUSTRY", 12.4, 21.5, 81.0, 31.0, "Mật độ robot công nghiệp vượt Đức và Nhật Bản để bù đắp già hóa dân số.", "https://www.worldbank.org/en/country/china"),
                    R("AI Mã nguồn mở (DeepSeek/Qwen) & Điện toán Đám mây Nội địa", "SCIENCE", 9.5, 26.4, 79.0, 42.0, "Tối ưu chi phí suy luận AI trên phần cứng nội địa.", "https://www.imf.org/en/Countries/CHN"),
                    R("Thương mại Điện tử Xuyên biên giới (Temu/Shein/TikTok Shop)", "SERVICES", 10.8, 18.6, 75.0, 24.0, "Xuất khẩu trực tiếp từ cụm nhà máy tới người tiêu dùng toàn cầu.", "https://www.worldbank.org/en/country/china")
                },
                new() {
                    E("Kinh tế Tầm thấp (Low-Altitude Economy: eVTOL & Drone Giao hàng)", "SERVICES", 92.0, 36.5, "Cao · Hạ tầng hàng không đô thị", "Giao hàng đường bộ ùn tắc", "Thương mại hóa taxi bay eVTOL và drone logistics tại Thâm Quyến – Quảng Châu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Robot Hình người (Unitree/UBTech) & Tự động hóa Dịch vụ", "INDUSTRY", 90.0, 38.0, "Cao · Cơ điện tử AI", "Lao động nhà máy & chăm sóc cơ bản", "Chuỗi cung ứng bộ giảm tốc, cảm biến và động cơ không lõi.", "NÊN ĐẦU TƯ", "https://www.oecd.org/"),
                    E("Tàu Biển Sạch (LNG/Methanol) & Pin Thể rắn Hàng không", "INDUSTRY", 85.0, 23.4, "Rất cao · Đóng tàu & Vật liệu", "Tàu chạy dầu nặng phát thải cao", "Trung Quốc dẫn đầu đơn hàng đóng tàu xanh toàn cầu.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Bán dẫn Tự chủ (RISC-V, Photonic & Đóng gói Tiên tiến)", "SCIENCE", 83.0, 25.2, "Rất cao · Công nghệ lõi", "Phụ thuộc chip nhập khẩu", "Đầu tư thiết bị quang khắc DUV nội địa và kiến trúc RISC-V.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/CHN"),
                    E("e-CNY Xuyên biên giới (mBridge) & Tài sản Số Ngoài khơi Hồng Kông", "ECONOMY", 74.0, 22.0, "Trung bình · Tài chính số", "Thanh toán thương mại truyền thống", "Thử nghiệm thanh toán CBDC liên ngân hàng và ETF tài sản số tại Hồng Kông.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Xây dựng Bất động sản Đầu cơ & Xi măng Dư công suất", "CONSTRUCTION", 9.4, -7.8, "Cải tạo đô thị & KCN công nghệ cao", 79.0, "Tái cơ cấu nợ và thu hẹp diện tích khởi công mới."),
                    D("Sản xuất Dệt may & Đồ gia dụng Thấp cấp", "INDUSTRY", 6.5, -5.2, "Chuyển sang ASEAN/Nam Á & TMĐT thương hiệu", 75.0, "Mất lợi thế chi phí nhân công."),
                    D("Nhiệt điện Than Phụ tải Đỉnh Cũ", "ENERGY", 5.8, -4.6, "Điện mặt trời sa mạc + BESS & Hạt nhân", 77.0, "Chuyển sang vai trò dự phòng ngắn hạn.")
                }),

            // 5. ĐỨC (DE)
            new("DE", 4750, 64.0, 35.8, "Công nghiệp 4.0 & Quốc phòng +16%", 16.2, "Thép Xanh, Hydro & Quốc phòng AI",
                "Đức tái cấu trúc mô hình công nghiệp hậu khí đốt giá rẻ: chuyển từ xe xăng sang Công nghiệp 4.0, Quốc phòng, Hóa chất xanh và Y sinh.",
                new() {
                    M("Ô tô Động cơ Đốt trong (ICE) & Hộp số Cơ khí", "INDUSTRY", 14.5, -2.4, 72.0, "Nền tảng Xe điện Phần mềm (SDV) & Robotics", "Cạnh tranh gay gắt từ EV Trung Quốc và Mỹ buộc tái cấu trúc chuỗi cung ứng."),
                    M("Hóa chất Cơ bản Thâm dụng Khí đốt Nội địa", "INDUSTRY", 10.2, -3.1, 66.0, "Hóa chất Chuyên dụng & Đầu tư ra Nước ngoài", "Giá năng lượng châu Âu cao làm giảm biên lợi nhuận hóa chất thô."),
                    M("Nhiệt điện Than Lignite & Hạt nhân Thế hệ cũ", "ENERGY", 8.8, -6.5, 78.0, "Điện gió Biển Bắc, Mặt trời & Hydro Xanh", "Chuyển dịch Energiewende đòi hỏi mở rộng lưới truyền tải Bắc-Nam."),
                    M("Ngân hàng Doanh nghiệp Vừa và Nhỏ Truyền thống", "ECONOMY", 11.4, 1.5, 61.0, "Tài chính Xanh ESG & Tự động hóa Ngân quỹ", "Số hóa quy trình tín dụng công nghiệp.")
                },
                new() {
                    R("Tự động hóa Nhà máy (Siemens/Bosch), Robotics & Cơ khí Chính xác", "INDUSTRY", 15.8, 12.4, 76.0, 33.0, "Lợi thế Digital Twin công nghiệp và máy công cụ chính xác hàng đầu thế giới.", "https://www.oecd.org/en/countries/germany.html"),
                    R("Công nghiệp Quốc phòng, Radar & Hệ thống Tự hành Châu Âu", "INDUSTRY", 7.2, 19.8, 79.0, 29.0, "Ngân sách quốc phòng EU tăng mạnh kéo theo đơn hàng Rheinmetall và chuỗi cơ khí.", "https://www.imf.org/en/Countries/DEU"),
                    R("Điện gió Ngoài khơi, Lưới điện Thông minh & Lưu trữ Năng lượng", "ENERGY", 9.6, 15.6, 75.0, 26.0, "Tăng tốc nâng cấp hạ tầng lưới điện sạch thay thế nhiên liệu hóa thạch.", "https://www.iea.org/countries/germany"),
                    R("Thiết bị Y tế (Siemens Healthineers), Quang học & Sinh học mRNA", "HEALTHCARE", 10.4, 13.8, 73.0, 41.0, "Cụm dược phẩm và thiết bị chẩn đoán AI duy trì tăng trưởng bền vững.", "https://www.oecd.org/en/countries/germany.html"),
                    R("Phần mềm Công nghiệp SAP AI & Dịch vụ Đám mây Chuẩn GDPR", "SCIENCE", 9.2, 14.5, 74.0, 45.0, "Chuyển đổi số khối Mittelstand bằng AI công nghiệp.", "https://www.worldbank.org/")
                },
                new() {
                    E("Thép Xanh Không Hóa thạch & Hạ tầng Hydro Xanh (Core Network)", "ENERGY", 86.0, 23.5, "Rất cao · Công nghiệp nặng sạch", "Lò cao luyện thép bằng than cốc", "Đầu tư đường ống hydro quốc gia và vật liệu xây dựng phát thải ròng bằng 0.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/germany"),
                    E("Cụm Bán dẫn Châu Âu (Infineon / TSMC Dresden ESMC)", "SCIENCE", 84.0, 21.8, "Rất cao · EU Chips Act", "Nhập khẩu chip ô tô từ châu Á", "Phát triển chuỗi cung ứng hóa chất siêu sạch, quang học Zeiss và wafer.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/germany.html"),
                    E("AI Công nghiệp (Industrial AI) & Bảo trì Dự báo", "SCIENCE", 82.0, 26.4, "Trung bình · SaaS công nghiệp", "Vận hành dây chuyền phản ứng chậm", "Triển khai bản sao số (Digital Twin) cho nhà máy toàn cầu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Tái chế Pin Xe điện Chuẩn EU Battery Passport", "ENERGY", 79.0, 25.0, "Cao · Kinh tế tuần hoàn", "Chôn lấp hoặc xuất khẩu pin thải", "Thu hồi lithium/niken/coban đạt chuẩn truy xuất nguồn gốc EU.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Tài sản Số Chuẩn MiCA & Lưu ký Chứng khoán Token hóa", "ECONOMY", 73.0, 22.5, "Trung bình · Tài chính EU", "Phát hành trái phiếu giấy", "Khung pháp lý BaFin và MiCA mở đường cho ngân hàng Đức lưu ký tài sản số.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Linh kiện Động cơ Đốt trong (Piston, Ống xả, Hộp số cơ)", "INDUSTRY", 6.8, -6.4, "Motor điện, Điện tử công suất & Quốc phòng", 75.0, "Nhu cầu sụt giảm cấu trúc khi EU chuyển sang xe điện."),
                    D("Nhiệt điện Than Nâu (Lignite)", "ENERGY", 4.5, -10.2, "Điện gió Biển Bắc & Khí/Hydro", 82.0, "Lộ trình loại bỏ nhiệt điện than."),
                    D("Hóa dầu Thô Năng lượng Cao tại Nội địa", "INDUSTRY", 5.1, -4.8, "Hóa chất sinh học & Tái chế hóa học", 64.0, "Chuyển sản xuất cơ bản sang Mỹ hoặc Trung Quốc.")
                }),

            // 6. NHẬT BẢN (JP)
            new("JP", 4350, 66.8, 43.0, "Robotics & Vật liệu Chip +19%", 19.2, "Kinh tế Bạc AI & Pin Thể rắn",
                "Nhật Bản thoát giảm phát và tận dụng yếu tố già hóa dân số để dẫn đầu Robotics, Vật liệu Bán dẫn, Kinh tế Bạc và Tái cấu trúc Doanh nghiệp.",
                new() {
                    M("Điện tử Tiêu dùng Phổ thông (TV, Thiết bị Gia dụng)", "INDUSTRY", 10.8, 0.5, 76.0, "Vật liệu Bán dẫn, Cảm biến & Robotics", "Tập đoàn Nhật rút khỏi hàng điện tử biên thấp để tập trung linh kiện lõi B2B."),
                    M("Ô tô Xăng Truyền thống & Thép Phổ thông", "INDUSTRY", 13.4, 1.8, 68.0, "Xe Hybrid tiên tiến, Pin thể rắn & Thép đặc chủng", "Dịch chuyển sang công nghệ pin và thép siêu bền."),
                    M("Hệ thống CNTT Cũ (Legacy Mainframe) & Giấy tờ Hành chính", "SCIENCE", 9.6, 1.2, 79.0, "Chuyển đổi Số DX & Đám mây Chính phủ", "Áp lực thiếu hụt kỹ sư buộc số hóa toàn diện."),
                    M("Bán lẻ Cửa hàng Địa phương Thiếu Nhân lực", "SERVICES", 12.0, 1.1, 72.0, "Bán lẻ Tự động hóa & Giao nhận Robot", "Cửa hàng tiện lợi chuyển sang thanh toán không người lái.")
                },
                new() {
                    R("Vật liệu, Hóa chất Siêu sạch & Thiết bị Sản xuất Bán dẫn (Tokyo Electron/Shin-Etsu)", "SCIENCE", 11.4, 19.2, 84.0, 44.0, "Nhật Bản nắm >50% thị phần photoresist, wafer và thiết bị xử lý chip toàn cầu.", "https://www.oecd.org/en/countries/japan.html"),
                    R("Robotics Công nghiệp, Tự động hóa & Bộ truyền động Chính xác (Fanuc/Yaskawa)", "INDUSTRY", 12.6, 15.8, 81.0, 35.0, "Nhu cầu tự động hóa nhà máy toàn cầu và giải bài toán thiếu lao động nội địa.", "https://www.imf.org/en/Countries/JPN"),
                    R("Kinh tế Bạc, Robot Hỗ trợ Y tế & Thiết bị Chẩn đoán Nội soi AI", "HEALTHCARE", 13.2, 14.5, 78.0, 37.0, "30% dân số trên 65 tuổi tạo thị trường dẫn đầu thế giới về chăm sóc người cao tuổi.", "https://www.who.int/"),
                    R("Du lịch Cao cấp (Inbound Tourism) & Văn hóa Nội dung IP (Anime/Game)", "SERVICES", 10.5, 18.4, 74.0, 38.0, "Lượng khách quốc tế và xuất khẩu IP văn hóa đạt kỷ lục mới.", "https://www.worldbank.org/"),
                    R("Tái cấu trúc Quản trị Doanh nghiệp & M&A Thị trường Vốn Tokyo", "ECONOMY", 11.8, 13.6, 75.0, 39.0, "Cải cách TSE kích thích dòng vốn ngoại vào cổ phiếu giá trị và tự động hóa.", "https://www.imf.org/en/Countries/JPN")
                },
                new() {
                    E("Pin Thể rắn (Solid-State Batteries) cho Xe điện & Hàng không", "ENERGY", 89.0, 30.5, "Rất cao · Vật liệu Toyota/Idemitsu", "Pin Lithium-ion lỏng tầm ngắn", "Thương mại hóa xe điện sạc 10 phút đi 1.200 km giai đoạn 2027–2030.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/japan"),
                    E("Cụm Đúc Chip RapiduS 2nm Hokkaido & TSMC Kumamoto", "SCIENCE", 86.0, 26.4, "Rất cao · Chiến lược quốc gia", "Nhập khẩu chip logic tiên tiến", "Phục hưng năng lực đúc chip tiên tiến gắn với AI và ô tô tự hành.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/japan.html"),
                    E("Chuỗi Cung ứng Amoniac Xanh, Hydro & Tái khởi động Hạt nhân Sạch", "ENERGY", 81.0, 21.8, "Cao · An ninh năng lượng", "Nhập khẩu than đá & LNG đắt đỏ", "Giảm phụ thuộc nhiên liệu hóa thạch cho công nghiệp nặng.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/japan"),
                    E("Y học Tái tạo Tế bào gốc iPS & Thiết bị Chăm sóc Tự hành", "HEALTHCARE", 79.0, 22.6, "Cao · BioMed Nhật", "Chăm sóc dưỡng lão thâm dụng nhân công", "Thương mại hóa mô tái tạo và robot điều dưỡng AI.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Tokenization Tài sản Số & Web3 Doanh nghiệp (JPY Stablecoin)", "ECONOMY", 73.0, 23.0, "Trung bình · Khung FSA sớm", "Thanh toán B2B chậm", "Nhật Bản có khung pháp lý Stablecoin và DAO rõ ràng phục vụ tài chính doanh nghiệp.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Sản xuất Phần cứng Văn phòng (Máy in, Fax) & Giấy", "INDUSTRY", 4.2, -7.4, "Dịch vụ DX & Tự động hóa quy trình", 81.0, "Văn phòng không giấy và AI thay thế."),
                    D("Nhiệt điện Dầu/Than Truyền thống", "ENERGY", 6.1, -5.8, "Điện gió ngoài khơi, Hạt nhân & Hydro", 74.0, "Đẩy nhanh khử carbon lưới điện."),
                    D("Ngân hàng Địa phương Quy mô nhỏ Chưa số hóa", "ECONOMY", 4.8, -4.5, "Sáp nhập ngân hàng & Fintech số", 72.0, "Suy giảm dân số vùng nông thôn.")
                }),

            // 7. HÀN QUỐC (KR)
            new("KR", 1860, 73.6, 40.5, "Chip HBM AI & Đóng tàu +26%", 26.4, "Pin Thể rắn & Quốc phòng Công nghệ cao",
                "Hàn Quốc tập trung toàn lực vào bộ nhớ HBM cho AI, đóng tàu LNG/quốc phòng, công nghiệp văn hóa K-Content và y sinh CDMO.",
                new() {
                    M("Đóng tàu Hàng rời Phổ thông & Thép Xây dựng", "INDUSTRY", 11.2, 1.4, 74.0, "Tàu LNG, Tàu Xanh Methanol & Đóng tàu Quốc phòng", "Chuyển sang phân khúc tàu công nghệ cao giá trị gấp 3 lần."),
                    M("Màn hình LCD Truyền thống", "INDUSTRY", 7.8, -4.2, 83.0, "OLED dẻo, MicroLED & Cảm biến Xe hơi", "Rút khỏi LCD giá rẻ để tập trung màn hình cao cấp."),
                    M("Lắp ráp Điện thoại & Gia dụng Phổ thông Nội địa", "INDUSTRY", 10.4, 1.8, 77.0, "Chuyển nhà máy sang Việt Nam/Ấn Độ & Giữ R&D AI", "Tối ưu chuỗi cung ứng toàn cầu với Việt Nam là cứ điểm sản xuất.")
                },
                new() {
                    R("Bộ nhớ Băng thông cao (HBM3E/HBM4) & Chip Nhớ AI (SK Hynix/Samsung)", "SCIENCE", 14.5, 26.4, 88.0, 49.0, "Hàn Quốc chiếm >85% thị phần bộ nhớ HBM không thể thiếu cho mọi GPU AI.", "https://www.oecd.org/en/countries/korea.html"),
                    R("Xuất khẩu Công nghiệp Quốc phòng (Pháo tự hành, Tiêm kích) & Đóng tàu LNG", "INDUSTRY", 11.2, 22.8, 82.0, 31.0, "Đơn hàng quốc phòng và đóng tàu sạch sang Ba Lan, Trung Đông, Mỹ tăng vọt.", "https://www.imf.org/en/Countries/KOR"),
                    R("Sinh học CDMO (Samsung Biologics) & Thẩm mỹ Y khoa AI", "HEALTHCARE", 8.6, 17.5, 76.0, 39.0, "Trung tâm gia công sản xuất thuốc sinh học lớn hàng đầu thế giới.", "https://www.who.int/"),
                    R("Pin Xe điện Cao cấp & Vật liệu Cực âm/Cực dương", "ENERGY", 9.8, 18.2, 79.0, 25.0, "Mở rộng nhà máy pin đáp ứng tiêu chuẩn IRA Bắc Mỹ và EU.", "https://www.iea.org/"),
                    R("K-Content, Game AI & Thương mại Làm đẹp Toàn cầu (K-Beauty)", "SERVICES", 9.4, 15.4, 72.0, 42.0, "Sức mạnh mềm văn hóa kéo theo xuất khẩu mỹ phẩm và dịch vụ số.", "https://www.worldbank.org/")
                },
                new() {
                    E("Chip AI Thế hệ mới (NPU/PIM) & Đóng gói 3D Không gian", "SCIENCE", 90.0, 31.5, "Rất cao · Cụm bán dẫn Yongin", "Kiến trúc bộ nhớ tách rời tốc độ chậm", "Phát triển chip tính toán ngay trong bộ nhớ (PIM) tiết kiệm 70% điện AI.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/korea.html"),
                    E("Pin Thể rắn (Samsung SDI) & Tái chế Khoáng sản Pin", "ENERGY", 85.0, 27.0, "Rất cao · Công nghệ pin", "Pin lithium lỏng thông thường", "Thương mại hóa pin 900 Wh/L giai đoạn 2027–2030.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Xuất khẩu Nhà máy Điện Hạt nhân APR1400 & SMR", "ENERGY", 83.0, 24.0, "Rất cao · Team Korea", "Nhà máy nhiệt điện than", "Đấu thầu điện hạt nhân tại Trung Đông và Đông Âu (Séc, Ba Lan).", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Robot Dịch vụ & Nhà máy Không người lái Samsung/Hyundai", "INDUSTRY", 81.0, 26.2, "Cao · Boston Dynamics/Hyundai", "Dây chuyền lắp ráp thủ công", "Triển khai robot cộng tác và chó robot kiểm tra nhà máy.", "NÊN ĐẦU TƯ", "https://www.oecd.org/"),
                    E("Security Token Offerings (STO) & Tài sản Số Chuẩn Hàn Quốc", "ECONOMY", 72.0, 23.4, "Trung bình · Khung FSC", "Chứng khoán hóa bất động sản truyền thống", "Theo dõi hành lang STO tài sản thực và tài chính số.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Màn hình LCD & Đèn LED Phổ thông", "INDUSTRY", 4.1, -9.5, "OLED & Bán dẫn HBM", 85.0, "Nhường thị trường cho đối thủ chi phí thấp."),
                    D("Đóng tàu Hàng rời Phổ thông Giá rẻ", "INDUSTRY", 4.8, -4.2, "Tàu LNG, Tàu không carbon & Quốc phòng", 79.0, "Tập trung phân khúc biên lợi nhuận cao."),
                    D("Bán lẻ Thời trang & Cửa hàng Vật lý Truyền thống", "SERVICES", 5.2, -3.6, "TMĐT Giao nhanh Coupang & K-Beauty D2C", 76.0, "TMĐT đạt tỷ lệ thâm nhập cao nhất thế giới.")
                }),

            // 8. ĐÀI LOAN (TW)
            new("TW", 820, 78.4, 48.0, "Đúc Chip AI & CoWoS +32%", 32.0, "Chip 1.4nm Silicon Photonics",
                "Đài Loan là trái tim phần cứng AI toàn cầu: chuyển từ gia công lắp ráp PC sang đúc chip <2nm, đóng gói CoWoS và máy chủ GPU AI.",
                new() {
                    M("Lắp ráp PC, Laptop & Thiết bị Ngoại vi Phổ thông", "INDUSTRY", 15.2, 2.1, 82.0, "Máy chủ AI Làm mát Chất lỏng & Nhà máy ASEAN/Mexico", "Dịch chuyển lắp ráp sang Việt Nam, Ấn Độ, Mexico; giữ R&D AI tại Đài Bắc."),
                    M("Sản xuất Chip Công nghệ Cũ (>40nm) Biên thấp", "SCIENCE", 9.8, 3.0, 79.0, "Đúc Chip Tiên tiến N2/N3 & Đóng gói 3D CoWoS", "Dồn vốn CapEx vào tiến trình dưới 3nm."),
                    M("Thép, Hóa dầu & Dệt kỹ thuật Truyền thống", "INDUSTRY", 10.4, 1.2, 66.0, "Vật liệu Bán dẫn & Vật liệu Xanh", "Chuyển đổi sang vật liệu phụ trợ ICT.")
                },
                new() {
                    R("Đúc Chip Tiên tiến (<3nm) & Đóng gói CoWoS (TSMC)", "SCIENCE", 21.5, 32.0, 91.0, 54.0, "Độc quyền sản xuất gần như toàn bộ chip GPU AI (NVIDIA/AMD) và chip Apple Silicon.", "https://www.worldbank.org/en/topic/digitaldevelopment"),
                    R("Sản xuất Máy chủ AI (AI Servers), Tản nhiệt Chất lỏng & Bo mạch Chủ", "INDUSTRY", 16.8, 28.4, 86.0, 31.0, "Foxconn, Quanta, Wiwynn chiếm >80% thị phần lắp ráp AI Rack toàn cầu.", "https://www.imf.org/"),
                    R("Thiết kế Vi mạch IC (MediaTek) & Chip Biên AI", "SCIENCE", 10.2, 19.6, 80.0, 48.0, "Đưa AI tạo sinh trực tiếp lên smartphone và thiết bị IoT.", "https://www.weforum.org/"),
                    R("Điện gió Ngoài khơi Eo biển Đài Loan & Lưới điện Lưu trữ", "ENERGY", 6.4, 21.2, 75.0, 26.0, "Đảm bảo nguồn điện xanh RE100 cho các nhà máy Fab bán dẫn.", "https://www.iea.org/"),
                    R("Cơ khí Chính xác Máy công cụ & Robot Cộng tác", "INDUSTRY", 8.5, 13.4, 72.0, 29.0, "Cung ứng linh kiện tự động hóa cho chuỗi điện tử toàn cầu.", "https://www.oecd.org/")
                },
                new() {
                    E("Silicon Photonics (CPO) & Chip 1.4nm (A14)", "SCIENCE", 94.0, 36.0, "Rất cao · TSMC & Chuỗi quang học", "Kết nối đồng tốc độ giới hạn trong Data Center", "Truyền dữ liệu bằng ánh sáng trực tiếp trên đế chip giảm 50% điện năng AI.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Hệ thống Làm mát Nhúng (Immersion Cooling) cho Cụm AI 100kW+", "INDUSTRY", 89.0, 33.5, "Cao · Hạ tầng nhiệt Data Center", "Làm mát bằng quạt khí truyền thống", "Bắt buộc cho các thế hệ GPU AI công suất cực đại.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Hệ sinh thái Chuỗi Cung ứng Mở rộng (Fab Nhật/Mỹ/Đức + Đóng gói ASEAN)", "SERVICES", 84.0, 22.8, "Cao · Địa chiến lược đa cực", "Tập trung đơn điểm rủi ro cao", "Cơ hội cung cấp hóa chất, logistics và kỹ sư cho mạng lưới Fab toàn cầu.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Thiết bị Y tế Thông minh & Chip Sinh học (Bio-IC)", "HEALTHCARE", 76.0, 19.4, "Trung bình · MedTech Đài Loan", "Thiết bị chẩn đoán rời rạc", "Kết hợp thế mạnh vi mạch với chẩn đoán y tế chính xác.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Thanh toán Tài sản Số & Lưu ký Tổ chức Châu Á", "ECONOMY", 71.0, 21.5, "Trung bình · FSC Sandbox", "Thanh toán ngoại hối truyền thống", "Theo dõi khung lưu ký tài sản số ngân hàng châu Á.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Lắp ráp Thiết bị Tiêu dùng Phổ thông (Chuột, Bàn phím, PC giá rẻ)", "INDUSTRY", 6.2, -6.8, "Máy chủ AI & Đóng gói Chip", 84.0, "Rời khỏi nội địa do thiếu đất công nghiệp và điện."),
                    D("Nhiệt điện Hóa thạch Nhập khẩu", "ENERGY", 5.5, -4.4, "Điện gió ngoài khơi & Khí LNG", 73.0, "Áp lực khử carbon từ khách hàng công nghệ Mỹ/EU."),
                    D("Nông nghiệp Manh mún Phổ thông", "AGRICULTURE", 2.0, -2.5, "Nông nghiệp nhà kính chính xác", 65.0, "Nhường đất và lao động cho công nghệ cao.")
                }),

            // 9. ẤN ĐỘ (IN)
            new("IN", 4280, 74.2, 47.5, "India Stack, AI & Sản xuất +25%", 25.0, "Bán dẫn Nội địa & Xuất khẩu Hydro Xanh",
                "Ấn Độ kết hợp hạ tầng số công cộng (UPI/Aadhaar) với chính sách PLI biến mình thành công xưởng điện tử-dược phẩm và trung tâm GCC AI toàn cầu.",
                new() {
                    M("Kinh tế Tiền mặt & Thương mại Nhỏ lẻ Phi chính thức", "ECONOMY", 15.6, -3.5, 86.0, "Hạ tầng Thanh toán Tức thì UPI & Tín dụng Số", "Hơn 14 tỷ giao dịch UPI/tháng đưa đại chúng vào kinh tế chính thức."),
                    M("Nông nghiệp Thủ công Phụ thuộc Mùa gió", "AGRICULTURE", 13.0, 2.6, 64.0, "AgriTech Chính xác, Chuỗi lạnh & Chế biến Thực phẩm", "Số hóa chuỗi cung ứng nông sản giảm thất thoát sau thu hoạch."),
                    M("Gia công Phần mềm Kiểm thử Cấp thấp (BPO Cũ)", "SERVICES", 10.4, 2.2, 78.0, "Global Capability Centers (GCC) & Kỹ thuật AI", "Nâng cấp từ gia công code sang trung tâm R&D cốt lõi cho Fortune 500.")
                },
                new() {
                    R("Trung tâm Năng lực Toàn cầu (GCC), Phần mềm AI & Đám mây", "SCIENCE", 13.2, 22.8, 84.0, 44.0, "Hơn 1.700 GCC của tập đoàn toàn cầu đặt tại Bengaluru, Hyderabad, Pune.", "https://www.imf.org/en/Countries/IND"),
                    R("Chế tạo Điện tử & Lắp ráp Smartphone (Apple/PLI Scheme)", "INDUSTRY", 11.8, 25.0, 82.0, 21.0, "Ấn Độ vươn lên sản xuất ~18–25% sản lượng iPhone toàn cầu.", "https://www.worldbank.org/en/country/india"),
                    R("Hạ tầng Số Công cộng (UPI), Fintech & Ngân hàng Bao trùm", "ECONOMY", 12.5, 21.4, 86.0, 35.0, "Chuẩn mực thế giới về tài chính số chi phí gần như bằng 0.", "https://www.bis.org/"),
                    R("Hạ tầng Cao tốc, Đường sắt Cao tốc & Cảng Biển (PM Gati Shakti)", "CONSTRUCTION", 10.6, 16.5, 76.0, 18.0, "Đầu tư công hạ tầng quy mô lớn giảm chi phí logistics từ 14% xuống 8% GDP.", "https://www.adb.org/"),
                    R("Dược phẩm Sinh học, Vaccine & API Dược phẩm Toàn cầu", "HEALTHCARE", 7.8, 15.2, 73.0, 36.0, "'Hiệu thuốc của thế giới' nâng cấp lên thuốc sinh học tương tự (Biosimilars).", "https://www.who.int/"),
                    R("Năng lượng Mặt trời Công suất Lớn & Lưới điện Xanh", "ENERGY", 8.4, 21.0, 77.0, 25.0, "Mục tiêu 500 GW năng lượng sạch vào 2030.", "https://www.iea.org/countries/india")
                },
                new() {
                    E("Lắp ráp & Đóng gói Bán dẫn Nội địa (Tata/Micron Gujarat)", "SCIENCE", 88.0, 32.0, "Rất cao · Trợ cấp PLI 10B$", "Nhập khẩu 100% chip điện tử", "Xây dựng hệ sinh thái hóa chất, phòng sạch và kiểm thử chip.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/india"),
                    E("Hydro Xanh Chi phí Thấp & Amoniac Xanh Xuất khẩu", "ENERGY", 84.0, 28.5, "Rất cao · Điện mặt trời giá rẻ", "Nhập khẩu phân bón & dầu thô", "Cung ứng nhiên liệu sạch cho EU và Nhật Bản.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/india"),
                    E("Xe điện 2 Bánh/3 Bánh & Hạ tầng Đổi Pin Đô thị", "ENERGY", 87.0, 27.4, "Trung bình · Quy mô 1.4 tỷ dân", "Xe máy chạy xăng truyền thống", "Tốc độ điện hóa xe 2-3 bánh nhanh nhất ngoài Trung Quốc.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Công nghệ Vũ trụ Tư nhân & Vệ tinh Thương mại (ISRO Ecosystem)", "SCIENCE", 79.0, 25.0, "Cao · Chi phí phóng thấp", "Dịch vụ phóng vệ tinh độc quyền đắt đỏ", "Phát triển dịch vụ viễn thám nông nghiệp và phóng vệ tinh nhỏ.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Tài sản Số, e-Rupee & Web3 Developer Ecosystem", "ECONOMY", 73.0, 24.0, "Thấp · Tài năng kỹ sư Web3", "Thanh toán kiều hối phí cao", "Theo dõi e-Rupee và đội ngũ kỹ sư Web3 lớn nhất châu Á dù thuế nội địa còn cao.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Lao động Nông nghiệp Thủ công Phân mảnh", "AGRICULTURE", 9.2, -3.1, "Chế tạo công nghiệp & Dịch vụ đô thị", 68.0, "Đô thị hóa dịch chuyển hàng chục triệu lao động mỗi năm."),
                    D("BPO Nhập liệu & Tổng đài Thủ công", "SERVICES", 4.6, -7.8, "AI Tác nhân & GCC Kỹ thuật cao", 83.0, "Tự động hóa AI thay thế quy trình lặp lại."),
                    D("Nhiệt điện Than Hiệu suất Thấp", "ENERGY", 6.8, -3.5, "Mặt trời Rajasthan & BESS", 72.0, "Mất ưu thế chi phí biên.")
                }),

            // 10. VƯƠNG QUỐC ANH (GB)
            new("GB", 3680, 69.2, 37.5, "Fintech, AI & Gió Biển Bắc +18%", 18.4, "AI Y sinh Oxford-Cambridge & Green Finance",
                "Anh giữ vị thế trung tâm tài chính xanh toàn cầu, dẫn đầu điện gió ngoài khơi Biển Bắc và cụm AI/BioTech Golden Triangle.",
                new() {
                    M("Ngân hàng Truyền thống & Bảo hiểm Giấy tờ London", "ECONOMY", 16.5, 1.9, 75.0, "Fintech, Open Banking & Tài chính Xanh", "London dẫn đầu đổi mới Open Banking toàn cầu."),
                    M("Khai thác Dầu khí Biển Bắc Suy giảm", "ENERGY", 7.4, -4.8, 82.0, "Điện gió Ngoài khơi & Lưu trữ Carbon (CCUS)", "Tái sử dụng hạ tầng giàn khoan cho gió biển và thu giữ carbon."),
                    M("Bán lẻ Đường phố Truyền thống (High Street Retail)", "SERVICES", 11.0, 0.9, 71.0, "Thương mại Số & Dịch vụ Trải nghiệm", "Chi phí mặt bằng thúc đẩy thương mại điện tử.")
                },
                new() {
                    R("Fintech London, Open Banking & Tài chính Xanh (Green Finance)", "ECONOMY", 17.2, 14.8, 81.0, 44.0, "Thu hút vốn đầu tư Fintech lớn nhất châu Âu.", "https://www.oecd.org/en/countries/united-kingdom.html"),
                    R("Trí tuệ Nhân tạo (DeepMind/Cambridge) & An toàn AI Toàn cầu", "SCIENCE", 11.4, 21.5, 83.0, 49.0, "Hệ sinh thái nghiên cứu AI lớn thứ 3 thế giới chỉ sau Mỹ và Trung Quốc.", "https://www.imf.org/en/Countries/GBR"),
                    R("Điện gió Ngoài khơi Biển Bắc & Lưới điện Kết nối Châu Âu", "ENERGY", 8.6, 18.4, 79.0, 29.0, "Công suất điện gió ngoài khơi hàng đầu thế giới.", "https://www.iea.org/countries/united-kingdom"),
                    R("Dược phẩm Sinh học & Công nghệ Y tế (AstraZeneca/GSK/Oxford)", "HEALTHCARE", 10.2, 14.2, 74.0, 43.0, "Cụm Life Sciences London-Oxford-Cambridge bùng nổ vốn mạo hiểm.", "https://www.oecd.org/en/countries/united-kingdom.html"),
                    R("Công nghiệp Sáng tạo, Truyền thông & Giáo dục Đại học Quốc tế", "SERVICES", 12.8, 11.6, 70.0, 39.0, "Xuất khẩu dịch vụ tri thức, kiến trúc và truyền thông toàn cầu.", "https://www.worldbank.org/")
                },
                new() {
                    E("AI Khám phá Thuốc Mới (AlphaFold / Isomorphic Labs)", "HEALTHCARE", 89.0, 29.5, "Cao · Bio-AI Anh", "Thử nghiệm phân tử thử-sai 10 năm", "Rút ngắn 60% thời gian tiền lâm sàng thuốc mới.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/united-kingdom.html"),
                    E("Thu giữ & Lưu trữ Carbon Biển Bắc (CCUS) & Hydro Sạch", "ENERGY", 82.0, 24.0, "Rất cao · Hạ tầng Biển Bắc", "Phát thải công nghiệp khó giảm", "Biến các mỏ khí cạn kiệt thành kho lưu trữ CO2 cho cả Tây Âu.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/united-kingdom"),
                    E("Lò phản ứng Hạt nhân Nhỏ SMR Rolls-Royce", "ENERGY", 80.0, 22.5, "Rất cao · Cơ khí hàng không", "Điện khí nhập khẩu giá biến động", "Cung ứng điện nền sạch 470MW mỗi mô-đun.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Tokenization Quỹ Đầu tư & Digital Securities Sandbox London", "ECONOMY", 78.0, 25.0, "Trung bình · FCA Sandbox", "Quy trình lưu ký quỹ truyền thống", "Anh triển khai Digital Securities Sandbox biến London thành hub RWA.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("An ninh mạng Lượng tử & Dịch vụ Bảo hiểm Rủi ro AI", "SCIENCE", 76.0, 23.8, "Trung bình · Lloyd's + Tech", "Bảo hiểm truyền thống", "Định giá rủi ro thuật toán và tấn công mạng tự động.", "NÊN ĐẦU TƯ", "https://www.weforum.org/")
                },
                new() {
                    D("Khai thác Dầu khí Biển Bắc Già cỗi", "ENERGY", 4.1, -6.9, "Điện gió Biển Bắc & CCUS", 82.0, "Trữ lượng suy giảm và thuế lợi nhuận phụ thu."),
                    D("Sản xuất Ô tô Truyền thống Quy mô nhỏ", "INDUSTRY", 4.5, -3.8, "Kỹ thuật Hàng không, Pin EV & F1 Tech", 71.0, "Chuyển sang kỹ thuật công nghệ cao."),
                    D("Cửa hàng Bán lẻ & Ngân hàng Vật lý", "SERVICES", 6.2, -4.4, "Fintech & TMĐT", 78.0, "Giảm chi phí vận hành mặt bằng.")
                }),

            // 11. PHÁP (FR)
            new("FR", 3280, 65.4, 36.0, "AI Châu Âu & Điện Hạt nhân +19%", 19.0, "Hàng không Hydro & Cụm AI Paris",
                "Pháp tận dụng nguồn điện nền hạt nhân sạch dồi dào (70%) làm đòn bẩy thu hút trung tâm dữ liệu AI lớn nhất châu Âu (Mistral AI) và hàng không xanh.",
                new() {
                    M("Công nghiệp Ô tô & Hóa chất Thâm dụng Lao động", "INDUSTRY", 11.6, 1.1, 68.0, "Hàng không Xanh Airbus, Pin EV Bắc Pháp & AI", "Tập trung cụm 'Battery Valley' ở miền Bắc nước Pháp."),
                    M("Bán lẻ Đại siêu thị Ngoại ô Truyền thống", "SERVICES", 12.2, 1.5, 64.0, "Thương mại Số & Du lịch Trải nghiệm", "Thị trường bán lẻ trưởng thành nhường tăng trưởng cho du lịch cao cấp."),
                    M("Dịch vụ Viễn thông & Phần mềm Doanh nghiệp Cũ", "SCIENCE", 9.8, 2.4, 73.0, "AI Tạo sinh Châu Âu & An ninh mạng", "Chuyển dịch sang hạ tầng AI chủ quyền châu Âu.")
                },
                new() {
                    R("Hệ sinh thái AI Châu Âu (Mistral AI, Station F) & Green Data Center", "SCIENCE", 10.6, 22.4, 83.0, 47.0, "Giá điện sạch ổn định giúp Pháp dẫn đầu EU về thu hút đầu tư Data Center AI.", "https://www.imf.org/en/Countries/FRA"),
                    R("Hàng không Vũ trụ (Airbus/Safran) & Công nghiệp Quốc phòng", "INDUSTRY", 12.4, 14.8, 76.0, 29.0, "Sổ đơn hàng máy bay thế hệ mới kéo dài tới 2035.", "https://www.oecd.org/en/countries/france.html"),
                    R("Điện Hạt nhân Thế hệ mới (EPR2) & Xuất khẩu Điện Sạch sang EU", "ENERGY", 11.5, 13.5, 78.0, 34.0, "Pháp trở thành nhà xuất khẩu điện sạch số 1 châu Âu.", "https://www.iea.org/countries/france"),
                    R("Hàng xa xỉ Toàn cầu (LVMH/Hermès) & Du lịch Di sản/MICE", "SERVICES", 15.8, 11.2, 69.0, 52.0, "Biên lợi nhuận gộp ngành xa xỉ và du lịch đứng đầu thế giới.", "https://www.worldbank.org/"),
                    R("Dược phẩm Sinh học (Sanofi) & Nông nghiệp Rượu vang Chính xác", "HEALTHCARE", 9.4, 12.6, 71.0, 40.0, "Tăng trưởng ổn định tại thị trường toàn cầu.", "https://www.who.int/")
                },
                new() {
                    E("Máy bay Thương mại Chạy Hydro & Nhiên liệu Hàng không Bền vững (SAF)", "INDUSTRY", 85.0, 24.5, "Rất cao · Airbus ZeroE", "Động cơ phản lực dầu hỏa Jet-A1", "Chuỗi cung ứng bồn chứa hydro lỏng và vật liệu composite siêu nhẹ.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/france"),
                    E("Lò phản ứng Hạt nhân Nhỏ Nuward & Lưới điện AI Không Carbon", "ENERGY", 83.0, 21.0, "Rất cao · EDF Ecosystem", "Phụ tải điện khí nhập khẩu", "Cấp điện sạch 24/7 cho siêu cụm tính toán AI châu Âu.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Thung lũng Pin Xe điện Dunkirk (ACC/ProLogium)", "ENERGY", 81.0, 25.8, "Rất cao · Tái công nghiệp hóa", "Nhập khẩu cell pin từ châu Á", "Hình thành chuỗi sản xuất pin EV tự chủ của EU.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/france.html"),
                    E("Công nghệ Sinh học Nông nghiệp & Thuốc Điều trị AI", "HEALTHCARE", 77.0, 19.6, "Cao · Sanofi + AI", "Canh tác bảo vệ thực vật hóa học", "Chuyển sang sinh học bảo vệ mùa màng và dược phẩm AI.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Thanh toán Liên ngân hàng Token hóa (Euro Số / Banque de France)", "ECONOMY", 74.0, 21.8, "Trung bình · ECB Wholesale CBDC", "Thanh toán trái phiếu T+2", "Thí điểm đồng Euro số bán buôn cho trái phiếu và tài sản RWA.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Lắp ráp Ô tô Xăng Phổ thông Nội địa", "INDUSTRY", 5.8, -5.1, "Pin EV Bắc Pháp & Hàng không", 74.0, "Chuyển đổi dây chuyền sang xe điện cỡ nhỏ."),
                    D("Nhiệt điện Khí & Dầu Dự phòng", "ENERGY", 3.4, -7.2, "Hạt nhân thế hệ mới & Điện gió ngoài khơi", 81.0, "Giảm tỷ trọng hóa thạch xuống mức tối thiểu."),
                    D("Bán lẻ Phi thực phẩm Cỡ trung", "SERVICES", 5.4, -3.9, "TMĐT & Thương hiệu Xa xỉ trực tiếp", 70.0, "Áp lực cạnh tranh từ các sàn trực tuyến.")
                }),

            // 12. SINGAPORE (SG)
            new("SG", 540, 79.5, 45.0, "Fintech, AI & Chip +21%", 21.4, "Hub RWA Web3 & Data Center Johor-SG",
                "Singapore tối ưu giới hạn đất đai bằng cách dẫn đầu Tài chính số MAS, Đóng gói Chip, Trung tâm Hàng hải Xanh và mở rộng Data Center sang Johor/Bình Dương.",
                new() {
                    M("Tài chính Ngân hàng Truyền thống & Môi giới Ngoại hối Giấy", "ECONOMY", 18.4, 2.6, 81.0, "WealthTech, Thanh toán Xuyên biên giới & RWA", "Tự động hóa quản lý gia sản và thanh toán tức thì ASEAN."),
                    M("Lọc hóa dầu Jurong Truyền thống", "ENERGY", 12.2, 0.8, 74.0, "Nhiên liệu Hàng hải Xanh (Methanol/Amoniac) & Hóa chất Chuyên dụng", "Chuyển đổi đảo lọc dầu sang năng lượng hàng hải sạch."),
                    M("Kho vận Container Thủ công", "SERVICES", 11.5, 2.2, 79.0, "Siêu cảng Tự động Tuas & Logistics Chuỗi lạnh", "Cảng Tuas áp dụng 100% xe tự hành AGV và AI điều phối.")
                },
                new() {
                    R("Trung tâm Quản lý Gia sản, Fintech & Giao dịch Token hóa MAS Project Guardian", "ECONOMY", 22.4, 18.6, 86.0, 48.0, "Quy tụ hơn 25 định chế tài chính lớn thử nghiệm quỹ và trái phiếu token hóa.", "https://www.bis.org/"),
                    R("Bán dẫn Thiết bị & Trung tâm Đóng gói/R&D (GlobalFoundries/Applied Materials)", "SCIENCE", 13.8, 21.4, 83.0, 41.0, "Singapore sản xuất ~10% sản lượng chip toàn cầu và 20% thiết bị bán dẫn.", "https://www.imf.org/en/Countries/SGP"),
                    R("Hạ tầng AI Quốc gia (NAIS 2.0) & Kết nối Cụm Data Center Johor-Singapore", "SCIENCE", 11.6, 23.5, 84.0, 45.0, "Xuất khẩu vốn và kiến trúc hạ tầng số sang Malaysia và Việt Nam (VSIP).", "https://www.worldbank.org/"),
                    R("Cảng Hàng hải Xanh Tuas, Hàng không Changi T5 & Nhiên liệu Bền vững SAF", "SERVICES", 14.2, 14.8, 77.0, 31.0, "Cửa ngõ kết nối thương mại ASEAN – Toàn cầu.", "https://www.adb.org/"),
                    R("Công nghệ Sinh học Y tế & Nông nghiệp Đô thị 30-by-30", "HEALTHCARE", 7.4, 15.6, 73.0, 39.0, "Phát triển protein thay thế và trung tâm nghiên cứu dược phẩm châu Á.", "https://www.who.int/")
                },
                new() {
                    E("Trung tâm Tài sản Số & RWA Chuẩn hóa Châu Á (Project Guardian)", "ECONOMY", 93.0, 29.0, "Cao · MAS Regulation", "Lưu ký quỹ & ngoại hối đa bước", "Hợp nhất thanh khoản ngân hàng toàn cầu qua token hóa quỹ và Stablecoin.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm"),
                    E("Sàn Giao dịch Tín chỉ Carbon & Điện Xanh Nhập khẩu ASEAN Power Grid", "ENERGY", 87.0, 26.5, "Cao · Climate Impact X", "Điện khí nhập khẩu phát thải cao", "Nhập khẩu 4–6 GW điện sạch từ Indonesia, Malaysia, Việt Nam, Úc qua cáp ngầm.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Siêu cảng Tự hành Tuas & Trung tâm Nhiên liệu Tàu Biển Methanol/Amoniac", "SERVICES", 88.0, 21.0, "Rất cao · Hàng hải thông minh", "Nhiên liệu dầu FO phát thải lưu huỳnh", "Định chuẩn tiếp nhiên liệu xanh cho tàu biển toàn cầu qua eo biển Malacca.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("AI Y tế & Bảo mật Lượng tử Tài chính", "SCIENCE", 82.0, 24.8, "Trung bình · GovTech/FinTech", "Hệ thống mã hóa cũ", "Triển khai mạng lưới bảo mật lượng tử cho trung tâm ngân hàng.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Sản xuất Protein Tái tổ hợp & Thực phẩm Công nghệ cao", "AGRICULTURE", 74.0, 19.5, "Trung bình · FoodTech", "Phụ thuộc 90% thực phẩm nhập khẩu thô", "Tăng tự chủ dinh dưỡng đô thị bằng lên men chính xác.", "THEO DÕI", "https://www.fao.org/")
                },
                new() {
                    D("Nhà xưởng Sản xuất Thâm dụng Đất & Nhân công Phổ thông", "INDUSTRY", 4.1, -6.5, "Chuyển sang Batam/Johor/Việt Nam (VSIP)", 88.0, "Chi phí đất và lao động đẩy sản xuất phổ thông ra khu vực lân cận."),
                    D("Giao dịch Ngoại hối & Chứng khoán Môi giới Thủ công", "ECONOMY", 4.8, -5.2, "Thuật toán AI & Giao dịch Token hóa", 84.0, "Tự động hóa hoàn toàn."),
                    D("Bán lẻ Trung tâm Thương mại Đại trà", "SERVICES", 5.5, -2.8, "TMĐT & Trải nghiệm Du lịch Cao cấp", 72.0, "Thay đổi thói quen tiêu dùng số.")
                }),

            // 13. Ả RẬP XÊ ÚT (SA)
            new("SA", 1180, 75.0, 48.0, "Vision 2030 & Siêu Đô thị +24%", 24.5, "Hydro Xanh NEOM & AI Chủ quyền",
                "Ả Rập Xê Út thực thi chuyển đổi thế kỷ Vision 2030: tái phân bổ nguồn thu dầu mỏ vào siêu đô thị, du lịch Biển Đỏ, điện mặt trời và AI chủ quyền.",
                new() {
                    M("Khai thác & Xuất khẩu Dầu thô Nguyên chất Đơn thuần", "ENERGY", 28.5, 0.9, 77.0, "Hóa dầu Giá trị cao, Hydro Xanh & Quỹ PIF", "Giảm phụ thuộc ngân sách vào dầu thô bằng đa dạng hóa phi dầu mỏ."),
                    M("Xây dựng Đô thị Thô Dựa vào Lao động Thủ công", "CONSTRUCTION", 10.2, 2.4, 71.0, "Siêu đô thị Thông minh, In 3D & Vật liệu Mát", "Áp dụng công nghệ mô-đun hóa cho các dự án Giga-projects."),
                    M("Bán lẻ Truyền thống Phụ thuộc Nhập khẩu", "SERVICES", 11.4, 2.8, 69.0, "Thương mại Số, Giải trí & Du lịch Biển Đỏ", "Mở cửa kinh tế giải trí, thể thao và du lịch quốc tế.")
                },
                new() {
                    R("Siêu dự án Hạ tầng, Cảng Biển Đỏ & Đô thị Thông minh (Vision 2030)", "CONSTRUCTION", 16.5, 24.5, 84.0, 26.0, "Đầu tư hàng trăm tỷ USD vào hạ tầng logistics, hàng không Riyadh Air và đô thị.", "https://www.imf.org/en/Countries/SAU"),
                    R("Điện Mặt trời Sa mạc Chi phí Thấp Nhất Thế giới & Pin BESS", "ENERGY", 11.2, 26.8, 82.0, 29.0, "Giá thành điện mặt trời dưới 1.5 cent/kWh mở đường cho công nghiệp sạch.", "https://www.iea.org/"),
                    R("Du lịch Biển Đỏ, Giải trí & Sự kiện Thể thao Toàn cầu (Expo 2030 / World Cup 2034)", "SERVICES", 12.8, 22.4, 79.0, 34.0, "Lượng khách du lịch vượt mốc 100 triệu lượt/năm sớm hơn kế hoạch.", "https://www.worldbank.org/"),
                    R("AI Chủ quyền (HUMAIN / Alat) & Trung tâm Dữ liệu Vùng Vịnh", "SCIENCE", 7.4, 29.5, 85.0, 44.0, "Quỹ PIF đầu tư hàng chục tỷ USD vào hạ tầng GPU và sản xuất bán dẫn/robot.", "https://www.weforum.org/"),
                    R("Chế biến Sâu Hóa dầu & Khai khoáng Chiến lược (Ma'aden)", "INDUSTRY", 10.6, 14.2, 74.0, 31.0, "Khai thác vàng, photphat và đất hiếm tạo trụ cột công nghiệp thứ 3.", "https://www.imf.org/en/Countries/SAU")
                },
                new() {
                    E("Siêu Nhà máy Hydro Xanh & Amoniac Xanh NEOM Helios", "ENERGY", 91.0, 32.0, "Rất cao · Quỹ PIF + ACWA Power", "Nhiên liệu hóa thạch vận tải biển/công nghiệp", "Xuất khẩu amoniac xanh sang châu Âu và Đông Á từ 2027.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Cụm Tính toán AI Vùng Vịnh Sử dụng Điện Mặt trời 24/7", "SCIENCE", 88.0, 34.0, "Rất cao · PIF Tech", "Data Center phụ thuộc điện đắt ở châu Âu", "Lợi thế đất rộng, điện mặt trời cực rẻ và nguồn vốn lớn.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/SAU"),
                    E("Công nghệ Khử mặn Nước Biển Bằng Năng lượng Sạch & Nông nghiệp Sa mạc", "AGRICULTURE", 82.0, 21.5, "Cao · An ninh nguồn nước", "Khử mặn bằng đốt dầu", "Kết hợp màng lọc ngược tái tạo với nhà kính thông minh.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Cụm Sản xuất Xe điện Lucid/Ceer & Chuỗi Khoáng sản Pin", "INDUSTRY", 78.0, 24.0, "Rất cao · PIF Automotive", "Nhập khẩu 100% ô tô nguyên chiếc", "Nội địa hóa chuỗi lắp ráp EV phục vụ toàn Trung Đông - Bắc Phi.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Thanh toán Số Xuyên biên giới mBridge & Tài chính Hồi giáo Token hóa", "ECONOMY", 75.0, 23.0, "Trung bình · SAMA Sandbox", "Thanh toán dầu mỏ đơn kênh", "Theo dõi thử nghiệm giao dịch đa tiền tệ kỹ thuật số vùng Vịnh.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Phát điện Nội địa Bằng Đốt Dầu Thô Trực tiếp", "ENERGY", 8.2, -11.5, "Điện Mặt trời + Khí & BESS", 89.0, "Tiết kiệm hàng trăm nghìn thùng dầu/ngày để xuất khẩu hoặc hóa dầu."),
                    D("Nhà thầu Xây dựng Thủ công Không Đạt chuẩn BIM/Xanh", "CONSTRUCTION", 5.4, -4.8, "Xây dựng thông minh mô-đun & Vật liệu xanh", 74.0, "Yêu cầu tiến độ và tiêu chuẩn môi trường khắt khe."),
                    D("Thương mại Bán buôn Trung gian Truyền thống", "SERVICES", 4.9, -3.5, "Sàn TMĐT & Chuỗi Logistics hiện đại", 72.0, "Chuỗi cung ứng số hóa nhanh.")
                }),

            // 14. UAE (AE)
            new("AE", 560, 78.8, 51.0, "Logistics, AI & Web3 VARA +23%", 23.5, "Hub RWA Toàn cầu & AI G42",
                "UAE biến Dubai & Abu Dhabi thành ngã tư tài chính, logistics hàng không, AI chủ quyền (G42) và trung tâm tài sản số chuẩn hóa (VARA/ADGM).",
                new() {
                    M("Khai thác Dầu thô Truyền thống Abu Dhabi", "ENERGY", 17.5, 1.4, 79.0, "Đầu tư Quốc tế Masdar, AI G42 & Hóa dầu Sạch", "Tỷ trọng phi dầu mỏ tại UAE đã vượt 74% GDP."),
                    M("Thương mại Tái xuất Hàng hóa Giấy tờ Truyền thống", "SERVICES", 13.0, 2.5, 76.0, "Cảng Tự động Jebel Ali & Hải quan Số", "Số hóa hoàn toàn chứng từ thương mại CEPA."),
                    M("Bất động sản Thương mại Phân khúc Cũ", "CONSTRUCTION", 10.4, 2.2, 68.0, "Đô thị Xanh Thông minh & Cụm Tài chính DIFC/ADGM", "Thu hút dòng vốn gia đình tỷ phú (Family Offices) toàn cầu.")
                },
                new() {
                    R("Hub Tài chính, Quản lý Gia sản Toàn cầu & Tài sản số Chuẩn hóa (VARA/ADGM)", "ECONOMY", 18.6, 22.8, 88.0, 49.0, "Khung pháp lý VARA minh bạch thu hút quỹ Web3, RWA và ngân hàng toàn cầu.", "https://www.worldbank.org/en/country/gcc"),
                    R("Logistics Hàng không (Emirates/Etihad) & Trung chuyển Cảng Jebel Ali", "SERVICES", 16.4, 15.6, 81.0, 32.0, "Kết nối trực tiếp 80% dân số thế giới trong vòng 8 giờ bay.", "https://www.imf.org/en/Countries/ARE"),
                    R("AI Chủ quyền (G42/MGX) & Cụm Điện toán Đám mây Trung Đông", "SCIENCE", 10.2, 27.5, 86.0, 46.0, "Hợp tác chiến lược với Microsoft, NVIDIA xây dựng hạ tầng AI khu vực.", "https://www.weforum.org/"),
                    R("Năng lượng Mặt trời Công suất Lớn (Masdar) & Điện Hạt nhân Barakah", "ENERGY", 10.8, 17.4, 79.0, 31.0, "Masdar dẫn đầu đầu tư năng lượng tái tạo tại hơn 40 quốc gia.", "https://www.iea.org/"),
                    R("Du lịch Xa xỉ, MICE Quốc tế & Y tế Chất lượng cao", "SERVICES", 13.5, 16.2, 77.0, 38.0, "Dubai đón lượng khách quốc tế kỷ lục với chi tiêu bình quân cao nhất thế giới.", "https://www.worldbank.org/en/country/gcc")
                },
                new() {
                    E("Hạ tầng Tokenization Tài sản Thực (RWA) & Thanh toán Đa tiền tệ CEPA", "ECONOMY", 92.0, 31.0, "Cao · VARA & ADGM", "Lưu ký chứng khoán & thanh toán biên giới chậm", "Trung tâm phát hành trái phiếu số, bất động sản token hóa và Stablecoin thanh toán.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm"),
                    E("Siêu Cụm AI & Dịch vụ Đào tạo Mô hình Đa ngôn ngữ Toàn cầu", "SCIENCE", 89.0, 33.4, "Rất cao · Quỹ MGX 100B$", "Phụ thuộc cụm máy chủ Mỹ/Châu Âu", "Cung cấp năng lực tính toán AI cho Nam Bán Cầu (Ấn Độ, Châu Phi, ASEAN).", "NÊN ĐẦU TƯ", "https://www.imf.org/"),
                    E("Taxi Bay Đô thị eVTOL (Joby/Archer Dubai 2026+) & Drone Cảng biển", "SERVICES", 84.0, 28.0, "Cao · Hạ tầng hàng không đô thị", "Di chuyển đường bộ ùn tắc giờ cao điểm", "Thương mại hóa tuyến bay sân bay DXB – Palm Jumeirah.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Hydro Xanh Xuất khẩu & Công nghệ Làm mát Khu vực (District Cooling)", "ENERGY", 80.0, 22.5, "Cao · Masdar", "Điều hòa tiêu thụ điện đỉnh cao", "Tối ưu hiệu suất năng lượng đô thị vùng nóng.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Công nghệ Y học Chính xác & Hệ gen Quốc gia (Emirati Genome)", "HEALTHCARE", 77.0, 21.0, "Cao · G42 Healthcare", "Điều trị y tế đại trà", "Phát triển y học dự phòng cá thể hóa.", "NÊN ĐẦU TƯ", "https://www.who.int/")
                },
                new() {
                    D("Nhiệt điện Khí Cũ Hiệu suất Thấp", "ENERGY", 5.2, -6.5, "Hạt nhân Barakah & Mặt trời Al Dhafra", 84.0, "Tỷ trọng điện sạch tăng nhanh."),
                    D("Giao dịch Ngoại hối & Chuyển tiền Quầy Vật lý", "ECONOMY", 4.4, -7.2, "Fintech xuyên biên giới & Thanh toán số", 81.0, "Người lao động và doanh nghiệp chuyển sang ví số."),
                    D("Kho bãi Không Tự động hóa", "SERVICES", 5.0, -3.4, "Kho vận tự động Jebel Ali & Logistics AI", 76.0, "Đòi hỏi tốc độ thông quan dưới 1 giờ.")
                }),

            // 15. BRAZIL (BR)
            new("BR", 2350, 63.5, 38.0, "AgriTech, Pix & Bioenergy +17%", 17.2, "Nhiên liệu Hàng không SAF & Tín chỉ Carbon",
                "Brazil kết hợp siêu cường nông nghiệp - nhiên liệu sinh học với cuộc cách mạng tài chính số Pix và tiềm năng tín chỉ carbon Amazon.",
                new() {
                    M("Canh tác Quảng canh & Chăn nuôi Thô Tác động Rừng", "AGRICULTURE", 13.8, 1.5, 68.0, "Nông nghiệp Chính xác Không phá rừng & Tín chỉ Carbon", "Áp lực chuẩn EUDR châu Âu thúc đẩy truy xuất nguồn gốc vệ tinh."),
                    M("Thương mại Tiền mặt & Thẻ Tín dụng Phí Cao", "ECONOMY", 11.2, -2.4, 88.0, "Thanh toán Tức thì Pix & Open Finance", "Hơn 160 triệu người dùng Pix biến Brazil thành hình mẫu Fintech Mỹ Latinh."),
                    M("Công nghiệp Lắp ráp Ô tô Truyền thống", "INDUSTRY", 10.6, 1.2, 66.0, "Xe Hybrid Ethanol-Điện (Flex-Fuel) & Pin LFP", "Thu hút đầu tư nhà máy EV từ Trung Quốc và châu Âu.")
                },
                new() {
                    R("Nông nghiệp Chính xác Xuất khẩu (Đậu tương, Cà phê, Bắp) & Embrapa BioTech", "AGRICULTURE", 16.4, 12.8, 76.0, 28.0, "Nhà xuất khẩu nông sản ròng lớn nhất thế giới ứng dụng drone và giống biến đổi sinh học.", "https://www.fao.org/"),
                    R("Hệ sinh thái Fintech Pix, Ngân hàng Số (Nubank) & Open Finance", "ECONOMY", 13.2, 17.2, 85.0, 39.0, "Nubank vượt 100 triệu khách hàng với chi phí phục vụ siêu thấp.", "https://www.worldbank.org/en/country/brazil"),
                    R("Nhiên liệu Sinh học Ethanol Thế hệ 2 & Điện Gió/Mặt trời Đông Bắc", "ENERGY", 11.8, 15.4, 78.0, 27.0, "Lưới điện Brazil đạt >88% từ nguồn tái tạo (thủy điện, gió, mặt trời, sinh khối).", "https://www.iea.org/countries/brazil"),
                    R("Dầu khí Nước sâu Pre-Salt Chi phí Thấp & Khí đốt", "ENERGY", 9.4, 9.8, 65.0, 41.0, "Tài trợ chuyển đổi năng lượng và hạ tầng logistics cảng biển.", "https://www.imf.org/en/Countries/BRA"),
                    R("Khai khoáng Quặng sắt Sạch & Hàng không Khu vực (Embraer)", "INDUSTRY", 10.2, 11.4, 70.0, 26.0, "Embraer mở rộng đơn hàng máy bay phản lực thế hệ mới E2.", "https://www.worldbank.org/en/country/brazil")
                },
                new() {
                    E("Nhiên liệu Hàng không Bền vững (SAF) từ Mía & Đậu tương", "ENERGY", 87.0, 26.5, "Rất cao · Lợi thế sinh khối số 1", "Nhiên liệu phản lực hóa thạch", "Cung ứng SAF cho ngành hàng không toàn cầu theo cam kết CORSIA.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/brazil"),
                    E("Thị trường Tín chỉ Carbon Rừng Amazon & Bảo tồn Đa dạng Sinh học", "ENERGY", 82.0, 24.0, "Trung bình · Khung luật Carbon Brazil", "Khai thác gỗ và đốt nương làm rẫy", "Tạo tài sản carbon chất lượng cao cho doanh nghiệp toàn cầu.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/brazil"),
                    E("Drex (CBDC Brazil) & Tokenization Tín dụng Nông nghiệp (CRA)", "ECONOMY", 79.0, 25.4, "Trung bình · Ngân hàng Trung ương BCB", "Tài trợ nông nghiệp lãi suất cao qua giấy tờ", "Kết hợp Pix + Drex để tài trợ vốn lưu động tức thì cho nông trại.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Hydro Xanh Cảng Pecém Xuất khẩu sang EU", "ENERGY", 76.0, 23.0, "Rất cao · Gió ngoài khơi + Mặt trời", "Hydro xám từ khí đốt", "Khu công nghiệp xanh vùng Ceará xuất khẩu sang cảng Rotterdam.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Data Center Xanh Dùng Thủy điện & Gió cho AI Châu Mỹ", "SCIENCE", 74.0, 22.8, "Cao · Điện sạch 88%", "Data center tốn điện hóa thạch", "Thu hút cụm đào tạo AI ít phát thải carbon.", "THEO DÕI", "https://www.worldbank.org/")
                },
                new() {
                    D("Khai thác Gỗ Trái phép & Chăn thả Quảng canh", "AGRICULTURE", 5.4, -6.2, "Nông nghiệp tuần hoàn & Tín chỉ Carbon", 74.0, "Truy xuất vệ tinh ngăn sản phẩm mất rừng vào EU/Trung Quốc."),
                    D("Thanh toán Séc, Tiền mặt & Ngân hàng Phí Cao", "ECONOMY", 4.2, -9.8, "Pix & Ngân hàng số", 89.0, "Cạnh tranh chi phí bằng 0 từ Pix."),
                    D("Nhiệt điện Dầu Dự phòng Mùa khô", "ENERGY", 3.6, -5.5, "Điện gió Đông Bắc & BESS", 78.0, "Tăng dự trữ năng lượng tái tạo.")
                }),

            // 16. ÚC (AU)
            new("AU", 1820, 67.5, 38.5, "Lithium, Hydro & Giáo dục +18%", 18.2, "Khoáng sản Pin Tinh chế & Cáp điện Xanh",
                "Úc dịch chuyển từ xuất khẩu than đá/quặng sắt thô sang tinh chế Lithium - Đất hiếm, Hydro xanh và dịch vụ giáo dục - AI.",
                new() {
                    M("Xuất khẩu Than nhiệt Luyện điện Truyền thống", "ENERGY", 11.4, -3.2, 74.0, "Lithium, Đất hiếm, Hydro xanh & Điện mặt trời", "Thị trường châu Á giảm dần phụ thuộc than nhiệt."),
                    M("Xuất khẩu Quặng sắt Thô Chưa Qua Chế biến", "INDUSTRY", 13.5, 1.4, 68.0, "Sắt Xanh (Green Iron) & Khoáng sản Pin Tinh luyện", "Nâng cấp giá trị gia tăng ngay tại Tây Úc."),
                    M("Ngân hàng Thế chấp Bất động sản Truyền thống", "ECONOMY", 12.6, 2.1, 63.0, "Fintech & Quản lý Quỹ Hưu trí Superannuation", "Dòng vốn quỹ hưu trí >3.8 nghìn tỷ AUD hướng vào hạ tầng xanh.")
                },
                new() {
                    R("Khai thác & Tinh chế Lithium, Đất hiếm & Khoáng sản Chiến lược", "ENERGY", 14.2, 18.2, 81.0, 34.0, "Cung cấp >45% nguyên liệu Lithium toàn cầu cho chuỗi pin xe điện.", "https://www.oecd.org/en/countries/australia.html"),
                    R("Điện Mặt trời Áp mái, Trang trại Gió & Pin Lưới điện Khổng lồ (BESS)", "ENERGY", 10.8, 21.4, 80.0, 27.0, "Tỷ lệ điện mặt trời hộ gia đình cao nhất thế giới dẫn dắt công nghệ BESS.", "https://www.iea.org/countries/australia"),
                    R("Giáo dục Đại học Quốc tế, EdTech & Y tế Sinh học (CSL)", "SERVICES", 13.4, 13.6, 72.0, 41.0, "Xuất khẩu giáo dục đứng top 3 dịch vụ ngoại hối của Úc.", "https://www.worldbank.org/"),
                    R("Nông nghiệp Chính xác, Thịt bò Carbon Thấp & Công nghệ Khai khoáng Tự hành", "AGRICULTURE", 9.6, 11.2, 70.0, 26.0, "Xe tải khai khoáng không người lái (Rio Tinto/BHP) dẫn đầu thế giới.", "https://www.fao.org/"),
                    R("Hạ tầng Đám mây, An ninh mạng & Tài chính Quỹ Hưu trí", "SCIENCE", 9.2, 14.8, 74.0, 39.0, "Đầu tư mạnh vào Data Center khu vực Sydney - Melbourne.", "https://www.imf.org/en/Countries/AUS")
                },
                new() {
                    E("Sắt Xanh (Green Iron) Dùng Hydro Xanh Xuất khẩu sang Nhật/Hàn", "INDUSTRY", 86.0, 25.0, "Rất cao · Pilbara Clean Hub", "Luyện gang bằng than cốc phát thải cao", "Tận dụng nắng gió sa mạc Tây Úc để khử quặng sắt tại chỗ.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/australia"),
                    E("Xuất khẩu Điện Mặt trời Xuyên biển sang Singapore (SunCable)", "ENERGY", 78.0, 24.5, "Rất cao · Cáp ngầm 4.300km", "Nhiệt điện khí tại Đông Nam Á", "Truyền tải điện sạch công suất lớn từ Bắc Úc qua Indonesia tới Singapore.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Quốc phòng AUKUS, Tàu ngầm Công nghệ cao & Tự hành Biển sâu", "INDUSTRY", 82.0, 22.0, "Rất cao · Nam Úc", "Thiết bị hải quân thế hệ cũ", "Chuyển giao công nghệ AI, lượng tử và cơ khí chính xác.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/australia.html"),
                    E("Tín chỉ Đa dạng Sinh học (Nature Repair Market) & Carbon Đất", "ENERGY", 77.0, 21.8, "Trung bình · ESG toàn cầu", "Phát thải nông nghiệp truyền thống", "Tạo dòng doanh thu mới cho trang trại rộng lớn.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Tokenization Tài sản & Quỹ Hưu trí Số (Project Acacia RBA)", "ECONOMY", 72.0, 20.5, "Trung bình · RBA Sandbox", "Thanh toán tài sản bán buôn truyền thống", "Theo dõi thử nghiệm token hóa thị trường vốn của Ngân hàng Dự trữ Úc.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than Nội địa (Đóng cửa dần tới 2035)", "ENERGY", 6.4, -8.5, "Mặt trời + Gió + Pin BESS", 84.0, "Các tổ máy than già cỗi ngừng hoạt động sớm."),
                    D("Chăn nuôi Quảng canh Không Truy xuất Khí thải", "AGRICULTURE", 4.8, -3.2, "AgriTech chính xác & Carbon đất", 67.0, "Yêu cầu giảm khí mê-tan từ thị trường xuất khẩu."),
                    D("Bán lẻ Cửa hàng Truyền thống Chi phí Cao", "SERVICES", 5.6, -2.9, "TMĐT & Dịch vụ Số", 71.0, "Chi phí thuê mặt bằng và nhân công cao.")
                }),

            // 17. INDONESIA (ID)
            new("ID", 1520, 72.8, 45.0, "Chuỗi Pin EV & Niken +23%", 23.4, "Pin LFP/NMC ASEAN & Kinh tế Số 279M Dân",
                "Indonesia tận dụng chính sách 'Hilirisasi' (cấm xuất quặng thô) để buộc chuỗi tinh luyện Niken và pin xe điện toàn cầu đặt nhà máy tại chỗ.",
                new() {
                    M("Xuất khẩu Quặng Niken & Bauxite Thô Chưa Chế biến", "AGRICULTURE", 12.4, -9.2, 87.0, "Tinh luyện Niken, Tiền chất Pin EV & Thép không gỉ", "Chính sách chế biến sâu nâng giá trị xuất khẩu niken gấp >10 lần."),
                    M("Khai thác Than đá Xuất khẩu Truyền thống", "ENERGY", 10.8, 0.6, 65.0, "Năng lượng Địa nhiệt, Thủy điện & Hạ tầng Lưới EV", "Chuẩn bị lộ trình giảm phụ thuộc than."),
                    M("Bán lẻ Tạp hóa Truyền thống (Warung) Chưa Số hóa", "SERVICES", 13.5, 2.1, 74.0, "TMĐT, Ví điện tử QRIS & Logistics Quần đảo", "Số hóa hàng triệu cửa hàng nhỏ qua hệ sinh thái GoTo/Shopee.")
                },
                new() {
                    R("Tinh luyện Niken, Tiền chất Cathode & Nhà máy Pin EV (Hyundai/LG/CATL)", "ENERGY", 14.6, 23.4, 86.0, 27.0, "Chiếm >50% nguồn cung niken tinh luyện cho pin xe điện toàn cầu.", "https://www.worldbank.org/en/country/indonesia"),
                    R("Kinh tế Số, Thanh toán QRIS & Thương mại Điện tử Lớn nhất ASEAN", "SERVICES", 13.8, 17.5, 81.0, 31.0, "Quy mô thị trường số vượt 100 tỷ USD nhờ dân số trẻ 279 triệu dân.", "https://www.adb.org/"),
                    R("Hạ tầng Cảng biển, Đường sắt Cao tốc Whoosh & Đô thị Mới Nusantara", "CONSTRUCTION", 11.2, 15.2, 75.0, 19.0, "Kết nối hàng hải liên đảo giảm chi phí logistics nội địa.", "https://www.imf.org/en/Countries/IDN"),
                    R("Chế biến Sâu Dầu cọ Bền vững & Nhiên liệu Sinh học B35/B40", "AGRICULTURE", 10.4, 11.8, 70.0, 24.0, "Giảm nhập khẩu dầu diesel bằng nhiên liệu sinh học nội địa.", "https://www.fao.org/"),
                    R("Trung tâm Dữ liệu Batam-Jakarta & Viễn thông 5G Quần đảo", "SCIENCE", 7.6, 18.4, 76.0, 38.0, "Đón làn sóng tràn Data Center từ Singapore sang đảo Batam.", "https://www.worldbank.org/en/country/indonesia")
                },
                new() {
                    E("Trung tâm Sản xuất Xe điện & Pin Xuất khẩu Toàn ASEAN", "ENERGY", 89.0, 28.0, "Rất cao · Chuỗi cung ứng khép kín", "Nhập khẩu xe xăng lắp ráp", "Từ khai khoáng niken đến lắp ráp xe điện thành phẩm.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Năng lượng Địa nhiệt (Geothermal) & Xuất khẩu Điện Xanh sang Singapore", "ENERGY", 84.0, 22.5, "Rất cao · Trữ lượng địa nhiệt #1-#2 TG", "Nhiệt điện than đảo Java", "Khai thác tiềm năng địa nhiệt khổng lồ dọc vành đai núi lửa.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Tín chỉ Carbon Rừng Nhiệt đới & Rừng Ngập mặn (Blue Carbon)", "ENERGY", 80.0, 24.0, "Trung bình · Sàn Carbon IDXCarbon", "Phá rừng trồng đồn điền cũ", "Tạo nguồn thu ngoại tệ từ bảo tồn hệ sinh thái rừng ngập mặn lớn nhất thế giới.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/indonesia"),
                    E("Nông nghiệp Thủy sản Thông minh & Chuỗi lạnh Liên đảo", "AGRICULTURE", 76.0, 17.4, "Trung bình · Kinh tế biển", "Đánh bắt truyền thống thất thoát cao", "Chuẩn hóa xuất khẩu cá ngừ và tôm công nghệ cao.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Tài sản Số Chuẩn hóa (OJK Regulation) & Thanh toán QR Xuyên biên giới ASEAN", "ECONOMY", 74.0, 23.0, "Trung bình · OJK + BI", "Thanh toán ngoại hối lẻ phí cao", "Theo dõi thị trường tài sản số được cấp phép hợp pháp và liên thông QR ASEAN.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Xuất khẩu Quặng Khoáng sản Thô Chưa Tinh luyện", "AGRICULTURE", 4.2, -12.0, "Chế biến sâu luyện kim & Pin EV", 90.0, "Bị cấm xuất khẩu theo luật công nghiệp hóa quốc gia."),
                    D("Nhiệt điện Than Mới Thiếu Cơ chế Chuyển đổi JETP", "ENERGY", 6.5, -3.8, "Địa nhiệt, Mặt trời & Lưới điện thông minh", 71.0, "Áp lực chuyển đổi năng lượng sạch."),
                    D("Vận tải Biển Tàu Cũ Không Chuẩn Hóa", "SERVICES", 4.9, -3.1, "Logistics hàng hải số & Cảng container hiện đại", 69.0, "Tối ưu thời gian bốc dỡ liên đảo.")
                }),

            // 18. THÁI LAN (TH)
            new("TH", 545, 65.8, 37.5, "Hub Xe điện & Y tế Du lịch +17%", 17.4, "Trung tâm EV ASEAN & Kinh tế Sinh học BCG",
                "Thái Lan chuyển đổi cụm công nghiệp 'Detroit của châu Á' từ xe xăng Nhật sang xe điện EV3.5, kết hợp Y tế du lịch và Kinh tế sinh học.",
                new() {
                    M("Lắp ráp Ô tô Động cơ Đốt trong & Xe bán tải Cũ", "INDUSTRY", 15.4, -1.8, 76.0, "Sản xuất Xe điện EV, Pin & Linh kiện Điện tử Xe", "Gói ưu đãi EV3.5 thu hút BYD, GAC, Changan xây nhà máy tại Rayong."),
                    M("Du lịch Đại trà Giá rẻ Phụ thuộc Số lượng", "SERVICES", 13.8, 2.2, 71.0, "Du lịch Sức khỏe, Y tế Cao cấp & MICE", "Nâng cấp chi tiêu bình quân trên mỗi du khách."),
                    M("Nông nghiệp Lúa gạo & Cao su Truyền thống", "AGRICULTURE", 9.6, 1.4, 65.0, "Kinh tế Sinh học BCG & Thực phẩm Chế biến Sâu", "Chuyển sang nhựa sinh học, thực phẩm chức năng và cây ăn trái giá trị cao.")
                },
                new() {
                    R("Trung tâm Sản xuất Xe điện (EV Hub) & Pin Đông Nam Á", "ENERGY", 11.8, 17.4, 80.0, 24.0, "Rayong và Chonburi trở thành cứ điểm sản xuất EV tay lái nghịch xuất khẩu toàn cầu.", "https://www.worldbank.org/en/country/thailand"),
                    R("Y tế Du lịch (Medical Tourism), Bệnh viện Quốc tế & Chăm sóc Sức khỏe", "HEALTHCARE", 9.8, 15.6, 76.0, 39.0, "Bumrungrad và chuỗi bệnh viện Thái Lan dẫn đầu khu vực về khách y tế quốc tế.", "https://www.who.int/"),
                    R("Sản xuất Ổ cứng, Linh kiện Điện tử Chính xác & PCB AI", "INDUSTRY", 12.6, 13.2, 74.0, 25.0, "Thu hút làn sóng chuyển dịch nhà máy bảng mạch in (PCB) từ Trung Quốc/Đài Loan.", "https://www.adb.org/"),
                    R("Hành lang Kinh tế Phương Đông (EEC) & Trung tâm Data Center", "CONSTRUCTION", 9.4, 14.8, 73.0, 28.0, "AWS, Google, Microsoft đầu tư cụm Data Center quy mô tỷ USD tại EEC.", "https://www.imf.org/en/Countries/THA"),
                    R("Thực phẩm Chế biến Sâu, Pet Food & Nông nghiệp BCG", "AGRICULTURE", 10.2, 10.8, 69.0, 23.0, "Nhà xuất khẩu thực phẩm thú cưng và đồ hộp hàng đầu thế giới.", "https://www.fao.org/")
                },
                new() {
                    E("Kinh tế Sinh học - Tuần hoàn - Xanh (BCG) & Nhựa Sinh học từ Mía/Sắn", "INDUSTRY", 85.0, 21.5, "Cao · Lợi thế nông sản nhiệt đới", "Nhựa hóa dầu dùng một lần", "Thái Lan đứng top 2 thế giới về công suất sản xuất nhựa sinh học PLA.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/thailand"),
                    E("Hạ tầng Sạc nhanh & Dịch vụ Đóng gói Chip PCB Cao cấp cho AI Server", "SCIENCE", 82.0, 22.8, "Cao · Cụm điện tử EEC", "Linh kiện điện tử tiêu dùng cũ", "Đón đầu chuỗi cung ứng AI Server và ô tô thông minh.", "NÊN ĐẦU TƯ", "https://www.adb.org/"),
                    E("Kinh tế Bạc Châu Á & Nghỉ dưỡng Dưỡng lão Quốc tế", "HEALTHCARE", 80.0, 19.2, "Trung bình · Dịch vụ y tế + BĐS", "Khách sạn nghỉ dưỡng thông thường", "Thu hút người nghỉ hưu từ Nhật Bản, Châu Âu.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Thanh toán PromptPay Xuyên biên giới & Tài sản số Sandbox SEC", "ECONOMY", 74.0, 20.4, "Trung bình · BOT + SEC Thái", "Chuyển tiền ngoại tệ truyền thống", "Liên thông PromptPay với Singapore, Việt Nam, Nhật Bản và thử nghiệm token hóa.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Đường sắt Cao tốc Nối 3 Sân bay & Hub Hàng không Mekong", "SERVICES", 75.0, 16.5, "Rất cao · Hạ tầng EEC", "Vận tải đường bộ ùn tắc", "Kết nối hành lang kinh tế Đông - Tây.", "THEO DÕI", "https://www.adb.org/")
                },
                new() {
                    D("Linh kiện Động cơ Đốt trong Truyền thống (Ống xả, Bộ chế hòa khí)", "INDUSTRY", 6.4, -6.2, "Linh kiện EV & Điện tử công suất", 77.0, "Rủi ro sụt giảm đơn hàng từ các hãng xe cũ."),
                    D("Du lịch Đoàn Giá rẻ Biên lợi nhuận thấp", "SERVICES", 5.2, -3.5, "Du lịch y tế, wellness & ẩm thực cao cấp", 73.0, "Áp lực bảo tồn điểm đến."),
                    D("Canh tác Lúa gạo Năng suất thấp Thiếu Tưới tiêu Thông minh", "AGRICULTURE", 4.8, -2.4, "Nông sản đặc sản & Nhựa sinh học", 66.0, "Biến đổi khí hậu và già hóa nông dân.")
                }),

            // 19. MALAYSIA (MY)
            new("MY", 465, 74.6, 43.0, "Bán dẫn ATP & Data Center +25%", 25.2, "Khu Kinh tế Johor-SG & AI DC Hub",
                "Malaysia trở thành điểm nóng Data Center AI của châu Á nhờ cụm Johor-Singapore và nâng cấp cụm bán dẫn Penang từ đóng gói lên thiết kế chip.",
                new() {
                    M("Khai thác Dầu khí Thô Truyền thống", "ENERGY", 11.2, 1.5, 72.0, "Điện Mặt trời, Carbon Capture & Hóa dầu Chuyên dụng", "Chuyển dịch theo lộ trình NETR."),
                    M("Đóng gói Chip Cơ bản (Legacy Packaging)", "INDUSTRY", 14.5, 3.2, 81.0, "Đóng gói Tiên tiến 2.5D/3D & Thiết kế IC Penang", "Thu hút Intel, Infineon, Nvidia đầu tư nâng cấp công nghệ."),
                    M("Trồng Cọ Dầu Quảng canh", "AGRICULTURE", 8.8, 1.1, 66.0, "Dầu cọ Bền vững MSPO & Nhiên liệu Hàng không SAF", "Đáp ứng tiêu chuẩn chống phá rừng EU.")
                },
                new() {
                    R("Cụm Trung tâm Dữ liệu AI Johor – Klang Valley (NVIDIA/Microsoft/Google)", "SCIENCE", 11.4, 25.2, 87.0, 43.0, "Malaysia thu hút >30 tỷ USD cam kết đầu tư Data Center AI giai đoạn 2024–2026.", "https://www.worldbank.org/en/country/malaysia"),
                    R("Bán dẫn Đóng gói Kiểm thử Tiên tiến (Penang Silicon Island)", "SCIENCE", 15.6, 18.8, 83.0, 36.0, "Chiếm ~13% thị phần đóng gói kiểm thử chip (ATP) toàn cầu.", "https://www.imf.org/en/Countries/MYS"),
                    R("Hạ tầng Khu Kinh tế Đặc biệt Johor-Singapore (JS-SEZ)", "CONSTRUCTION", 10.2, 16.5, 79.0, 29.0, "Hợp nhất thế mạnh đất-năng lượng Johor với vốn-công nghệ Singapore.", "https://www.adb.org/"),
                    R("Công nghiệp Thiết bị Y tế (Găng tay kỹ thuật cao -> MedTech)", "HEALTHCARE", 7.8, 12.4, 70.0, 31.0, "Chuyển sang vật tư y tế chuẩn xuất khẩu Mỹ/EU.", "https://www.who.int/"),
                    R("Tài chính Hồi giáo Số (Islamic Fintech) & Dịch vụ Chia sẻ Toàn cầu", "ECONOMY", 10.4, 14.2, 74.0, 37.0, "Kuala Lumpur dẫn đầu phát hành trái phiếu xanh Sukuk.", "https://www.worldbank.org/en/country/malaysia")
                },
                new() {
                    E("Thiết kế Vi mạch IC (IC Design Parks) & Đóng gói Chip AI Tiên tiến", "SCIENCE", 90.0, 27.5, "Cao · Chiến lược Bán dẫn NSS", "Gia công lắp ráp chip biên thấp", "Đào tạo 60.000 kỹ sư bán dẫn nâng cấp từ ATP lên thiết kế IP.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/malaysia"),
                    E("Năng lượng Mặt trời Lưới Lớn & Xuất khẩu Điện Xanh qua Lưới ASEAN", "ENERGY", 85.0, 23.0, "Rất cao · NETR Malaysia", "Nhiệt điện khí/than cũ", "Cấp điện tái tạo cho cụm Data Center AI Johor.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Nhiên liệu Hàng không SAF từ Dầu ăn Thải & Phụ phẩm Dầu cọ", "ENERGY", 81.0, 22.4, "Cao · Sinh khối sẵn có", "Xuất khẩu dầu cọ thô", "Cung ứng nhiên liệu sạch cho sân bay Changi và KLIA.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Trái phiếu Xanh Hồi giáo Token hóa (Tokenized Green Sukuk)", "ECONOMY", 74.0, 21.0, "Trung bình · SC Malaysia", "Phát hành trái phiếu truyền thống", "Theo dõi hạ tầng chứng khoán số được Ủy ban Chứng khoán Malaysia cấp phép.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Hạ tầng Đường sắt Cao tốc & Cảng Xanh Klang", "SERVICES", 76.0, 16.8, "Rất cao · Logistics ASEAN", "Vận tải đường bộ chậm", "Tăng năng lực trung chuyển eo biển Malacca.", "THEO DÕI", "https://www.adb.org/")
                },
                new() {
                    D("Găng tay Cao su & Nhựa Phổ thông Dư công suất", "INDUSTRY", 5.2, -5.8, "MedTech chuyên dụng & Vật liệu bán dẫn", 72.0, "Cạnh tranh giá khốc liệt sau giai đoạn bùng nổ."),
                    D("Khai thác Dầu mỏ Trên bờ Cạn kiệt", "ENERGY", 4.8, -4.1, "Hóa dầu sạch, CCUS & Điện mặt trời", 75.0, "Chuyển hướng đầu tư sang khí đốt và tái tạo."),
                    D("Gia công Điện tử Lắp ráp Đơn giản", "INDUSTRY", 6.1, -3.5, "Đóng gói chip 3D & Data Center", 80.0, "Thiếu lao động phổ thông thúc đẩy tự động hóa.")
                }),

            // 20. PHILIPPINES (PH)
            new("PH", 495, 66.2, 41.0, "AI-BPO, Fintech & Niken EV +18%", 18.4, "Data Center Tiếng Anh & Địa nhiệt Sạch",
                "Philippines nâng cấp đế chế dịch vụ thuê ngoài BPO lên dịch vụ AI-Agent/KPO giá trị cao, song hành với bùng nổ tiêu dùng số và khai khoáng niken EV.",
                new() {
                    M("Tổng đài Call Center Truyền thống Theo Kịch bản", "SERVICES", 14.8, 1.6, 82.0, "Dịch vụ KPO Chuyên sâu, Thiết kế Số & Vận hành AI", "AI tạo sinh buộc ngành BPO chuyển lên tư vấn y tế, tài chính, kỹ thuật."),
                    M("Tiền mặt & Chuyển tiền Kiều hối Quầy Vật lý", "ECONOMY", 11.4, -1.8, 84.0, "Ví điện tử GCash/Maya & Ngân hàng Số", "Tỷ lệ sử dụng thanh toán số vượt 52% giao dịch bán lẻ."),
                    M("Nông nghiệp Dừa, Chuối Xuất thô", "AGRICULTURE", 9.2, 1.9, 62.0, "Chế biến Thực phẩm Giá trị cao & Thủy sản", "Đầu tư chuỗi lạnh giảm thất thoát bão lũ.")
                },
                new() {
                    R("Fintech Đại chúng (GCash/Maya) & Kinh tế Tiêu dùng Kiều hối Số", "ECONOMY", 13.6, 18.4, 83.0, 35.0, "Dân số trẻ 117 triệu dân đẩy mạnh tín dụng số và thương mại điện tử.", "https://www.worldbank.org/en/country/philippines"),
                    R("Dịch vụ Tri thức Cao cấp (KPO Y tế, Tài chính, Game & Cloud Engineering)", "SERVICES", 16.4, 14.2, 79.0, 33.0, "Lợi thế tiếng Anh bản xứ kết hợp công cụ AI tăng năng suất nhân sự.", "https://www.adb.org/"),
                    R("Chế biến Niken & Coban Cho Chuỗi Pin Xe điện", "INDUSTRY", 8.8, 16.5, 74.0, 26.0, "Trữ lượng niken lớn thứ 2 thế giới sau Indonesia.", "https://www.imf.org/en/Countries/PHL"),
                    R("Hạ tầng 'Build Better More' (Metro Manila, Cầu cảng & Sân bay)", "CONSTRUCTION", 10.5, 14.8, 72.0, 19.0, "Mở khóa tắc nghẽn giao thông vùng Thủ đô.", "https://www.adb.org/"),
                    R("Năng lượng Mặt trời, Gió Ngoài khơi & Địa nhiệt Quốc đảo", "ENERGY", 7.4, 15.6, 75.0, 28.0, "Mở cửa 100% sở hữu nước ngoài cho dự án năng lượng tái tạo.", "https://www.iea.org/")
                },
                new() {
                    E("Trung tâm AI-Augmented CX & Phát triển Phần mềm Toàn cầu", "SCIENCE", 86.0, 23.5, "Trung bình · Nhân lực tiếng Anh", "Call center nhập liệu đơn giản", "Biến 1.7 triệu nhân sự BPO thành lực lượng điều phối AI doanh nghiệp.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/philippines"),
                    E("Điện gió Ngoài khơi & Vi lưới Đảo Lưu trữ Pin BESS", "ENERGY", 83.0, 24.0, "Cao · Hạ tầng điện đảo", "Máy phát diesel giá đắt ở các đảo", "Giảm giá điện công nghiệp hàng đầu ASEAN.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Đóng gói Kiểm thử Bán dẫn Chuyên dụng & Dây điện Ô tô EV", "INDUSTRY", 78.0, 18.6, "Cao · Cụm Laguna-Clark", "Lắp ráp điện tử cũ", "Hưởng lợi từ chiến lược đa dạng hóa chuỗi cung ứng Mỹ - Nhật.", "NÊN ĐẦU TƯ", "https://www.adb.org/"),
                    E("Kiều hối Web3/Tokenized & Play-to-Build Kinh tế Sáng tạo", "ECONOMY", 74.0, 22.0, "Thấp · Cộng đồng số lớn", "Phí chuyển kiều hối 4–6%", "Theo dõi hạ tầng chuyển kiều hối tức thì phí <1% và ví số chuẩn BSP.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Nông nghiệp Thích ứng Khí hậu & Chuỗi lạnh Quần đảo", "AGRICULTURE", 72.0, 15.8, "Trung bình · An ninh lương thực", "Nông nghiệp truyền thống dễ tổn thương bão", "Cơ giới hóa và bảo quản sau thu hoạch.", "THEO DÕI", "https://www.fao.org/")
                },
                new() {
                    D("Call Center Kịch bản Cứng Bị AI Tự động Hóa", "SERVICES", 5.8, -8.4, "KPO Chuyên sâu & Vận hành AI", 81.0, "AI hội thoại thay thế tác vụ cơ bản."),
                    D("Nhiệt điện Than Nhập khẩu Giá cao", "ENERGY", 6.2, -4.6, "Địa nhiệt, Mặt trời & Điện khí LNG", 74.0, "Lệnh tạm dừng cấp phép điện than mới."),
                    D("Xuất khẩu Quặng Niken Thô Không Qua Sơ chế", "INDUSTRY", 4.1, -3.5, "Tinh luyện hợp kim pin EV", 76.0, "Chính sách khuyến khích giữ lại giá trị gia tăng.")
                }),

            // 21. MEXICO (MX)
            new("MX", 1920, 75.4, 46.5, "Nearshoring Bắc Mỹ +21%", 21.2, "Công xưởng EV & Bán dẫn Monterrey",
                "Mexico là ngôi sao Nearshoring số 1 thế giới theo hiệp định USMCA, hút vốn sản xuất ô tô điện, thiết bị y tế và máy chủ AI cho thị trường Mỹ.",
                new() {
                    M("Gia công Lắp ráp Maquiladora Giá rẻ Đơn giản", "INDUSTRY", 15.8, 2.2, 79.0, "Sản xuất Công nghệ cao Tự động hóa (EV/AI Server)", "Nâng cấp từ lắp ráp thủ công sang nhà máy tự động hóa xuất khẩu vào Mỹ."),
                    M("Khai thác Dầu thô Pemex Suy giảm Hiệu suất", "ENERGY", 9.6, -2.5, 68.0, "Hạ tầng Điện Sạch & Khí đốt Công nghiệp", "Khu công nghiệp phía Bắc cần gấp điện sạch để thu hút FDI."),
                    M("Bán lẻ Truyền thống Thiếu Chuỗi Lạnh", "SERVICES", 11.4, 2.4, 71.0, "Thương mại Số (MercadoLibre/Amazon) & Fintech", "Kinh tế số bùng nổ cùng tầng lớp trung lưu công nghiệp.")
                },
                new() {
                    R("Công xưởng Nearshoring Ô tô, Xe điện & Linh kiện Bắc Mỹ (USMCA)", "INDUSTRY", 21.4, 21.2, 86.0, 26.0, "Mexico vượt Trung Quốc trở thành đối tác xuất khẩu hàng hóa số 1 vào Hoa Kỳ.", "https://www.imf.org/en/Countries/MEX"),
                    R("Cụm Khu công nghiệp Thông minh & Logistics Xuyên biên giới Texas", "CONSTRUCTION", 12.2, 18.4, 82.0, 32.0, "Tỷ lệ lấp đầy KCN tại Monterrey, Bajío, Tijuana đạt >97%.", "https://www.worldbank.org/en/country/mexico"),
                    R("Sản xuất Thiết bị Y tế & Hàng không (Querétaro/Tijuana)", "HEALTHCARE", 8.4, 15.8, 76.0, 34.0, "Nhà cung cấp thiết bị y tế lớn nhất cho bệnh viện Hoa Kỳ.", "https://www.oecd.org/en/countries/mexico.html"),
                    R("Fintech Thanh toán & Kiều hối Số Mỹ - Mexico (Nu/MercadoPago)", "ECONOMY", 10.6, 17.5, 79.0, 38.0, "Số hóa dòng kiều hối >63 tỷ USD/năm.", "https://www.bis.org/"),
                    R("Lắp ráp Máy chủ AI & Điện tử Công nghiệp", "SCIENCE", 8.9, 20.4, 81.0, 28.0, "Các hãng Đài Loan đặt cụm sản xuất máy chủ AI ngay sát biên giới Mỹ.", "https://www.weforum.org/")
                },
                new() {
                    E("Hệ sinh thái Đóng gói Bán dẫn & Linh kiện AI Bắc Mỹ", "SCIENCE", 87.0, 26.0, "Rất cao · Cộng hưởng CHIPS Act Mỹ", "Nhập khẩu linh kiện bán dẫn từ châu Á", "Trở thành mắt xích đóng gói kiểm thử chip cho cụm Fab Arizona/Texas.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/mexico.html"),
                    E("Hạ tầng Điện Mặt trời Công nghiệp, BESS & Tái chế Nước Công nghiệp", "ENERGY", 85.0, 24.5, "Cao · Giải quyết nút thắt KCN", "Lưới điện quá tải & thiếu nước miền Bắc", "Cung cấp điện sạch và xử lý nước tuần hoàn cho nhà máy FDI.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Hành lang Đường sắt & Cảng Liên đại dương Tehuantepec", "SERVICES", 78.0, 19.0, "Rất cao · Thay thế một phần kênh Panama", "Vận tải ùn tắc qua kênh đào Panama", "Kết nối trực tiếp Đại Tây Dương và Thái Bình Dương.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/mexico"),
                    E("Robotics & Tự động hóa Nhà máy Ô tô", "INDUSTRY", 82.0, 22.8, "Cao · Cạnh tranh năng suất", "Lắp ráp thủ công", "Tăng năng suất dây chuyền xuất khẩu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Thanh toán Kiều hối Token hóa & Stablecoin US-MX", "ECONOMY", 74.0, 23.5, "Trung bình · Hành lang kiều hối #2 TG", "Phí chuyển tiền ngoại hối truyền thống", "Theo dõi hạ tầng thanh toán tức thì xuyên biên giới Mỹ - Mexico.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Khai thác Dầu thô Trên bờ Hiệu suất thấp", "ENERGY", 4.8, -5.2, "Khí tự nhiên nhập khẩu & Điện mặt trời", 72.0, "Sản lượng mỏ cũ suy giảm liên tục."),
                    D("Lắp ráp Dệt may Phổ thông", "INDUSTRY", 4.4, -4.6, "Linh kiện ô tô, hàng không & y tế", 78.0, "Chuyển sang sản phẩm giá trị cao hơn."),
                    D("Giao dịch Tiền mặt B2B Biên giới", "ECONOMY", 5.1, -6.1, "Fintech & Ngân hàng số", 80.0, "Số hóa thương mại xuyên biên giới.")
                }),

            // 22. CANADA (CA)
            new("CA", 2280, 66.4, 36.5, "AI Sâu, Khoáng sản Pin & Thủy điện +17%", 17.6, "Điện toán AI Thủy điện Sạch & Lithium Bắc Mỹ",
                "Canada kết hợp nguồn thủy điện sạch khổng lồ, trữ lượng khoáng sản pin (niken/kali/uranium) và cái nôi nghiên cứu AI học sâu Toronto-Montreal.",
                new() {
                    M("Khai thác Dầu cát (Oil Sands) Phát thải Carbon Cao", "ENERGY", 12.4, 0.8, 69.0, "Thu giữ Carbon CCUS, Khoáng sản Pin & Thủy điện", "Áp lực ESG từ Bắc Mỹ và châu Âu."),
                    M("Sản xuất Ô tô Xăng Ontario Truyền thống", "INDUSTRY", 9.6, 1.1, 76.0, "Chuỗi Pin EV Bắc Mỹ (Stellantis/VW/Honda)", "Chuyển đổi nhà máy sang xe điện và cell pin."),
                    M("Ngân hàng Thế chấp & Bán lẻ Truyền thống", "ECONOMY", 13.8, 2.0, 62.0, "Fintech & Dịch vụ Tài chính Số", "Tăng trưởng ổn định nhưng bão hòa nội địa.")
                },
                new() {
                    R("Nghiên cứu AI Học sâu (Toronto/Montreal) & Data Center Thủy điện Không Carbon", "SCIENCE", 11.4, 21.8, 82.0, 46.0, "Nguồn thủy điện Quebec/BC giá rẻ thu hút siêu cụm đào tạo AI.", "https://www.oecd.org/en/countries/canada.html"),
                    R("Khai khoáng & Tinh chế Khoáng sản Pin IRA (Niken, Coban, Lithium, Kali)", "ENERGY", 12.8, 17.6, 78.0, 32.0, "Nguồn cung khoáng sản sạch chuẩn ESG cho Bắc Mỹ.", "https://www.iea.org/countries/canada"),
                    R("Sản xuất Pin Xe điện Ontario & Vật liệu Cực âm", "INDUSTRY", 9.5, 19.4, 80.0, 25.0, "Hưởng lợi trực tiếp từ chuỗi cung ứng USMCA.", "https://www.imf.org/en/Countries/CAN"),
                    R("Điện Hạt nhân CANDU & Lò Phản ứng Nhỏ SMR Đầu tiên G7", "ENERGY", 8.2, 15.8, 75.0, 33.0, "Ontario dẫn đầu triển khai thương mại SMR tại Bắc Mỹ.", "https://www.world-nuclear.org/"),
                    R("Nông nghiệp Chính xác, Kali Phân bón & Lâm nghiệp Tuần hoàn", "AGRICULTURE", 7.4, 10.6, 68.0, 27.0, "Xuất khẩu ngũ cốc và kali hàng đầu thế giới.", "https://www.fao.org/")
                },
                new() {
                    E("Siêu Cụm AI Tiết kiệm Carbon (Sovereign AI Compute Fund)", "SCIENCE", 88.0, 27.5, "Rất cao · Thủy điện sạch", "Data center chạy điện hóa thạch", "Đào tạo mô hình AI nền tảng dùng 99% điện tái tạo/hạt nhân.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/canada.html"),
                    E("Điện Hạt nhân SMR Thương mại Darlington & Uranium Tinh chế", "ENERGY", 86.0, 23.4, "Rất cao · Cameco + OPG", "Nhiệt điện khí công nghiệp", "Xuất khẩu công nghệ SMR và nhiên liệu uranium sạch.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Thu giữ Carbon Trực tiếp (DAC) & Hydro Xanh Xuất khẩu Đại Tây Dương", "ENERGY", 79.0, 21.8, "Cao · Hạ tầng năng lượng sạch", "Phát thải dầu khí truyền thống", "Hợp tác hành lang hydro với Đức.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/canada"),
                    E("Y sinh AI & Công nghệ Lượng tử (Waterloo/Vancouver)", "SCIENCE", 77.0, 24.0, "Cao · DeepTech", "Nghiên cứu dược phẩm truyền thống", "Khám phá vật liệu pin và thuốc mới bằng máy tính lượng tử.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Tokenization Quỹ Tổ chức & Thanh toán Liên ngân hàng (Project Jasper)", "ECONOMY", 71.0, 19.5, "Trung bình · Bank of Canada", "Thanh toán liên ngân hàng truyền thống", "Theo dõi hạ tầng tài chính số bán buôn.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Khai thác Dầu cát Không Thu giữ Carbon", "ENERGY", 5.8, -4.5, "CCUS & Khoáng sản Pin", 70.0, "Chi phí thuế carbon tăng dần."),
                    D("Gỗ Xẻ Thô & Giấy Báo Truyền thống", "INDUSTRY", 4.1, -5.8, "Vật liệu xây dựng gỗ kỹ thuật Mass Timber", 73.0, "Chuyển sang gỗ xây dựng xanh thay thép/xi măng."),
                    D("Bán lẻ Cửa hàng Truyền thống", "SERVICES", 5.5, -3.1, "TMĐT & Dịch vụ Số", 69.0, "Thị trường bán lẻ chuyển sang số.")
                }),

            // 23. THỔ NHĨ KỲ (TR)
            new("TR", 1340, 70.4, 41.0, "Hub Hàng không, UAV & Nearshoring +18%", 18.2, "Cầu nối Năng lượng Á-Âu & Robotics",
                "Thổ Nhĩ Kỳ tận dụng vị trí ngã ba Châu Âu – Nga – Trung Đông để bứt phá về Hàng không Istanbul, Cơ khí Quốc phòng UAV và Sản xuất Nearshoring cho EU.",
                new() {
                    M("Dệt may Gia công Giá rẻ", "INDUSTRY", 13.4, 1.5, 72.0, "Thời trang Nhanh Thiết kế Cao & Cơ khí Chính xác", "Chi phí tăng đẩy dệt may đơn giản sang Ai Cập/Bangladesh."),
                    M("Xây dựng Bất động sản Dân dụng Truyền thống", "CONSTRUCTION", 10.6, 2.2, 65.0, "Hạ tầng Giao thông, Tái thiết Kháng chấn & Đô thị Xanh", "Nâng cấp tiêu chuẩn xây dựng chống động đất và hạ tầng logistics."),
                    M("Du lịch Trọn gói Giá rẻ Biển Địa Trung Hải", "SERVICES", 11.8, 2.8, 67.0, "Hub Hàng không Istanbul & Du lịch Y tế/Di sản", "Thẩm mỹ y khoa và trung chuyển hàng không tăng trưởng mạnh.")
                },
                new() {
                    R("Công nghiệp Quốc phòng, UAV Tự hành & Cơ khí Hàng không (Baykar/TAI)", "INDUSTRY", 10.4, 24.5, 84.0, 34.0, "Xuất khẩu UAV và hệ thống quốc phòng sang hơn 30 quốc gia.", "https://www.oecd.org/en/countries/turkiye.html"),
                    R("Hub Hàng không & Logistics Trung chuyển Biển Đen – Địa Trung Hải", "SERVICES", 14.2, 16.4, 79.0, 29.0, "Sân bay Istanbul và Turkish Airlines trở thành siêu trung tâm kết nối Á-Âu-Phi.", "https://www.worldbank.org/en/country/turkey"),
                    R("Sản xuất Nearshoring Ô tô Điện (Togg), Điện gia dụng & Linh kiện EU", "INDUSTRY", 15.8, 13.8, 76.0, 23.0, "Liên minh hải quan EU giúp Thổ Nhĩ Kỳ cung ứng nhanh cho Tây Âu.", "https://www.imf.org/en/Countries/TUR"),
                    R("Du lịch Y tế, Chăm sóc Sức khỏe & Thương mại Điện tử Khu vực", "HEALTHCARE", 8.6, 18.2, 74.0, 36.0, "Trendyol và du lịch thẩm mỹ/nha khoa thu hút khách toàn cầu.", "https://www.who.int/"),
                    R("Năng lượng Mặt trời, Địa nhiệt & Hành lang Trung chuyển Khí đốt", "ENERGY", 8.2, 15.4, 73.0, 27.0, "Phát triển nhanh công suất tái tạo giảm nhập khẩu năng lượng.", "https://www.iea.org/countries/turkiye")
                },
                new() {
                    E("Hệ thống Tự hành Hàng không/Hải quân AI & Đóng tàu Thông minh", "INDUSTRY", 88.0, 26.5, "Cao · Hệ sinh thái công nghệ Istanbul/Ankara", "Khí tài cơ khí truyền thống", "Kết hợp phần mềm AI và cơ khí chính xác chi phí cạnh tranh.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/turkiye.html"),
                    E("Trung tâm Pin Xe điện & Thép Xanh Xuất khẩu sang EU (CBAM)", "ENERGY", 82.0, 21.8, "Rất cao · Chuỗi ô tô EU", "Thép lò điện cũ phát thải cao", "Cung ứng thép xanh và pin EV đáp ứng chuẩn carbon EU.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/turkiye"),
                    E("Hành lang Đường sắt Trung tâm (Middle Corridor) Nối Trung Á – EU", "SERVICES", 80.0, 19.5, "Rất cao · Kết nối Baku-Tbilisi-Kars", "Vận tải biển vòng qua Kênh Suez/Bắc", "Rút ngắn thời gian vận tải Á-Âu xuống còn 12–15 ngày.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Fintech & Tài sản Số Thanh toán Đa tiền tệ Vùng Biển Đen", "ECONOMY", 75.0, 24.0, "Thấp · Nhu cầu phòng hộ lạm phát", "Giao dịch tiền mặt chi phí cao", "Theo dõi khung quản lý tài sản số mới ban hành tại Thổ Nhĩ Kỳ.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Game Studio, Phần mềm AI & Fintech Thổ Nhĩ Kỳ", "SCIENCE", 77.0, 22.4, "Thấp · Tài năng kỹ sư trẻ", "Gia công phần mềm nhỏ lẻ", "Istanbul trở thành trung tâm game di động hàng đầu EMEA.", "NÊN ĐẦU TƯ", "https://www.weforum.org/")
                },
                new() {
                    D("Dệt may Gia công Cắt-May Giá rẻ", "INDUSTRY", 6.8, -5.4, "Thiết kế thời trang số & Nearshoring kỹ thuật", 72.0, "Mất lợi thế lương thấp trước Ai Cập và Nam Á."),
                    D("Nhiệt điện Than Nhập khẩu", "ENERGY", 5.2, -4.2, "Mặt trời, Gió, Địa nhiệt & Hạt nhân Akkuyu", 75.0, "Giảm phụ thuộc nhập khẩu nhiên liệu hóa thạch."),
                    D("Thương mại Bất động sản Đầu cơ Đô thị Cũ", "CONSTRUCTION", 4.6, -3.8, "Khu công nghiệp & Hạ tầng logistics", 68.0, "Siết tín dụng chống lạm phát.")
                }),

            // 24. BA LAN (PL)
            new("PL", 915, 73.2, 42.5, "Pin EV, Logistics & IT EU +18%", 18.6, "Tái thiết Ukraine & Điện hạt nhân Ba Lan",
                "Ba Lan là động cơ tăng trưởng số 1 Đông Âu: trung tâm sản xuất pin EV lớn nhất EU, cửa ngõ tái thiết Ukraine và trung tâm kỹ sư phần mềm R&D.",
                new() {
                    M("Nhiệt điện Than Đá Truyền thống (Silesia)", "ENERGY", 12.8, -5.2, 81.0, "Điện gió Biển Baltic, Mặt trời & Điện Hạt nhân mới", "Ba Lan tăng tốc khử carbon lưới điện nhanh nhất Trung-Đông Âu."),
                    M("Nông nghiệp Hộ nhỏ Truyền thống", "AGRICULTURE", 8.4, 1.4, 66.0, "Chế biến Thực phẩm Chuẩn EU & AgriTech", "Tích tụ ruộng đất và cơ giới hóa xuất khẩu sang Tây Âu."),
                    M("Lắp ráp Hàng gia dụng Phổ thông", "INDUSTRY", 11.2, 2.0, 74.0, "Pin Xe điện, Robotics & Trung tâm R&D Phần mềm", "Chuyển lên chuỗi giá trị công nghệ cao.")
                },
                new() {
                    R("Sản xuất Pin Xe điện (LG Energy Solution) & Linh kiện EV EU", "ENERGY", 13.4, 19.6, 84.0, 26.0, "Ba Lan xuất khẩu >60% sản lượng pin lithium-ion của Liên minh Châu Âu.", "https://www.worldbank.org/en/country/poland"),
                    R("Trung tâm Phần mềm R&D, Cloud & AI Kỹ thuật của Tây Âu/Mỹ", "SCIENCE", 11.2, 18.6, 82.0, 44.0, "Warsaw, Krakow, Wroclaw quy tụ hơn 450.000 kỹ sư công nghệ cao.", "https://www.oecd.org/en/countries/poland.html"),
                    R("Siêu Hub Logistics Đông Âu, Kho vận Tự động & Cảng Gdańsk", "SERVICES", 14.5, 16.2, 79.0, 28.0, "Cảng nước sâu Baltic và đường cao tốc kết nối trực tiếp Đức – Ukraine.", "https://www.imf.org/en/Countries/POL"),
                    R("Công nghiệp Quốc phòng & Hạ tầng Năng lượng Sạch", "INDUSTRY", 10.6, 21.4, 81.0, 29.0, "Chi tiêu quốc phòng >4% GDP thúc đẩy sản xuất cơ khí và công nghệ.", "https://www.oecd.org/en/countries/poland.html"),
                    R("Fintech Thanh toán BLIK & Ngân hàng Số Trung Âu", "ECONOMY", 9.8, 15.4, 75.0, 36.0, "Hệ thống thanh toán BLIK chuẩn hóa thị trường bán lẻ số.", "https://www.bis.org/")
                },
                new() {
                    E("Hạ tầng Vật liệu, Năng lượng & Logistics Tái thiết Ukraine", "CONSTRUCTION", 90.0, 27.5, "Rất cao · Cửa ngõ hậu cần duy nhất", "Vận tải rời rạc chậm trễ", "Cảng cạn, đường sắt khổ chuẩn EU và cung ứng vật liệu xây dựng xanh.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/poland"),
                    E("Điện gió Ngoài khơi Biển Baltic & Nhà máy Hạt nhân Đầu tiên", "ENERGY", 87.0, 24.0, "Rất cao · Thay thế than Silesia", "Nhiệt điện than phát thải cao", "Cung cấp điện nền sạch cho sản xuất pin và Data Center.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/poland"),
                    E("Trung tâm Đóng gói Bán dẫn (Intel Wroclaw Ecosystem) & Robotics", "SCIENCE", 82.0, 22.8, "Rất cao · EU Chips Act", "Nhập khẩu chip từ châu Á", "Phát triển nhân lực và chuỗi cung ứng phòng sạch Đông Âu.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/poland.html"),
                    E("An ninh mạng Hạ tầng Trọng yếu & AI Quốc phòng EU", "SCIENCE", 84.0, 25.0, "Cao · Phòng thủ sườn Đông", "Hệ thống IT phân mảnh", "Bảo vệ lưới điện, viễn thông và chuỗi cung ứng.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Thanh toán Số & Tokenization Quỹ Đổi mới Trung Âu", "ECONOMY", 72.0, 20.5, "Trung bình · Khung MiCA EU", "Giao dịch ngoại tệ Zloty-Euro phí cao", "Theo dõi áp dụng chuẩn MiCA tài sản số toàn EU.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Khai thác Than Đá & Nhiệt điện Than Silesia", "ENERGY", 7.2, -9.4, "Điện gió Baltic, Mặt trời & Hạt nhân", 84.0, "Mất tính cạnh tranh do giá tín chỉ carbon EU ETS."),
                    D("Vận tải Đường bộ Phổ thông Thiếu Tự động hóa", "SERVICES", 5.4, -3.2, "Logistics đa phương thức & Kho robot", 74.0, "Thiếu tài xế buộc đầu tư đường sắt và kho tự động."),
                    D("Canh tác Nông nghiệp Nhỏ lẻ Không Chuẩn Xanh", "AGRICULTURE", 4.1, -3.8, "AgriTech chính xác", 68.0, "Cạnh tranh nông sản quy mô lớn.")
                }),

            // 25. HÀ LAN (NL)
            new("NL", 1220, 74.4, 41.0, "Quang khắc Chip EUV & AgriTech +21%", 21.0, "Photonics Lượng tử & Hydro Rotterdam",
                "Hà Lan giữ độc quyền công nghệ quang khắc bán dẫn (ASML), là cửa ngõ cảng Rotterdam vào châu Âu và hình mẫu nông nghiệp công nghệ cao.",
                new() {
                    M("Khai thác Khí đốt Groningen (Đã Đóng cửa)", "ENERGY", 4.2, -25.0, 92.0, "Điện gió Biển Bắc, Hydro Xanh & Nhập LNG Rotterdam", "Đóng mỏ khí đất liền chuyển toàn bộ sang năng lượng sạch và cảng nhập khẩu."),
                    M("Chăn nuôi Công nghiệp Mật độ cao Truyền thống", "AGRICULTURE", 6.8, -3.4, 74.0, "Nông nghiệp Nhà kính Chính xác & Protein Thực vật", "Giảm phát thải nitơ bằng công nghệ nông nghiệp tuần hoàn."),
                    M("Kho vận Cảng Thủ công", "SERVICES", 11.4, 2.1, 78.0, "Siêu cảng Thông minh Rotterdam & Hải quan Số", "Tự động hóa 100% bến cảng biển sâu.")
                },
                new() {
                    R("Thiết bị Quang khắc Bán dẫn EUV/High-NA & Chuỗi ASML (Eindhoven)", "SCIENCE", 16.4, 21.0, 88.0, 51.0, "Nút thắt công nghệ quan trọng nhất của toàn bộ ngành chip AI thế giới.", "https://www.oecd.org/en/countries/netherlands.html"),
                    R("Cảng Biển Rotterdam, Logistics Chuỗi Lạnh & Cửa ngõ Năng lượng EU", "SERVICES", 18.2, 12.6, 80.0, 31.0, "Tiếp nhận phần lớn hàng hóa TMĐT, LNG và hydro nhập khẩu cho Đức/EU.", "https://www.worldbank.org/"),
                    R("Nông nghiệp Nhà kính Chính xác, Giống Cây trồng & Robot Nông trại", "AGRICULTURE", 8.8, 13.4, 76.0, 35.0, "Nước xuất khẩu nông sản giá trị cao top 2 thế giới dù diện tích rất nhỏ.", "https://www.fao.org/"),
                    R("Fintech Thanh toán Toàn cầu (Adyen) & Dịch vụ Đám mây", "ECONOMY", 12.5, 16.8, 79.0, 44.0, "Amsterdam là trung tâm hạ tầng thanh toán và kết nối internet lớn nhất EU.", "https://www.bis.org/"),
                    R("Điện gió Ngoài khơi Biển Bắc & Kỹ thuật Đê điều Thích ứng Khí hậu", "ENERGY", 7.8, 17.5, 77.0, 32.0, "Xuất khẩu giải pháp phòng chống ngập lụt đô thị toàn cầu.", "https://www.iea.org/")
                },
                new() {
                    E("Máy Quang khắc High-NA EUV (<2nm) & Chip Quang tử (Photonics)", "SCIENCE", 94.0, 29.0, "Rất cao · Brainport Eindhoven", "Quang khắc bước sóng cũ", "Thế hệ chip 1nm và truyền dẫn quang học cho AI.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/netherlands.html"),
                    E("Hub Nhập khẩu Hydro Xanh & Nhiên liệu Tàu biển Sạch Rotterdam", "ENERGY", 87.0, 25.5, "Rất cao · Cửa ngõ Đức-EU", "Nhập khẩu dầu thô & than qua cảng", "Đường ống Delta Rhine Corridor bơm hydro xanh thẳng tới công nghiệp Đức.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Điện toán Lượng tử (QuTech Delft) & Bảo mật Mạng EU", "SCIENCE", 82.0, 27.0, "Cao · Đại học Delft", "Hệ thống tính toán cổ điển", "Thương mại hóa bộ xử lý lượng tử và internet lượng tử.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Thực phẩm Lên men Chính xác & Nông nghiệp Không Phát thải Nitơ", "AGRICULTURE", 79.0, 20.5, "Trung bình · Wageningen Food Valley", "Chăn nuôi thâm dụng đất", "Xuất khẩu công nghệ nhà kính tuần hoàn sang Trung Đông và châu Á.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Thanh toán Chứng khoán & Tài sản Thực Token hóa Chuẩn MiCA", "ECONOMY", 74.0, 21.8, "Trung bình · AFM/DNB", "Thanh toán T+2 truyền thống", "Theo dõi hạ tầng lưu ký tài sản số châu Âu tại Amsterdam.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Khai thác Khí đốt Nội địa Groningen", "ENERGY", 2.1, -22.0, "Điện gió Biển Bắc & Hydro Rotterdam", 92.0, "Đóng cửa hoàn toàn để bảo vệ an toàn địa chất."),
                    D("Chăn nuôi Truyền thống Phát thải Nitơ cao", "AGRICULTURE", 4.6, -5.2, "AgriTech nhà kính & Protein thay thế", 75.0, "Quy định môi trường nghiêm ngặt của EU."),
                    D("Trung tâm Dữ liệu Không Dùng Điện Xanh", "SCIENCE", 3.5, -4.4, "Green Data Center gắn lưới gió biển", 81.0, "Hạn chế cấp phép lưới điện cho DC tiêu tốn điện.")
                }),

            // 26. THỤY SĨ (CH)
            new("CH", 940, 68.8, 34.0, "BioPharma, WealthTech & Crypto Valley +16%", 16.5, "Y học Cá thể hóa & RWA Tokenization",
                "Thụy Sĩ giữ đỉnh cao toàn cầu về Dược phẩm Sinh học (Roche/Novartis), Quản lý Gia sản, Cơ khí chính xác và là thủ phủ đổi mới Web3 Crypto Valley (Zug).",
                new() {
                    M("Ngân hàng Bí mật Truyền thống Giấy tờ", "ECONOMY", 17.5, 1.4, 78.0, "WealthTech AI, ESG & Tài sản Số Tổ chức", "Minh bạch hóa dữ liệu và số hóa quản lý tài sản thế hệ mới."),
                    M("Sản xuất Đồng hồ Cơ Khối lượng Phổ thông", "INDUSTRY", 8.2, 0.9, 64.0, "Đồng hồ Xa xỉ Độc bản & Vi cơ khí Y tế/Bán dẫn", "Tập trung phân khúc siêu sang và chuyển kỹ năng vi cơ khí sang MedTech."),
                    M("Hóa chất Công nghiệp Truyền thống Basel", "INDUSTRY", 9.4, 1.8, 72.0, "Sinh học Phân tử & Liệu pháp Gen", "Basel chuyển mình thành thủ phủ BioPharma toàn cầu.")
                },
                new() {
                    R("Dược phẩm Sinh học, Ung thư học & Liệu pháp Tế bào (Roche/Novartis/Lonza)", "HEALTHCARE", 18.6, 15.8, 82.0, 52.0, "Biên lợi nhuận cao nhất thế giới và dẫn đầu R&D thuốc thế hệ mới.", "https://www.oecd.org/en/countries/switzerland.html"),
                    R("Cụm Crypto Valley Zug, Ngân hàng Tài sản số (Sygnum/SIX SDX) & RWA", "ECONOMY", 9.8, 22.4, 84.0, 46.0, "Sở giao dịch SIX SDX và khung luật DLT đưa Thụy Sĩ dẫn đầu token hóa trái phiếu.", "https://www.bis.org/"),
                    R("Cơ khí Siêu chính xác, Robotics & Thiết bị Đo lường (ABB)", "INDUSTRY", 13.4, 12.2, 74.0, 35.0, "Linh kiện tự động hóa không thể thiếu cho nhà máy toàn cầu.", "https://www.imf.org/en/Countries/CHE"),
                    R("Quản lý Tài sản Tư nhân Toàn cầu & Tài chính Bền vững", "ECONOMY", 17.2, 11.4, 75.0, 48.0, "Trung tâm tài sản xuyên biên giới số 1 thế giới.", "https://www.oecd.org/en/countries/switzerland.html"),
                    R("Nghiên cứu AI & Robotics (ETH Zurich / EPFL)", "SCIENCE", 10.6, 17.8, 80.0, 45.0, "Tỷ lệ bằng sáng chế AI và drone/robot trên đầu người cao nhất châu Âu.", "https://www.weforum.org/")
                },
                new() {
                    E("Hệ sinh thái RWA Tokenization & Thanh toán Wholesale CBDC (Project Helvetia)", "ECONOMY", 91.0, 27.5, "Cao · SNB + SIX SDX", "Lưu ký chứng khoán truyền thống", "Thụy Sĩ dẫn đầu thanh toán trái phiếu token hóa bằng tiền ngân hàng trung ương.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/publ/arpdf/ar2024e3.htm"),
                    E("Thuốc Sinh học Tích hợp AI & Liệu pháp Tế bào CAR-T Cá thể hóa", "HEALTHCARE", 89.0, 24.0, "Rất cao · Basel BioTech", "Hóa trị đại trà", "Lonza mở rộng năng lực CDMO sinh học toàn cầu.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Robotics Tác chiến Môi trường Khắc nghiệt & Drone Tự hành ETH", "SCIENCE", 84.0, 23.5, "Cao · ETH Spin-offs", "Kiểm tra hạ tầng thủ công", "Robot bốn chân và UAV kiểm tra đường hầm, giàn khoan.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Thủy điện Tích năng (Pumped Hydro) Làm 'Pin Dự phòng' cho Châu Âu", "ENERGY", 81.0, 18.0, "Rất cao · Địa hình Alps", "Biến động điện gió/mặt trời EU", "Tích trữ điện dư từ Đức/Ý và bán lại giờ cao điểm.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Công nghệ Thu giữ Carbon Trực tiếp (Climeworks)", "ENERGY", 78.0, 26.0, "Cao · ClimateTech Zurich", "Phát thải hàng không khó khử", "Bán tín chỉ loại bỏ carbon vĩnh viễn cho các hãng công nghệ lớn.", "NÊN ĐẦU TƯ", "https://www.iea.org/")
                },
                new() {
                    D("Môi giới Tài chính Thủ công Không Số hóa", "ECONOMY", 5.2, -4.5, "WealthTech AI & DLT Bank", 80.0, "Tự động hóa quản lý danh mục và tuân thủ."),
                    D("Đồng hồ & Linh kiện Cơ khí Phổ thông", "INDUSTRY", 4.4, -3.2, "Đồng hồ xa xỉ & MedTech siêu chính xác", 71.0, "Đồng hồ thông minh chiếm phân khúc trung bình."),
                    D("Lò phản ứng Hạt nhân Cũ Ngừng Gia hạn", "ENERGY", 3.8, -4.0, "Thủy điện tích năng & Mặt trời Alps", 76.0, "Chuyển sang năng lượng tái tạo vùng núi.")
                }),

            // 27. Ý (IT)
            new("IT", 2420, 61.8, 33.5, "Cơ khí, Dược & Du lịch Cao cấp +14%", 14.4, "Tự động hóa Đóng gói & Năng lượng Địa Trung Hải",
                "Ý bảo vệ lợi thế cơ khí chính xác miền Bắc (Lombardy-Emilia), dược phẩm sinh học và du lịch di sản, đồng thời số hóa khối doanh nghiệp gia đình SME.",
                new() {
                    M("Dệt may & Nội thất Thủ công Thiếu Tự động hóa", "INDUSTRY", 11.4, 1.2, 65.0, "Thời trang Xa xỉ Số hóa & Vật liệu Bền vững", "Giữ thương hiệu xa xỉ, tự động hóa khâu thiết kế và sản xuất."),
                    M("Xây dựng Hạ tầng Dân dụng Cũ", "CONSTRUCTION", 8.6, 1.8, 63.0, "Cải tạo Tiết kiệm Năng lượng & Hạ tầng Đường sắt", "Tận dụng quỹ phục hồi NRRP của EU."),
                    M("Bán lẻ Truyền thống Phân mảnh", "SERVICES", 12.2, 1.4, 67.0, "Du lịch Trải nghiệm & Xuất khẩu Ẩm thực D2C", "Số hóa kênh bán lẻ SME.")
                },
                new() {
                    R("Cơ khí Chế tạo Máy Đóng gói Tự động, Robot & Ô tô Hiệu suất cao", "INDUSTRY", 16.4, 12.6, 75.0, 31.0, "'Packaging Valley' tại Bologna dẫn đầu thế giới về máy đóng gói dược phẩm và thực phẩm.", "https://www.oecd.org/en/countries/italy.html"),
                    R("Dược phẩm & Thiết bị Y tế Xuất khẩu Châu Âu", "HEALTHCARE", 11.2, 14.4, 73.0, 39.0, "Ý là trung tâm sản xuất dược phẩm hàng đầu của Liên minh Châu Âu.", "https://www.imf.org/en/Countries/ITA"),
                    R("Du lịch Di sản Cao cấp, Thời trang Xa xỉ & Kinh tế Biển", "SERVICES", 17.8, 13.2, 71.0, 44.0, "Doanh thu du lịch và hàng xa xỉ lập kỷ lục mới.", "https://www.worldbank.org/"),
                    R("Điện Mặt trời Miền Nam, Lưới điện Kết nối Bắc Phi & Đóng tàu Du thuyền", "ENERGY", 8.4, 15.2, 74.0, 26.0, "Tận dụng vị trí trung tâm Địa Trung Hải kết nối năng lượng sạch châu Phi.", "https://www.iea.org/countries/italy"),
                    R("Fintech Số hóa SME & Hàng không Vũ trụ Leonardo", "ECONOMY", 10.5, 13.8, 72.0, 34.0, "Chuyển đổi số khối doanh nghiệp gia đình nhờ gói Transition 5.0.", "https://www.oecd.org/en/countries/italy.html")
                },
                new() {
                    E("Cáp điện & Đường ống Hydro Địa Trung Hải (Ý – Bắc Phi – Đức)", "ENERGY", 84.0, 22.5, "Rất cao · Kế hoạch Mattei", "Khí đốt nhập khẩu truyền thống", "Biến miền Nam Ý thành hub tiếp nhận năng lượng sạch cho EU.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/italy"),
                    E("Công nghiệp 5.0: Máy móc Tích hợp AI & Tiết kiệm Năng lượng", "INDUSTRY", 82.0, 19.8, "Cao · Gói tín dụng thuế EU", "Máy công cụ tiêu tốn điện", "Nâng cấp dây chuyền sản xuất cho toàn bộ châu Âu.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/italy.html"),
                    E("Cụm Sản xuất Chip Công suất SiC (STMicroelectronics Catania)", "SCIENCE", 80.0, 21.4, "Rất cao · Sicily Fab", "Chip silicon hiệu suất thấp cho EV", "Sản xuất wafer Silicon Carbide 200mm cho xe điện châu Âu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Công nghệ Vũ trụ & Vệ tinh Quan sát Trái đất (Thales Alenia/Avio)", "SCIENCE", 76.0, 18.5, "Cao · Chuỗi không gian EU", "Viễn thám chi phí cao", "Phát triển dịch vụ dữ liệu nông nghiệp và khí hậu.", "NÊN ĐẦU TƯ", "https://www.oecd.org/"),
                    E("Tokenization Trái phiếu Doanh nghiệp SME & Tài sản Di sản", "ECONOMY", 70.0, 19.0, "Trung bình · Khung MiCA/Consob", "Tín dụng ngân hàng chậm cho SME", "Theo dõi phát hành trái phiếu số chuẩn MiCA tại Milan.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Sản xuất Dệt may & Da giày Phổ thông Giá rẻ", "INDUSTRY", 5.8, -4.6, "Thời trang xa xỉ & Tự động hóa", 68.0, "Không cạnh tranh được chi phí với châu Á."),
                    D("Nhiệt điện Khí & Dầu Già cỗi", "ENERGY", 5.4, -5.2, "Mặt trời Sicily & Điện gió ngoài khơi", 74.0, "Lộ trình giảm phát thải EU."),
                    D("Ngân hàng Chi nhánh Vật lý Dư thừa", "ECONOMY", 4.9, -4.1, "Ngân hàng số & Fintech SME", 72.0, "Tối ưu hóa mạng lưới chi nhánh.")
                }),

            // 28. TÂY BAN NHA (ES)
            new("ES", 1790, 67.2, 37.0, "Mặt trời, Hydro & Du lịch +17%", 17.5, "Hydro Xanh Iberia & Data Center Địa Trung Hải",
                "Tây Ban Nha tận dụng nắng gió dồi dào trở thành cường quốc điện tái tạo giá rẻ nhất Tây Âu, thu hút pin EV, Data Center và dẫn đầu du lịch MICE.",
                new() {
                    M("Xây dựng Bất động sản Nghỉ dưỡng Chu kỳ cũ", "CONSTRUCTION", 10.4, 2.0, 66.0, "Hạ tầng Xanh, Nhà ở Cho thuê Đô thị & Data Center", "Chuyển sang bất động sản công nghiệp và trung tâm dữ liệu."),
                    M("Ngân hàng Truyền thống & Mạng lưới Chi nhánh", "ECONOMY", 12.2, 1.8, 73.0, "Fintech Mỹ Latinh & Thanh toán Bizum", "Các ngân hàng Tây Ban Nha mở rộng ngân hàng số sang Mỹ Latinh."),
                    M("Nông nghiệp Tưới tiêu Tiêu tốn Nước", "AGRICULTURE", 7.8, 1.1, 70.0, "AgriTech Tái sử dụng Nước & Nhà kính Almería", "Ứng dụng cảm biến độ ẩm chống hạn hán.")
                },
                new() {
                    R("Điện Mặt trời, Gió & Giá điện Sạch Thấp Nhất Tây Âu", "ENERGY", 11.4, 19.8, 84.0, 29.0, "Tỷ lệ điện tái tạo vượt 55% giúp thu hút công nghiệp nặng xanh từ Bắc Âu.", "https://www.iea.org/countries/spain"),
                    R("Du lịch Cao cấp, MICE & Làm việc Từ xa (Digital Nomad Hub)", "SERVICES", 19.2, 15.2, 76.0, 38.0, "Barcelona, Madrid, Malaga thu hút chuyên gia công nghệ toàn cầu.", "https://www.worldbank.org/"),
                    R("Nhà máy Pin EV & Ô tô Điện (VW Valencia / Stellantis Zaragoza)", "INDUSTRY", 11.8, 16.4, 79.0, 24.0, "Tây Ban Nha là nhà sản xuất ô tô lớn thứ 2 EU đang điện hóa nhanh.", "https://www.oecd.org/en/countries/spain.html"),
                    R("Hạ tầng Cáp quang Biển & Data Center Kết nối Châu Âu – Mỹ Latinh – Châu Phi", "SCIENCE", 8.6, 17.5, 78.0, 41.0, "Madrid và Barcelona trở thành cửa ngõ kết nối số phía Nam châu Âu.", "https://www.imf.org/en/Countries/ESP"),
                    R("Nông nghiệp Xuất khẩu Rau quả Công nghệ cao & Thực phẩm Sạch", "AGRICULTURE", 8.4, 11.2, 71.0, 25.0, "Cung cấp phần lớn rau quả trái vụ cho Tây Âu.", "https://www.fao.org/")
                },
                new() {
                    E("Hành lang Hydro Xanh H2Med (Barcelona – Marseille – Đức)", "ENERGY", 88.0, 26.5, "Rất cao · Điện sạch giá rẻ", "Nhập khẩu khí đốt hóa lỏng", "Bơm hydro xanh từ bán đảo Iberia lên trung tâm công nghiệp Đức-Pháp.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/spain"),
                    E("Siêu Cụm Data Center AI Giá điện Xanh (Aragon / Madrid)", "SCIENCE", 85.0, 25.4, "Rất cao · AWS/Microsoft", "Data Center đắt đỏ tại Bắc Âu", "Lợi thế đất rộng và điện mặt trời dư thừa vào ban ngày.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/spain.html"),
                    E("Pin Lưu trữ BESS & Khử mặn Nước Biển Bằng Năng lượng Sạch", "ENERGY", 81.0, 22.8, "Cao · An ninh nguồn nước", "Hạn hán Địa Trung Hải", "Cung cấp nước ổn định cho nông nghiệp công nghệ cao và đô thị.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Bán dẫn Quang tử & Thiết kế Chip RISC-V (PERTE Chip)", "SCIENCE", 75.0, 21.0, "Cao · Trung tâm Siêu máy tính Barcelona", "Phụ thuộc chip ngoài EU", "Phát triển chip mã nguồn mở châu Âu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Thanh toán Số Bizum & Tokenization Tài sản Chuẩn MiCA", "ECONOMY", 73.0, 20.5, "Trung bình · CNMV + MiCA", "Giao dịch chứng khoán truyền thống", "Theo dõi hạ tầng quỹ token hóa tại thị trường Tây Ban Nha - Mỹ Latinh.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than (Đã Đóng cửa Gần hết) & Khí Cũ", "ENERGY", 3.6, -11.0, "Mặt trời, Gió & BESS", 88.0, "Loại bỏ hoàn toàn nhiệt điện than."),
                    D("Lắp ráp Ô tô Xăng Truyền thống", "INDUSTRY", 5.8, -4.8, "Lắp ráp EV & Gigafactory Pin", 79.0, "Chuyển đổi nhà máy theo chuẩn EU 2035."),
                    D("Nông nghiệp Tiêu tốn Nước Kém Hiệu quả", "AGRICULTURE", 4.2, -3.5, "Nhà kính tuần hoàn tiết kiệm nước", 72.0, "Hạn hán thúc đẩy tái cơ cấu cây trồng.")
                }),

            // 29. THỤY ĐIỂN (SE)
            new("SE", 640, 72.0, 40.0, "Thép Xanh, Pin & AI Bắc Âu +19%", 19.4, "Thép Không Hóa thạch & Viễn thông 6G",
                "Thụy Điển tiên phong toàn cầu về Thép xanh không than cốc (HYBRIT/Stegra), viễn thông AI và hệ sinh thái khởi nghiệp kỳ lân tính trên đầu người cao nhất châu Âu.",
                new() {
                    M("Luyện thép Lò cao Bằng Than cốc Truyền thống", "INDUSTRY", 9.6, -2.5, 84.0, "Thép Xanh Dùng Hydro (HYBRIT/Stegra)", "Công nghiệp nặng Bắc Âu chuyển hoàn toàn sang hydro xanh."),
                    M("Gia công Lâm nghiệp Gỗ Thô", "AGRICULTURE", 7.4, 1.2, 71.0, "Vật liệu Sinh học, Bao bì Xanh & Gỗ Xây dựng", "Thay thế nhựa và bê tông bằng vật liệu sợi gỗ."),
                    M("Phần mềm Viễn thông 4G Truyền thống", "SCIENCE", 10.2, 2.1, 78.0, "Mạng 5G/6G Tích hợp AI & Đám mây Xanh", "Ericsson chuyển trọng tâm sang mạng tự động hóa AI.")
                },
                new() {
                    R("Thép Xanh & Khai khoáng Sạch (LKAB Đất hiếm / Stegra)", "INDUSTRY", 13.8, 19.4, 84.0, 31.0, "Sản xuất thép giảm >95% phát thải CO2 bằng điện sạch và hydro.", "https://www.oecd.org/en/countries/sweden.html"),
                    R("Hệ sinh thái Tech Startup, AI Ứng dụng & Fintech (Klarna/Spotify Ecosystem)", "SCIENCE", 14.5, 18.6, 81.0, 48.0, "Stockholm là trung tâm tạo kỳ lân công nghệ hàng đầu thế giới.", "https://www.imf.org/en/Countries/SWE"),
                    R("Điện Hạt nhân Sạch, Thủy điện & Trung tâm Dữ liệu Không Carbon", "ENERGY", 11.2, 16.4, 79.0, 34.0, "Khí hậu mát mẻ và điện siêu sạch thu hút Data Center toàn cầu.", "https://www.iea.org/countries/sweden"),
                    R("Công nghiệp Quốc phòng & Hàng không (Saab)", "INDUSTRY", 8.6, 21.0, 82.0, 29.0, "Gia nhập NATO thúc đẩy đơn hàng quốc phòng công nghệ cao.", "https://www.oecd.org/en/countries/sweden.html"),
                    R("Công nghệ Sinh học & Y tế Số Bắc Âu", "HEALTHCARE", 8.8, 13.8, 74.0, 41.0, "Kết hợp dữ liệu y tế chuẩn hóa với AI chẩn đoán.", "https://www.who.int/")
                },
                new() {
                    E("Thép Xanh Thương mại Quy mô Lớn Xuất khẩu cho Ngành Ô tô EU", "INDUSTRY", 91.0, 28.0, "Rất cao · Boden Green Steel", "Thép phát thải cao chịu thuế CBAM", "Cung ứng thép sạch cho Volvo, BMW, Mercedes.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/sweden"),
                    E("Khai thác & Tinh chế Đất hiếm Lớn nhất Châu Âu (Kiruna Per Geijer)", "ENERGY", 85.0, 24.5, "Rất cao · LKAB", "Nhập khẩu >95% đất hiếm từ ngoài EU", "Đảm bảo tự chủ nam châm vĩnh cửu cho động cơ EV và tua-bin gió EU.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/sweden.html"),
                    E("Hạ tầng Mạng 6G & AI Điều phối Công nghiệp Tự hành", "SCIENCE", 82.0, 22.8, "Cao · Ericsson R&D", "Mạng di động truyền thống", "Kết hợp cảm biến không dây và bản sao số nhà máy.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Pin Sạch Bắc Âu & Tái chế Vật liệu Pin Vòng kín", "ENERGY", 78.0, 21.5, "Rất cao · Chuỗi EV Bắc Âu", "Pin nhập khẩu phát thải cao", "Tái cấu trúc chuỗi sản xuất pin theo chuẩn carbon thấp.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("e-Krona & Thanh toán Tài sản Số Không Tiền mặt", "ECONOMY", 73.0, 19.0, "Trung bình · Riksbank", "Tiền mặt giấy (gần như biến mất)", "Xã hội không tiền mặt tiên tiến nhất thế giới thử nghiệm CBDC bán lẻ/bán buôn.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Tiền mặt & Ngân hàng Giấy tờ Truyền thống", "ECONOMY", 1.8, -14.0, "Thanh toán Swish & Fintech", 94.0, "Hầu như không còn giao dịch tiền mặt tại bán lẻ."),
                    D("Động cơ Đốt trong & Phụ tùng Xe Xăng", "INDUSTRY", 4.8, -6.5, "Xe điện Volvo/Polestar & Vật liệu xanh", 79.0, "Chuyển đổi hoàn toàn đội xe thương mại và cá nhân."),
                    D("Nhựa Dùng Một Lần từ Dầu mỏ", "INDUSTRY", 3.4, -7.2, "Bao bì sợi gỗ tuần hoàn", 82.0, "Thay thế bằng công nghệ lâm nghiệp sinh học.")
                }),

            // 30. NA UY (NO)
            new("NO", 510, 69.0, 36.0, "Khí sạch, EV & Hải sản AI +16%", 16.4, "Điện gió Nổi Biển Bắc & Khoáng sản Đáy biển",
                "Na Uy là hình mẫu chuyển đổi nghịch lý: dùng quỹ dầu khí 1.7 nghìn tỷ USD tài trợ điện hóa 95% xe hơi mới, điện gió nổi ngoài khơi và nuôi trồng hải sản biển lạnh.",
                new() {
                    M("Xe hơi Chạy Xăng/Diesel (Gần như Đã Loại bỏ)", "INDUSTRY", 2.5, -24.0, 95.0, "Hệ sinh thái Xe điện & Hạ tầng Sạc Bắc Cực", "Gần 95% xe mới bán ra tại Na Uy là xe điện thuần (BEV)."),
                    M("Khai thác Dầu thô Giếng cũ Cạn kiệt", "ENERGY", 16.5, -2.1, 74.0, "Khí đốt Sạch, Điện gió Nổi & Lưu trữ Carbon", "Cung ứng khí đốt thay thế cho Tây Âu song song khử carbon giàn khoan."),
                    M("Đánh bắt Hải sản Tự nhiên Truyền thống", "AGRICULTURE", 5.8, 1.1, 68.0, "Nuôi trồng Cá hồi Tự động hóa Ngoài khơi & Biotech Biển", "Ứng dụng camera AI theo dõi sức khỏe cá và tối ưu thức ăn.")
                },
                new() {
                    R("Khí đốt Sạch Đường ống & Thủy điện Xuất khẩu Tây Âu", "ENERGY", 24.5, 11.4, 77.0, 48.0, "Nhà cung cấp khí đốt số 1 bảo đảm an ninh năng lượng cho Đức và Anh.", "https://www.iea.org/countries/norway"),
                    R("Hệ sinh thái Hạ tầng Xe điện, Vận tải Biển Điện hóa (Phà/Tàu Điện)", "ENERGY", 10.6, 16.4, 84.0, 29.0, "Tiên phong điện hóa cả ô tô, phà biển và tàu ven bờ.", "https://www.oecd.org/en/countries/norway.html"),
                    R("Nuôi trồng Thủy sản Biển lạnh Công nghệ cao (Cá hồi Mowi/SalMar)", "AGRICULTURE", 8.8, 13.8, 75.0, 33.0, "Xuất khẩu hải sản nuôi bền vững sang hơn 140 quốc gia.", "https://www.fao.org/"),
                    R("Công nghệ Lưu trữ Carbon Ngoài khơi (Northern Lights CCUS)", "ENERGY", 7.4, 21.5, 82.0, 31.0, "Chôn lấp CO2 thương mại đầu tiên trên thế giới dưới đáy Biển Bắc.", "https://www.iea.org/countries/norway"),
                    R("Quản lý Tài sản Đầu tư Toàn cầu (NBIM) & Hàng hải Thông minh", "ECONOMY", 14.2, 12.6, 73.0, 42.0, "Quỹ đầu tư quốc gia lớn nhất hành tinh dẫn dắt chuẩn ESG toàn cầu.", "https://www.imf.org/en/Countries/NOR")
                },
                new() {
                    E("Điện gió Nổi Ngoài khơi Vùng Nước Sâu (Hywind Tampen / Utsira Nord)", "ENERGY", 87.0, 26.0, "Rất cao · Kỹ thuật dầu khí ngoài khơi", "Giàn khoan dùng tua-bin khí phát thải", "Chuyển giao kỹ sư dầu khí sang năng lượng gió biển sâu.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/norway"),
                    E("Kho chứa CO2 Xuyên biên giới (Northern Lights Giai đoạn 2)", "ENERGY", 85.0, 24.8, "Rất cao · Equinor + Shell + Total", "Phát thải xi măng/hóa chất châu Âu", "Thu phí lưu trữ carbon cho các nhà máy công nghiệp toàn EU.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Tàu Hàng Tự hành Không Khí thải (Yara Birkeland) & Amoniac Biển", "SERVICES", 80.0, 21.2, "Cao · Kongsberg Maritime", "Tàu container chạy dầu diesel", "Định hình chuẩn tàu biển tự động điện hóa.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/norway.html"),
                    E("Khoáng sản Pin Chiến lược & Tái chế Pin Bắc Âu (Hydrovolt)", "INDUSTRY", 76.0, 22.0, "Cao · Thủy điện sạch", "Khai khoáng phát thải cao", "Sản xuất nhôm xanh phát thải thấp nhất thế giới.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Tài chính Khí hậu & Tokenization Tín chỉ Carbon Bắc Âu", "ECONOMY", 71.0, 19.5, "Trung bình · Norges Bank", "Thị trường carbon phân mảnh", "Theo dõi hạ tầng số hóa tài sản xanh.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Ô tô Động cơ Đốt trong & Trạm Xăng Đô thị", "ENERGY", 2.1, -22.0, "Siêu trạm sạc nhanh & Lưu trữ BESS", 95.0, "Cấm bán xe xăng mới từ 2025."),
                    D("Đội tàu Dịch vụ Dầu khí Truyền thống", "SERVICES", 4.6, -4.5, "Tàu dịch vụ điện gió ngoài khơi & ROV tự hành", 78.0, "Chuyển đổi công năng sang năng lượng biển sạch."),
                    D("Giao dịch Tiền mặt Vật lý", "ECONOMY", 1.5, -12.0, "Vipps & Thanh toán số", 92.0, "Tỷ lệ tiền mặt thấp nhất thế giới.")
                }),

            // 31. ISRAEL (IL)
            new("IL", 555, 76.8, 43.0, "An ninh mạng & Chip AI +25%", 25.0, "Quantum Cyber & Bio-AI Chính xác",
                "Israel duy trì mật độ R&D/GDP cao nhất thế giới (~6% GDP), dẫn đầu toàn cầu về An ninh mạng Đám mây/AI, Thiết kế Chip AI, MedTech và Công nghệ Tưới tiêu.",
                new() {
                    M("Phần mềm Bảo mật Mạng Chu vi Cũ (Legacy Firewall)", "SCIENCE", 9.8, 1.5, 85.0, "An ninh Đám mây CNAPP & Bảo mật AI (Wiz/Check Point)", "Chuyển dịch sang bảo mật đám mây không biên giới."),
                    M("Nông nghiệp Tưới tiêu Cơ bản", "AGRICULTURE", 4.6, 1.8, 74.0, "Nông nghiệp Sa mạc Chính xác IoT & Khử mặn Thông minh", "Tái chế >85% nước thải cho nông nghiệp."),
                    M("Công nghiệp Hóa chất Phổ thông", "INDUSTRY", 7.4, 1.2, 66.0, "Vật liệu Y sinh & Thiết bị Quang học Chính xác", "Chuyển sang sản phẩm sở hữu trí tuệ cao.")
                },
                new() {
                    R("An ninh mạng Đám mây, Bảo mật AI & Zero Trust Toàn cầu", "SCIENCE", 18.4, 25.0, 89.0, 62.0, "Israel đóng góp >35% số kỳ lân an ninh mạng toàn cầu.", "https://www.oecd.org/en/countries/israel.html"),
                    R("Thiết kế Chip AI, Mạng Kết nối Data Center (Mellanox/Habana) & Tự hành (Mobileye)", "SCIENCE", 14.6, 22.8, 86.0, 51.0, "Trung tâm R&D chip cốt lõi của NVIDIA, Intel, Apple, Amazon ngoài Mỹ.", "https://www.imf.org/en/Countries/ISR"),
                    R("Thiết bị Y tế Chẩn đoán AI, Robot Phẫu thuật & Sinh học Máy tính", "HEALTHCARE", 10.2, 17.5, 79.0, 46.0, "Số hóa dữ liệu y tế toàn dân từ sớm tạo lợi thế lớn cho y học AI.", "https://www.who.int/"),
                    R("Công nghệ Nước (Desalination), AgriTech Sa mạc & Thực phẩm Thay thế", "AGRICULTURE", 6.8, 16.2, 76.0, 34.0, "Xuất khẩu giải pháp chống hạn hán sang Trung Đông, Ấn Độ, Mỹ.", "https://www.fao.org/"),
                    R("Công nghệ Quốc phòng, Radar & Hệ thống Đánh chặn Tự động", "INDUSTRY", 11.4, 19.6, 81.0, 38.0, "Nhu cầu toàn cầu về phòng không tích hợp AI tăng mạnh.", "https://www.oecd.org/en/countries/israel.html")
                },
                new() {
                    E("Bảo mật Hậu lượng tử (PQC) & Hệ thống Phòng thủ Chống Tấn công AI Tự chủ", "SCIENCE", 92.0, 32.0, "Cao · Startup Cyber Tel Aviv", "Bảo mật dựa trên chữ ký tĩnh", "Phòng vệ thời gian thực trước mã độc sinh bởi AI.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Chip Quang tử Siêu tốc & Bộ tăng tốc Suy luận AI Biên", "SCIENCE", 88.0, 27.5, "Rất cao · Trung tâm R&D Haifa", "Kết nối đồng tốc độ giới hạn", "Giảm độ trễ và điện năng trong cụm máy chủ AI.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/israel.html"),
                    E("Protein Nuôi cấy Tế bào & Nông nghiệp Gene Chịu hạn", "AGRICULTURE", 81.0, 23.0, "Trung bình · FoodTech", "Chăn nuôi thâm dụng nước và phát thải", "Thương mại hóa thịt nuôi cấy và giống cây trồng vùng khô hạn.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Y học Gen & Phẫu thuật Robot Tự hành Vi mô", "HEALTHCARE", 83.0, 21.8, "Cao · MedTech", "Phẫu thuật xâm lấn truyền thống", "Tăng độ chính xác can thiệp tim mạch và thần kinh.", "NÊN ĐẦU TƯ", "https://www.who.int/"),
                    E("Mật mã học Zero-Knowledge (ZK Proofs) & Hạ tầng Bảo mật Web3", "ECONOMY", 79.0, 26.0, "Thấp · StarkWare/ZK Tech", "Xác thực minh bạch lộ dữ liệu", "Công nghệ ZK Proof xuất phát từ toán học Israel dẫn đầu bảo mật RWA toàn cầu.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Phần mềm Quản trị On-Premise Cũ", "SCIENCE", 4.8, -6.5, "Cloud SaaS & Cyber AI", 86.0, "Doanh nghiệp toàn cầu chuyển hoàn toàn lên đám mây."),
                    D("Khai thác Khoáng sản Chưa Chế biến Biển Chết", "INDUSTRY", 3.6, -2.8, "Vật liệu đặc chủng & Pin", 68.0, "Áp lực môi trường và chuyển dịch giá trị cao."),
                    D("Bán lẻ Truyền thống Nội địa", "SERVICES", 5.1, -2.4, "TMĐT & Dịch vụ Số", 71.0, "Tăng trưởng tập trung vào xuất khẩu công nghệ.")
                }),

            // 32. QATAR (QA)
            new("QA", 235, 71.2, 42.0, "Mở rộng LNG North Field & QIA Tech +19%", 19.2, "Hydro Xanh Xanh Lam & Quỹ AI QIA",
                "Qatar mở rộng công suất LNG North Field thêm 85% tới 2030 để cấp khí sạch cho châu Á và EU, đồng thời dùng quỹ QIA đầu tư công nghệ AI và tài chính số.",
                new() {
                    M("Xuất khẩu Dầu thô Truyền thống", "ENERGY", 14.5, 0.5, 76.0, "Siêu dự án LNG North Field & Hóa dầu Sạch", "LNG trở thành nhiên liệu chuyển tiếp trọng tâm của Qatar."),
                    M("Xây dựng Hạ tầng Đăng cai World Cup (Hoàn tất)", "CONSTRUCTION", 8.2, -3.5, 79.0, "Hạ tầng Cảng LNG, Du lịch Cao cấp & Đô thị Lusail", "Chuyển lao động và vốn từ sân vận động sang công nghiệp năng lượng và dịch vụ."),
                    M("Tài chính Ngân hàng Nội địa Đơn thuần", "ECONOMY", 10.4, 2.2, 70.0, "Trung tâm Tài chính QFC & Đầu tư QIA Toàn cầu", "Mở rộng thu hút quỹ đầu tư và fintech.")
                },
                new() {
                    R("Siêu Mở rộng Khí tự nhiên Hóa lỏng (LNG North Field East/South)", "ENERGY", 31.5, 19.2, 85.0, 49.0, "Ký hợp đồng cung ứng LNG dài hạn 27 năm cho Trung Quốc, Đức, Ý, Pháp.", "https://www.iea.org/"),
                    R("Hàng không Trung chuyển Toàn cầu (Qatar Airways) & Logistics Hàng hóa", "SERVICES", 14.8, 13.6, 77.0, 29.0, "Sân bay Hamad mở rộng kết nối Á-Âu-Phi.", "https://www.worldbank.org/en/country/gcc"),
                    R("Đầu tư Mạo hiểm AI, Hạ tầng Số & Y tế Thể thao Toàn cầu (QIA)", "ECONOMY", 13.6, 16.5, 78.0, 42.0, "Quỹ QIA rót vốn mạnh vào hạ tầng AI, điện sạch và y sinh quốc tế.", "https://www.imf.org/en/Countries/QAT"),
                    R("Điện Mặt trời Sa mạc (Al Kharsaah) & Thu giữ Carbon tại LNG", "ENERGY", 8.4, 18.8, 76.0, 31.0, "Giảm cường độ phát thải trên mỗi tấn LNG xuất khẩu.", "https://www.iea.org/"),
                    R("Giáo dục Quốc tế (Education City) & Du lịch MICE Vùng Vịnh", "SERVICES", 9.6, 12.4, 71.0, 34.0, "Đa dạng hóa kinh tế tri thức hậu World Cup.", "https://www.worldbank.org/en/country/gcc")
                },
                new() {
                    E("Amoniac Xanh Lam (Blue Ammonia) Kèm Thu giữ Carbon Xuất khẩu", "ENERGY", 87.0, 24.5, "Rất cao · Nhà máy lớn nhất TG 2026+", "Amoniac xám phát thải cao", "Cung ứng nhiên liệu sạch cho nhà máy điện và tàu biển châu Á.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Trung tâm Tài sản Số & Tokenization QFC Digital Assets Framework", "ECONOMY", 82.0, 25.0, "Cao · QFC Doha", "Phát hành trái phiếu/sukuk giấy", "Qatar ban hành khung pháp lý tài sản số QFC mở đường cho token hóa RWA.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Cụm Trung tâm Dữ liệu AI Dùng Điện Mặt trời & Làm mát Biển", "SCIENCE", 79.0, 23.0, "Rất cao · Quỹ QIA", "Hạ tầng tính toán thuê ngoài", "Phục vụ các tập đoàn năng lượng và tài chính MENA.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Khử mặn Nước Biển Hiệu suất cao & Nông nghiệp Công nghệ cao", "AGRICULTURE", 74.0, 17.8, "Cao · Tự chủ thực phẩm", "Nhập khẩu >85% thực phẩm tươi", "Đảm bảo an ninh lương thực đô thị bằng nhà kính làm mát.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Nhiên liệu Hàng không SAF & Đội tàu Chở LNG Sạch", "SERVICES", 77.0, 18.5, "Rất cao · QatarEnergy + Airways", "Nhiên liệu máy bay hóa thạch", "Giảm dấu chân carbon chuỗi logistics hàng không.", "THEO DÕI", "https://www.iea.org/")
                },
                new() {
                    D("Xây dựng Dân dụng Quy mô lớn Hậu Sự kiện", "CONSTRUCTION", 5.8, -5.5, "Hạ tầng công nghiệp năng lượng & Data Center", 79.0, "Nhu cầu bất động sản văn phòng/khách sạn đã bão hòa."),
                    D("Đốt Khí Đồng hành Phát thải Cao", "ENERGY", 3.2, -12.0, "Thu giữ carbon CCUS & Điện mặt trời", 86.0, "Cam kết không đốt khí đồng hành."),
                    D("Dịch vụ Giao dịch Tài chính Giấy tờ", "ECONOMY", 4.1, -6.2, "Ngân hàng số & QFC Digital Assets", 77.0, "Số hóa hoàn toàn dịch vụ tài chính.")
                }),

            // 33. UKRAINE (UA)
            new("UA", 195, 70.5, 44.0, "AgriTech, UAV & IT Số +22%", 22.0, "Tái thiết Hạ tầng Xanh & Công nghiệp Tự hành",
                "Ukraine chuyển hóa nền kinh tế thời chiến theo hướng số hóa triệt để (Diia), công nghiệp UAV/quốc phòng tự chủ và chuẩn bị chu kỳ tái thiết hạ tầng hàng trăm tỷ USD.",
                new() {
                    M("Luyện kim Lò cao Cũ Phụ thuộc Than cốc Donbas", "INDUSTRY", 12.2, -10.5, 78.0, "Thép Xanh Lò hồ quang Điện & Cơ khí Tự hành", "Hạ tầng luyện kim cũ bị tổn hại thúc đẩy tái thiết bằng công nghệ xanh."),
                    M("Vận tải Ngũ cốc Phụ thuộc Một Tuyến Biển Đen Cũ", "SERVICES", 9.8, -4.2, 81.0, "Hành lang Đường sắt Khổ EU & Cảng Sông Danube", "Mở rộng kết nối hạ tầng hướng Tây sang Ba Lan và Romania."),
                    M("Hành chính Công Giấy tờ Truyền thống", "SERVICES", 7.4, -12.0, 91.0, "Chính phủ Số Diia Toàn diện", "Hệ sinh thái Diia trở thành hình mẫu chính phủ số châu Âu.")
                },
                new() {
                    R("Công nghiệp UAV Tự hành, Robot Không người lái & Phần mềm Quốc phòng", "INDUSTRY", 11.4, 34.0, 88.0, 35.0, "Năng lực sản xuất hàng triệu thiết bị bay và hệ thống điều khiển AI chi phí thấp.", "https://www.worldbank.org/en/country/ukraine"),
                    R("Xuất khẩu Dịch vụ Phần mềm IT & An ninh mạng (EPAM/SoftServe Ecosystem)", "SCIENCE", 13.8, 14.5, 81.0, 44.0, "Ngành IT duy trì xuất khẩu ổn định bất chấp biến động nhờ hạ tầng đám mây.", "https://www.imf.org/en/Countries/UKR"),
                    R("Chính phủ Số Diia, Fintech & Thanh toán Ngân hàng Số (Monobank)", "ECONOMY", 10.6, 18.2, 84.0, 38.0, "Tỷ lệ số hóa ngân hàng và dịch vụ công thuộc nhóm cao nhất châu Âu.", "https://www.worldbank.org/en/country/ukraine"),
                    R("Nông nghiệp Xuất khẩu Ngũ cốc & Dầu hướng dương Biển Đen – Danube", "AGRICULTURE", 16.5, 11.2, 74.0, 24.0, "Vựa lương thực chiến lược của châu Âu và Bắc Phi.", "https://www.fao.org/"),
                    R("Năng lượng Phân tán (Mặt trời, Gió & Pin Lưu trữ Bảo vệ Lưới)", "ENERGY", 8.2, 21.5, 79.0, 27.0, "Chuyển từ nhà máy điện tập trung dễ tổn thương sang lưới điện phân tán.", "https://www.iea.org/")
                },
                new() {
                    E("Siêu Chu kỳ Tái thiết Hạ tầng Xanh, Đường sắt & Đô thị (Ukraine Facility 50B+ EUR)", "CONSTRUCTION", 92.0, 31.0, "Rất cao · Vốn quốc tế & EU", "Hạ tầng Xô Viết cũ bị hư hại", "Cơ hội khổng lồ cho vật liệu xanh, lưới điện thông minh và xây dựng mô-đun.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/ukraine"),
                    E("Hệ sinh thái Robotics, UAV Dân dụng Nông nghiệp & Rà phá Bom mìn AI", "INDUSTRY", 89.0, 28.5, "Trung bình · Kinh nghiệm thực chiến", "Canh tác và khảo sát thủ công nguy hiểm", "Xuất khẩu công nghệ drone dân sự và cảm biến AI ra toàn cầu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Chế biến Sâu Nông sản & Nhiên liệu Sinh học Chuẩn EU", "AGRICULTURE", 83.0, 21.0, "Cao · Hội nhập thị trường EU", "Xuất khẩu hạt thô biên thấp", "Chuyển từ xuất khẩu ngô/lúa mì thô sang thực phẩm chế biến và bioethanol.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Khai khoáng & Tinh chế Titanium, Lithium, Graphite cho Châu Âu", "ENERGY", 80.0, 23.4, "Rất cao · Tài nguyên chiến lược EU", "Xuất khẩu quặng thô", "Trữ lượng khoáng sản quan trọng hàng đầu châu Âu.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Thanh toán Xuyên biên giới Web3 & Tài chính Tái thiết Số hóa", "ECONOMY", 74.0, 22.0, "Thấp · Cộng đồng kỹ sư số", "Thanh toán viện trợ và kiều hối chậm", "Theo dõi khung pháp lý tài sản số đồng bộ MiCA EU.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than Tập trung Quy mô lớn", "ENERGY", 5.4, -14.0, "Điện tái tạo phân tán & BESS", 82.0, "Lưới phân tán bền vững hơn trước rủi ro."),
                    D("Luyện kim Lò cao Phát thải Cao", "INDUSTRY", 5.8, -9.5, "Thép xanh dùng điện sạch & H2", 75.0, "Hướng tới chuẩn CBAM của EU."),
                    D("Dịch vụ Hành chính Giấy tờ Thủ công", "SERVICES", 3.1, -15.0, "Nền tảng Diia & Đám mây", 91.0, "Số hóa toàn phần.")
                }),

            // 34. KAZAKHSTAN (KZ)
            new("KZ", 295, 68.5, 39.0, "Hành lang Á-Âu, Uranium & Fintech +18%", 18.2, "Middle Corridor & Trung tâm Tài chính AIFC",
                "Kazakhstan giữ vị thế số 1 thế giới về sản xuất Uranium (~43%), mắt xích cốt lõi của Hành lang Trung tâm Á-Âu và hình mẫu siêu ứng dụng Fintech Kaspi.kz.",
                new() {
                    M("Khai thác Than đá Nội địa Phát thải cao", "ENERGY", 11.4, -1.8, 72.0, "Điện Mặt trời, Gió & Điện Hạt nhân mới", "Đa dạng hóa nguồn điện khu vực Trung Á."),
                    M("Kinh doanh Tiền mặt & Thương mại Chợ Truyền thống", "ECONOMY", 9.8, -3.5, 86.0, "Siêu ứng dụng Kaspi.kz (Fintech + TMĐT + Chính phủ số)", "Kaspi đưa tỷ lệ giao dịch không tiền mặt vượt 85%."),
                    M("Xuất khẩu Khoáng sản Chưa Tinh chế", "INDUSTRY", 13.6, 1.4, 68.0, "Tinh chế Đất hiếm, Đồng & Hóa chất Uranium", "Ký kết hợp tác chế biến khoáng sản với EU và Trung Quốc.")
                },
                new() {
                    R("Hành lang Vận tải Trung tâm Á-Âu (Middle Corridor) & Đường sắt Xuyên lục địa", "SERVICES", 14.5, 19.4, 83.0, 31.0, "Tuyến nối Trung Quốc – Biển Caspi – Châu Âu tăng trưởng sản lượng container nhanh chóng.", "https://www.worldbank.org/en/country/kazakhstan"),
                    R("Sản xuất & Chế biến Uranium Sạch (Kazatomprom — Số 1 Thế giới)", "ENERGY", 16.8, 17.2, 81.0, 44.0, "Nhu cầu uranium tăng vọt khi Mỹ, EU, Trung Quốc, Ấn Độ mở rộng điện hạt nhân.", "https://www.world-nuclear.org/"),
                    R("Hệ sinh thái Siêu ứng dụng Fintech & Thương mại Số (Kaspi.kz / AIFC)", "ECONOMY", 12.4, 18.6, 84.0, 46.0, "Mô hình siêu ứng dụng tài chính-bán lẻ niêm yết Nasdaq thành công nhất Trung Á.", "https://www.imf.org/en/Countries/KAZ"),
                    R("Nông nghiệp Lúa mì Xuất khẩu & Logistics Ngũ cốc Trung Á", "AGRICULTURE", 8.2, 10.4, 68.0, 22.0, "Cung ứng lương thực cho Trung Quốc, Trung Đông và Trung Á.", "https://www.fao.org/"),
                    R("Trung tâm Tài sản Số Hợp pháp & Năng lượng Sạch AIFC Astana", "SCIENCE", 7.4, 16.8, 75.0, 35.0, "Khung pháp lý thông luật Anh tại AIFC thu hút định chế tài chính.", "https://www.adb.org/")
                },
                new() {
                    E("Nhà máy Điện Hạt nhân Đầu tiên & Chuỗi Nhiên liệu Hạt nhân Đóng kín", "ENERGY", 87.0, 24.0, "Rất cao · Lợi thế Uranium #1 TG", "Nhiệt điện than vùng Ekibastuz", "Nâng cấp từ khai thác quặng vàng sang nhiên liệu hạt nhân giá trị cao.", "NÊN ĐẦU TƯ", "https://www.world-nuclear.org/"),
                    E("Siêu Dự án Hydro Xanh Hyrasia One Xuất khẩu sang Châu Âu", "ENERGY", 81.0, 23.5, "Rất cao · Thảo nguyên gió + nắng", "Xuất khẩu dầu thô đơn thuần", "Mục tiêu sản xuất 2 triệu tấn hydro xanh tại vùng Mangystau.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Khai khoáng Đất hiếm, Lithium & Đồng cho Chuỗi Pin Á-Âu", "INDUSTRY", 83.0, 21.0, "Rất cao · Địa chất giàu tài nguyên", "Xuất khẩu quặng thô", "Cung ứng khoáng sản quan trọng cho cả EU và Trung Quốc.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/kazakhstan"),
                    E("Hạ tầng Số hóa Hải quan & Logistics Đường sắt Thông minh Á-Âu", "SERVICES", 79.0, 19.8, "Cao · Số hóa hành lang Caspi", "Thủ tục biên giới đa chặng chậm", "Giảm 40% thời gian trung chuyển hàng hóa Trung Quốc – EU.", "NÊN ĐẦU TƯ", "https://www.adb.org/"),
                    E("Digital Tenge (CBDC) & Sàn Tài sản Số Chuẩn hóa AIFC", "ECONOMY", 76.0, 22.5, "Trung bình · NBK + AFSA", "Khai thác crypto tự phát ngoài lưới", "Chuyển sang khai thác sử dụng điện sạch có kiểm soát và token hóa hàng hóa.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than Cũ Thiếu Lọc Khí thải", "ENERGY", 6.2, -5.8, "Điện khí, Mặt trời & Hạt nhân", 74.0, "Áp lực hiện đại hóa lưới điện đô thị."),
                    D("Thanh toán Tiền mặt & Chuyển tiền Ngân hàng Truyền thống", "ECONOMY", 4.1, -11.5, "Kaspi QR & Digital Tenge", 88.0, "Bị siêu ứng dụng thay thế triệt để."),
                    D("Canh tác Thảo nguyên Không Thủy lợi", "AGRICULTURE", 4.5, -2.6, "AgriTech tưới nhỏ giọt", 65.0, "Biến đổi khí hậu vùng thảo nguyên.")
                }),

            // 35. NAM PHI (ZA)
            new("ZA", 415, 62.4, 34.5, "Điện Mặt trời Tư nhân & Fintech +16%", 16.5, "Bạch kim Hydro Xanh & Logistics SADC",
                "Nam Phi khắc phục khủng hoảng lưới điện bằng bùng nổ điện mặt trời + pin BESS tư nhân, đồng thời tận dụng trữ lượng bạch kim (PGMs) cho nền kinh tế hydro.",
                new() {
                    M("Nhiệt điện Than Độc quyền Nhà nước Eskom", "ENERGY", 14.2, -4.5, 81.0, "Điện Mặt trời Tư nhân, Gió & Lưu trữ BESS (JETP)", "Doanh nghiệp và hộ gia đình ồ ạt tự lắp điện mặt trời + pin lưu trữ."),
                    M("Khai thác Vàng Sâu Chi phí Cao Suy giảm", "INDUSTRY", 8.4, -2.8, 70.0, "Khai khoáng Bạch kim, Mangan, Crom & Pin", "Chuyển sang khoáng sản phục vụ chuyển đổi năng lượng."),
                    M("Ngân hàng Chi nhánh Vật lý Truyền thống", "ECONOMY", 12.8, 1.9, 68.0, "Ngân hàng Số (TymeBank/Discovery) & Fintech Châu Phi", "Johannesburg là trung tâm tài chính số của lục địa.")
                },
                new() {
                    R("Điện Mặt trời Phân tán, Gió & Pin Lưu trữ Công nghiệp (BESS)", "ENERGY", 12.6, 22.4, 85.0, 29.0, "Thị trường lắp đặt solar + BESS tăng trưởng bùng nổ để đảm bảo sản xuất 24/7.", "https://www.worldbank.org/en/country/southafrica"),
                    R("Fintech & Ngân hàng Số Cửa ngõ SADC (Discovery/TymeBank/Capitec)", "ECONOMY", 14.2, 15.8, 79.0, 39.0, "Xuất khẩu mô hình ngân hàng số sang Đông Nam Á và châu Phi.", "https://www.imf.org/en/Countries/ZAF"),
                    R("Khai khoáng Mangan, Crom & Kim loại Nhóm Bạch kim (PGMs)", "INDUSTRY", 15.4, 11.2, 72.0, 32.0, "Chiếm >70% trữ lượng bạch kim thế giới — chất xúc tác cho máy điện phân hydro.", "https://www.iea.org/"),
                    R("Nông nghiệp Xuất khẩu Trái cây Có múi, Rượu vang & Chuỗi lạnh Cảng Durban", "AGRICULTURE", 8.8, 10.6, 68.0, 24.0, "Nhà xuất khẩu nông sản hàng đầu châu Phi sang EU và Trung Đông.", "https://www.fao.org/"),
                    R("Dịch vụ Thuê ngoài Số (BPO) & Trung tâm Dữ liệu Khu vực Cape Town", "SERVICES", 9.6, 16.5, 76.0, 33.0, "Điểm đến dịch vụ số tiếng Anh cùng múi giờ với châu Âu.", "https://www.worldbank.org/en/country/southafrica")
                },
                new() {
                    E("Sản xuất Hydro Xanh & Pin Nhiên liệu Bạch kim (Hydrogen Valley)", "ENERGY", 84.0, 24.5, "Rất cao · Trữ lượng bạch kim #1 TG", "Xe tải mỏ chạy dầu diesel", "Thay thế xe tải khai khoáng hạng nặng bằng xe chạy pin nhiên liệu hydro.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Cải tạo Lưới truyền tải Tư nhân & Lưu trữ Năng lượng Vùng Cape", "ENERGY", 86.0, 23.0, "Rất cao · Gói tài chính JETP 8.5B$", "Cắt điện luân phiên lưới cũ", "Xây dựng đường dây truyền tải gió-mặt trời từ vùng Cape lên Gauteng.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/southafrica"),
                    E("Cảng Thông minh & Đường sắt Vận tải Khoáng sản Tự nhân hóa", "SERVICES", 79.0, 18.4, "Cao · Cải cách Transnet", "Ùn tắc cảng Durban & Richards Bay", "Mở cửa cho tư nhân vận hành cảng và tuyến đường sắt xuất khẩu.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/ZAF"),
                    E("Trung tâm Dữ liệu AI & Cáp quang Biển Equiano/2Africa", "SCIENCE", 77.0, 21.2, "Cao · Hạ tầng viễn thông Cape Town", "Độ trễ kết nối tới châu Âu", "Thu hút cụm đám mây khu vực miền Nam châu Phi.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Thanh toán Xuyên biên giới SADC & Tài sản Số Chuẩn FSCA", "ECONOMY", 73.0, 22.0, "Trung bình · Giấy phép CASP FSCA", "Chuyển tiền khu vực phí 7–9%", "Nam Phi là một trong các nước đầu tiên châu Phi cấp phép sàn tài sản số.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than Cũ Không Bảo trì", "ENERGY", 7.8, -7.4, "Mặt trời + Gió + BESS Tư nhân", 85.0, "Suy giảm công suất khả dụng và thiếu vốn."),
                    D("Khai thác Vàng Hầm lò Quá sâu", "INDUSTRY", 4.5, -4.8, "Khoáng sản pin (Mangan/PGMs) & Tái chế", 71.0, "Chi phí điện và nhân công vượt biên lợi nhuận."),
                    D("Vận tải Đường bộ Tải nặng Kém Hiệu quả", "SERVICES", 5.2, -3.1, "Đường sắt hiện đại hóa & Logistics cảng", 68.0, "Áp lực giảm chi phí chuỗi cung ứng.")
                }),

            // 36. AI CẬP (EG)
            new("EG", 390, 65.2, 37.0, "Kênh Suez, Hydro Xanh & Du lịch +17%", 17.1, "Hub Hydro Địa Trung Hải & Thành phố Mới",
                "Ai Cập tận dụng vị trí yết hầu Kênh đào Suez và bức xạ mặt trời sa mạc để trở thành trung tâm xuất khẩu Hydro Xanh sang EU, kết hợp sản xuất dệt may và du lịch.",
                new() {
                    M("Trợ cấp Nhiên liệu Hóa thạch & Điện Lưới Giá rẻ Truyền thống", "ENERGY", 12.2, -2.5, 74.0, "Điện Mặt trời Benban, Gió Vịnh Suez & Hydro Xanh", "Cải cách trợ cấp mở đường cho tư nhân đầu tư tái tạo."),
                    M("Nông nghiệp Tưới ngập Lũ Sông Nile Cũ", "AGRICULTURE", 13.5, 1.8, 66.0, "Tưới nhỏ giọt Chính xác & Xuất khẩu Trái cây/Rau sang EU", "Cải tạo 1.5 triệu mẫu sa mạc bằng công nghệ tiết kiệm nước."),
                    M("Thương mại Tiền mặt Phi chính thức", "ECONOMY", 10.6, -1.9, 76.0, "Ví điện tử InstaPay & Fintech Tài chính Vi mô", "Tài chính toàn diện tăng mạnh trong dân số 113 triệu dân.")
                },
                new() {
                    R("Khu Kinh tế Kênh đào Suez (SCZONE) & Logistics Hàng hải Xuyên lục địa", "SERVICES", 14.8, 16.2, 79.0, 32.0, "Thu hút nhà máy sản xuất Trung Quốc, EU, UAE đặt cứ điểm miễn thuế xuất khẩu.", "https://www.worldbank.org/en/country/egypt"),
                    R("Năng lượng Mặt trời Benban, Gió Biển Đỏ & Dự án Hydro Xanh Xuất khẩu", "ENERGY", 11.4, 21.5, 83.0, 28.0, "Hơn 25 tỷ USD biên bản ghi nhớ sản xuất amoniac xanh xuất sang châu Âu.", "https://www.iea.org/"),
                    R("Du lịch Di sản (Đại Bảo tàng Ai Cập GEM) & Đô thị Mới Thủ đô Hành chính", "CONSTRUCTION", 12.6, 14.8, 72.0, 26.0, "Khai trương GEM và phát triển bờ biển Địa Trung Hải (Ras El-Hekma 35 tỷ USD từ UAE).", "https://www.imf.org/en/Countries/EGY"),
                    R("Dệt may, Điện tử Lắp ráp & Dược phẩm Phục vụ Trung Đông - Châu Phi", "INDUSTRY", 13.2, 13.6, 74.0, 22.0, "Lợi thế chi phí nhân công cạnh tranh và tiếp cận miễn thuế tới EU/Mỹ.", "https://www.worldbank.org/en/country/egypt"),
                    R("Dịch vụ CNTT BPO Đa ngôn ngữ & Fintech InstaPay", "ECONOMY", 8.8, 17.1, 77.0, 35.0, "Cairo vươn lên thành trung tâm gia công phần mềm cho vùng Vịnh và châu Âu.", "https://www.bis.org/")
                },
                new() {
                    E("Trung tâm Nhiên liệu Xanh Tàu biển (Green Methanol/Bunkering) tại Kênh Suez", "ENERGY", 87.0, 25.0, "Rất cao · 12% thương mại biển toàn cầu qua Suez", "Tàu chạy dầu nặng truyền thống", "Cung cấp nhiên liệu xanh ngay trên tuyến hàng hải Á-Âu.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Cáp điện Ngầm GREGY Nối Ai Cập – Hy Lạp – Châu Âu", "ENERGY", 82.0, 22.4, "Rất cao · Hạ tầng xuất khẩu điện 3GW", "Điện khí nội địa phát thải cao", "Bán điện mặt trời/gió sa mạc trực tiếp vào lưới châu Âu.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/egypt"),
                    E("Siêu Đô thị Du lịch & Tài chính Ras El-Hekma Địa Trung Hải", "CONSTRUCTION", 80.0, 21.0, "Rất cao · Vốn FDI UAE 35B$", "Bờ biển chưa khai thác hạ tầng", "Phát triển cảng du thuyền, nghỉ dưỡng cao cấp và khu tài chính tự do.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/EGY"),
                    E("Sản xuất Xe điện & Tấm Pin Mặt trời tại SCZONE", "INDUSTRY", 76.0, 19.5, "Cao · Tiếp cận thị trường châu Phi AfCFTA", "Nhập khẩu xe nguyên chiếc", "Làm bàn đạp xuất khẩu miễn thuế sang toàn châu Phi.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Thanh toán Kiều hối Số & Tài sản Số Thử nghiệm Ngân hàng Trung ương", "ECONOMY", 71.0, 20.0, "Trung bình · CBE Fintech Sandbox", "Kiều hối ngoại tệ qua kênh không chính thức", "Theo dõi cải cách thanh toán xuyên biên giới và đồng bảng số.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nông nghiệp Lạc hậu Tiêu tốn Nước Sông Nile", "AGRICULTURE", 5.8, -3.2, "Tưới tiêu thông minh & Nhà kính xuất khẩu", 71.0, "Thiếu hụt nguồn nước buộc tăng hiệu suất mỗi mét khối nước."),
                    D("Nhiệt điện Dầu/Khí Già cỗi", "ENERGY", 5.4, -5.0, "Mặt trời Benban, Gió & Điện hạt nhân El Dabaa", 78.0, "Tiết kiệm khí đốt để xuất khẩu LNG."),
                    D("Giao dịch Tiền mặt & Thủ tục Hải quan Giấy", "SERVICES", 4.6, -7.2, "InstaPay & Hải quan một cửa Nafeza", 81.0, "Chuyển đổi số toàn diện cửa khẩu.")
                }),

            // 37. NIGERIA (NG)
            new("NG", 370, 67.8, 42.0, "Fintech Lagos & Lọc dầu Dangote +21%", 21.4, "Năng lượng Phân tán & Nền kinh tế Sáng tạo",
                "Nigeria kết hợp siêu nhà máy lọc dầu Dangote (biến nước nhập khẩu xăng thành nước xuất khẩu) với hệ sinh thái Fintech sôi động nhất châu Phi tại Lagos.",
                new() {
                    M("Xuất khẩu Dầu thô Nguyên chất & Nhập khẩu Xăng Thành phẩm", "ENERGY", 16.5, -6.2, 84.0, "Tinh chế Hóa dầu Nội địa (Dangote) & Khí đốt LNG", "Chấm dứt nghịch lý xuất dầu thô nhập xăng tồn tại hàng thập kỷ."),
                    M("Ngân hàng Tiền mặt & Chuyển tiền Thủ công", "ECONOMY", 10.4, -3.5, 86.0, "Ví điện tử OPay/Moniepoint/Paystack", "Thiếu tiền mặt vật lý thúc đẩy thanh toán số tăng trưởng bùng nổ."),
                    M("Nông nghiệp Tự cung Tự cấp Mùa vụ", "AGRICULTURE", 15.8, 1.8, 63.0, "Chế biến Ca cao/Điều/Sắn & Chuỗi lạnh", "Nâng cao giá trị chế biến nông sản nhiệt đới.")
                },
                new() {
                    R("Hệ sinh thái Fintech Lagos & Thanh toán Bán lẻ (Flutterwave/Paystack/Moniepoint)", "ECONOMY", 13.4, 24.5, 88.0, 41.0, "Thu hút lượng vốn mạo hiểm Fintech lớn nhất lục địa châu Phi.", "https://www.worldbank.org/en/country/nigeria"),
                    R("Tinh chế Hóa dầu, Phân bón Ure & Hóa chất Công nghiệp (Dangote)", "ENERGY", 14.8, 21.4, 83.0, 29.0, "Công suất lọc dầu 650.000 thùng/ngày đáp ứng toàn Tây Phi.", "https://www.imf.org/en/Countries/NGA"),
                    R("Điện Mặt trời Vi lưới (Mini-grids) & Lưu trữ Pin BESS Cộng đồng", "ENERGY", 9.6, 23.0, 82.0, 28.0, "Thay thế hàng chục triệu máy phát điện chạy xăng/diesel đắt đỏ.", "https://www.iea.org/"),
                    R("Kinh tế Sáng tạo (Afrobeats/Nollywood) & Dịch vụ Xuất khẩu Kỹ thuật số", "SERVICES", 9.2, 16.8, 74.0, 44.0, "Âm nhạc, phim ảnh và kỹ sư phần mềm Lagos chinh phục thị trường toàn cầu.", "https://www.worldbank.org/"),
                    R("Hạ tầng Cảng nước sâu Lekki & Đường sắt Kết nối Vùng", "CONSTRUCTION", 8.4, 14.2, 71.0, 21.0, "Giảm ùn tắc cảng Apapa và kết nối thương mại Tây Phi.", "https://www.imf.org/en/Countries/NGA")
                },
                new() {
                    E("Mạng lưới Năng lượng Sạch Phân tán (Solar + BESS) Cho 100M+ Người dùng", "ENERGY", 90.0, 28.5, "Cao · Dự án World Bank DARES", "Máy phát diesel cá nhân gây ô nhiễm & đắt", "Thị trường điện mặt trời mini-grid tiềm năng lớn nhất châu Phi.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Tài chính Số Xuyên biên giới & eNaira/Stablecoin Kiều hối", "ECONOMY", 83.0, 27.0, "Thấp · Nhu cầu bảo toàn giá trị", "Chuyển tiền ngoại hối chi phí 8%", "Theo dõi khung cấp phép SEC Nigeria và dòng chảy thanh toán số châu Phi.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Trung tâm Dữ liệu Tây Phi (Lagos) & Cáp quang Biển 2Africa", "SCIENCE", 80.0, 24.0, "Cao · Cửa ngõ internet Tây Phi", "Lưu trữ dữ liệu ở châu Âu", "Bùng nổ nhu cầu lưu trữ nội địa cho ngân hàng và giải trí.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/nigeria"),
                    E("Nông nghiệp Chính xác, Kho lạnh Năng lượng Mặt trời & Chế biến Thực phẩm", "AGRICULTURE", 77.0, 19.5, "Trung bình · Chống thất thoát 40%", "Thu hoạch và bán tươi hư hỏng nhanh", "Kho lạnh di động tại vùng nông thôn.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Đào tạo Kỹ sư AI & Xuất khẩu Dịch vụ Công nghệ Từ xa (Andela Model)", "SCIENCE", 79.0, 22.0, "Thấp · Dân số trung vị 18 tuổi", "Thất nghiệp thanh niên đô thị", "Cung ứng nhân lực phần mềm cho thị trường Mỹ và châu Âu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/")
                },
                new() {
                    D("Nhập khẩu Xăng dầu Tinh chế từ Châu Âu", "ENERGY", 5.2, -28.0, "Lọc dầu nội địa Dangote", 91.0, "Thay thế bằng nguồn cung trong nước."),
                    D("Máy phát điện Chạy Xăng Cỡ nhỏ Hộ gia đình", "ENERGY", 6.8, -9.5, "Hệ thống Solar + Pin LFP", 80.0, "Giá nhiên liệu tăng sau bỏ trợ cấp đẩy người dân sang điện mặt trời."),
                    D("Chuyển tiền Chợ đen Phí cao", "ECONOMY", 4.1, -11.0, "Fintech cấp phép & Thanh toán số", 84.0, "Chuẩn hóa tỷ giá và ứng dụng thanh toán tức thì.")
                }),

            // 38. KENYA (KE)
            new("KE", 125, 71.0, 40.0, "Fintech M-Pesa, Địa nhiệt & AgriTech +19%", 19.4, "Silicon Savannah & Data Center Địa nhiệt",
                "Kenya là 'Silicon Savannah' của Đông Phi: hơn 92% lưới điện từ nguồn tái tạo (địa nhiệt, thủy điện, gió), dẫn đầu Fintech M-Pesa và xuất khẩu nông sản công nghệ cao.",
                new() {
                    M("Ngân hàng Truyền thống & Tiền mặt Nông thôn", "ECONOMY", 8.4, -3.2, 89.0, "Hệ sinh thái M-Pesa, Tín dụng Di động & InsurTech", "M-Pesa đưa Kenya đạt tỷ lệ bao trùm tài chính >85%."),
                    M("Nhiệt điện Dầu Dự phòng Giá cao", "ENERGY", 4.6, -8.5, 86.0, "Địa nhiệt Thung lũng Rift & Điện gió Hồ Turkana", "Điện sạch chiếm >90% sản lượng quốc gia."),
                    M("Nông nghiệp Trà/Cà phê Bán thô Qua Đấu giá Cũ", "AGRICULTURE", 16.2, 2.0, 67.0, "Nông sản Truy xuất Nguồn gốc, Hoa tươi & Bơ xuất khẩu", "Ứng dụng nền tảng số kết nối trực tiếp nông trại với châu Âu.")
                },
                new() {
                    R("Fintech Di động (M-Pesa), Bảo hiểm Vi mô & Tín dụng Số", "ECONOMY", 15.8, 19.4, 87.0, 42.0, "Hình mẫu toàn cầu về tiền di động và tài chính bao trùm.", "https://www.worldbank.org/en/country/kenya"),
                    R("Năng lượng Địa nhiệt Sạch 24/7 & Điện gió (Olkaria/Turkana)", "ENERGY", 11.4, 17.8, 84.0, 35.0, "Nguồn điện nền không carbon ổn định hiếm có ở châu Phi.", "https://www.iea.org/countries/kenya"),
                    R("Thung lũng Tech 'Silicon Savannah' & Dịch vụ AI Data Labeling/Software", "SCIENCE", 9.8, 21.0, 81.0, 40.0, "Nairobi thu hút trung tâm R&D của Microsoft, Google và hàng trăm startup.", "https://www.weforum.org/"),
                    R("Nông nghiệp Xuất khẩu Hoa tươi, Trà, Cà phê & Trái cây Chuỗi lạnh", "AGRICULTURE", 17.2, 11.6, 72.0, 26.0, "Xuất khẩu hoa tươi hàng đầu vào thị trường EU và Trung Đông.", "https://www.fao.org/"),
                    R("Hành lang Logistics Cảng Mombasa – Đường sắt SGR Đông Phi", "SERVICES", 11.2, 13.4, 73.0, 25.0, "Cửa ngõ hàng hóa cho Uganda, Rwanda và Đông Congo.", "https://www.imf.org/en/Countries/KEN")
                },
                new() {
                    E("Siêu Cụm Data Center AI Chạy Điện Địa nhiệt 100% (EcoCloud Naivasha)", "SCIENCE", 88.0, 29.0, "Cao · Điện nền địa nhiệt sạch 24/7", "Data Center phụ thuộc điện lưới dầu", "Microsoft và G42 hợp tác xây dựng Data Center 1GW dùng địa nhiệt Kenya.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/kenya"),
                    E("Thị trường Tín chỉ Carbon Rừng & Bếp sạch Đông Phi", "ENERGY", 82.0, 24.5, "Trung bình · Vốn khí hậu toàn cầu", "Đun nấu bằng củi/than củi", "Thu hút dòng vốn ESG từ châu Âu và vùng Vịnh.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/kenya"),
                    E("Xe máy Điện (Boda-Boda EV) & Trạm Đổi Pin Đô thị Nairobi", "ENERGY", 85.0, 26.8, "Trung bình · Roam/Ampersand", "Xe máy xăng chi phí vận hành cao", "Điện sạch giá rẻ giúp tài xế xe máy tiết kiệm >40% chi phí.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("AgriTech Tài trợ Tín dụng & Bảo hiểm Khí hậu Vệ tinh cho Nông hộ", "AGRICULTURE", 78.0, 19.2, "Thấp · Tích hợp M-Pesa", "Canh tác thiếu bảo hiểm hạn hán", "Tăng năng suất và khả năng tiếp cận vốn nông nghiệp.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Thanh toán Xuyên biên giới Pan-African & Tokenization Tài sản", "ECONOMY", 74.0, 22.0, "Trung bình · CMA Sandbox", "Chuyển tiền nội khối châu Phi đắt đỏ", "Theo dõi kết nối thanh toán tức thì Đông Phi và RWA.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Chạy Dầu HFO Dự phòng", "ENERGY", 3.2, -10.5, "Địa nhiệt & Điện gió + BESS", 88.0, "Đắt đỏ và không thân thiện môi trường."),
                    D("Xe máy & Xe buýt Matatu Chạy Nhiên liệu Cũ", "INDUSTRY", 4.4, -4.8, "Xe điện 2-3 bánh & Bus điện nhanh", 76.0, "Chuyển đổi sang sạc bằng điện tái tạo."),
                    D("Giao dịch Tiền mặt & Chuyển khoản Ngân hàng Chậm", "ECONOMY", 3.8, -9.2, "M-Pesa & Fintech", 90.0, "Gần như toàn dân dùng ví di động.")
                }),

            // 39. MA-RỐC (MA)
            new("MA", 158, 70.6, 40.5, "Ô tô Xuất khẩu EU & Mặt trời +18%", 18.8, "Pin EV Tây Âu & Hydro Xanh Sahara",
                "Ma-rốc vươn lên thành nhà xuất khẩu ô tô lớn nhất châu Phi sang EU, nắm 70% trữ lượng photphat toàn cầu (làm pin LFP) và phát triển cụm điện mặt trời Sahara.",
                new() {
                    M("Xuất khẩu Photphat Thô Chưa Tinh chế", "INDUSTRY", 11.4, 1.2, 78.0, "Axit Photphoric Tinh khiết cho Pin LFP & Phân bón Thông minh", "Tập đoàn OCP chuyển hướng mạnh sang nguyên liệu pin xe điện."),
                    M("Dệt may Gia công Giá rẻ", "INDUSTRY", 9.6, 1.4, 71.0, "Công nghiệp Ô tô, Hàng không & Linh kiện Điện tử", "Tanger Med trở thành siêu cụm công nghiệp cửa ngõ châu Âu."),
                    M("Nông nghiệp Phụ thuộc Mưa Mùa vụ", "AGRICULTURE", 12.0, 0.9, 65.0, "Nông nghiệp Tưới tiêu Khử mặn Năng lượng Mặt trời", "Đầu tư nhà máy khử mặn chạy điện gió-mặt trời bảo vệ nông nghiệp.")
                },
                new() {
                    R("Công nghiệp Lắp ráp Ô tô Xuất khẩu sang EU (Renault/Stellantis Tangier)", "INDUSTRY", 17.6, 18.8, 84.0, 23.0, "Sản lượng ô tô vượt 700.000 xe/năm và hướng tới 1 triệu xe điện hóa.", "https://www.worldbank.org/en/country/morocco"),
                    R("Chuỗi Giá trị Photphat – Tiền chất Pin LFP (OCP Green Energy)", "ENERGY", 12.4, 21.0, 82.0, 32.0, "Các hãng pin Trung Quốc/Hàn Quốc đầu tư nhà máy cathode LFP ngay tại Ma-rốc.", "https://www.iea.org/"),
                    R("Cảng Siêu Trung chuyển Tanger Med & Logistics Eo biển Gibraltar", "SERVICES", 13.8, 15.6, 79.0, 29.0, "Cảng container lớn nhất Địa Trung Hải và châu Phi.", "https://www.imf.org/en/Countries/MAR"),
                    R("Cụm Hàng không Vũ trụ Casablanca (Boeing/Airbus/Safran Suppliers)", "INDUSTRY", 8.4, 16.4, 76.0, 28.0, "Cung ứng linh kiện máy bay và vật liệu composite ngay sát Tây Âu.", "https://www.worldbank.org/en/country/morocco"),
                    R("Điện Mặt trời Noor Ouarzazate & Điện gió Đại Tây Dương", "ENERGY", 9.2, 17.5, 78.0, 27.0, "Chuẩn bị xuất khẩu điện sạch và hydro sang Tây Ban Nha/Anh.", "https://www.iea.org/")
                },
                new() {
                    E("Cụm Sản xuất Pin Xe điện LFP Phục vụ Thị trường Châu Âu & Mỹ (FTA)", "ENERGY", 90.0, 29.0, "Rất cao · Vốn Gotion High-Tech/CNGR + OCP", "Nhập khẩu pin EV từ châu Á chịu thuế EU", "Tận dụng FTA với cả Mỹ (IRA-eligible) và EU cùng nguồn photphat nội địa.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/morocco"),
                    E("Siêu Dự án Cáp điện Ngầm Xlinks (Ma-rốc -> Vương quốc Anh)", "ENERGY", 81.0, 24.5, "Rất cao · 3.6 GW Điện sạch Sahara", "Điện khí nhập khẩu tại Tây Âu", "Cấp điện sạch 20 giờ/ngày cho châu Âu.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Nhà máy Khử mặn Nước Biển Bằng Điện Gió Quy mô lớn (Casablanca)", "CONSTRUCTION", 84.0, 20.5, "Rất cao · An ninh nước", "Hạn hán kéo dài vùng Bắc Phi", "Bảo đảm nước cho đô thị và nông nghiệp xuất khẩu.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Dịch vụ Nearshoring Số Tiếng Pháp/Ả Rập & Trung tâm Dữ liệu Xanh", "SCIENCE", 76.0, 18.6, "Trung bình · Casablanca Tech Hub", "Gia công dữ liệu đơn giản", "Phục vụ thị trường Pháp ngữ và châu Phi.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/MAR"),
                    E("Thanh toán Số & E-Dirham Xuyên biên giới Kiều hối", "ECONOMY", 71.0, 19.0, "Trung bình · Bank Al-Maghrib", "Phí kiều hối truyền thống", "Theo dõi thử nghiệm tiền số ngân hàng trung ương và fintech.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than Nhập khẩu", "ENERGY", 6.1, -6.5, "Mặt trời, Gió & Khí hóa lỏng", 79.0, "Mục tiêu 52% công suất tái tạo trước 2030."),
                    D("Nông nghiệp Truyền thống Thiếu Tưới nhỏ giọt", "AGRICULTURE", 5.4, -4.2, "Nông nghiệp công nghệ cao kết hợp khử mặn", 70.0, "Suy giảm nguồn nước ngầm."),
                    D("Dệt may Phổ thông Thiếu Chứng chỉ Xanh", "INDUSTRY", 4.8, -3.5, "Dệt may tuần hoàn & Linh kiện ô tô", 72.0, "Chuẩn môi trường EU CBAM/ESPR.")
                }),

            // 40. ETHIOPIA (ET)
            new("ET", 165, 63.8, 39.0, "Thủy điện GERD, Hàng không & KCN +20%", 20.2, "Xuất khẩu Điện Sạch & Nông sản Số hóa",
                "Ethiopia sở hữu đập thủy điện lớn nhất châu Phi (GERD), hãng hàng không Ethiopian Airlines dẫn đầu lục địa và đang chuyển dịch từ nông nghiệp thuần sang chế biến và xuất khẩu điện.",
                new() {
                    M("Nông nghiệp Tự cung Tự cấp Dựa vào Thời tiết", "AGRICULTURE", 24.5, 2.2, 62.0, "Cà phê Đặc sản Truy xuất Nguồn gốc & Nông nghiệp Tưới tiêu", "Hiện đại hóa chuỗi cung ứng cà phê xuất khẩu sang EU (chuẩn EUDR)."),
                    M("Thương mại Tiền mặt & Độc quyền Viễn thông Cũ", "ECONOMY", 8.8, -2.5, 81.0, "Telebirr, M-Pesa Ethiopia & Ngân hàng Mở", "Tự do hóa viễn thông kích hoạt bùng nổ thanh toán di động cho 129 triệu dân."),
                    M("Vận tải Đường bộ Không Kết nối Cảng Biển", "SERVICES", 9.4, 1.5, 68.0, "Đường sắt Điện khí hóa Addis-Djibouti & Logistics Hàng không", "Ethiopian Airlines Cargo mở rộng mạng bay toàn cầu.")
                },
                new() {
                    R("Phát điện Thủy điện Sạch (GERD) & Xuất khẩu Điện Sang Đông Phi", "ENERGY", 10.6, 22.4, 83.0, 34.0, "Đập Phục Hưng (5.15 GW) biến Ethiopia thành 'pin thủy điện' cấp điện cho Kenya, Sudan, Djibouti.", "https://www.worldbank.org/en/country/ethiopia"),
                    R("Hub Hàng không Lục địa (Ethiopian Airlines) & Vận tải Hàng hóa Hoa/Nông sản", "SERVICES", 13.8, 17.5, 79.0, 29.0, "Hãng hàng không sinh lời cao nhất và mạng bay lớn nhất châu Phi.", "https://www.imf.org/en/Countries/ETH"),
                    R("Tài chính Di động Telebirr/Safaricom M-Pesa & Chuyển đổi Số", "ECONOMY", 9.4, 24.0, 84.0, 37.0, "Hơn 45 triệu người dùng ví điện tử chỉ trong 3 năm mở cửa.", "https://www.worldbank.org/en/country/ethiopia"),
                    R("Khu Công nghiệp Chế biến Nông sản, Da giày & Dược phẩm", "INDUSTRY", 12.2, 14.8, 72.0, 22.0, "Tận dụng điện thủy điện giá rẻ nhất châu Phi (~3 cent/kWh).", "https://www.adb.org/"),
                    R("Xuất khẩu Cà phê Đặc sản, Hoa tươi & Đậu hạt Công nghệ cao", "AGRICULTURE", 18.6, 11.2, 68.0, 24.0, "Nguồn cung cà phê Arabica hàng đầu thế giới.", "https://www.fao.org/")
                },
                new() {
                    E("Siêu Cụm Trung tâm Dữ liệu & Khai thác Tính toán Dùng Thủy điện Sạch Giá Rẻ", "SCIENCE", 82.0, 27.5, "Cao · Điện sạch thừa tại nguồn GERD", "Hạ tầng tính toán nhập khẩu đắt đỏ", "Tận dụng điện sạch 3 cent/kWh thu hút hạ tầng tính toán và đám mây.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Hành lang Xuất khẩu Điện Xanh Sừng Châu Phi – Ai Cập", "ENERGY", 84.0, 22.0, "Rất cao · Lưới truyền tải khu vực", "Thiếu điện công nghiệp ở các nước láng giềng", "Mở rộng đường dây cao thế liên quốc gia.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/ethiopia"),
                    E("Sản xuất Phân bón Xanh & Hóa chất Dùng Điện Thủy điện (Không Hóa thạch)", "INDUSTRY", 78.0, 21.0, "Cao · Giảm nhập khẩu phân bón đắt", "Nhập khẩu phân bón hóa học", "Sản xuất amoniac xanh nội địa phục vụ 129 triệu dân nông nghiệp.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Thương mại Số & Thị trường Chứng khoán Mới (Ethiopian Securities Exchange)", "ECONOMY", 76.0, 23.4, "Trung bình · Cải cách thị trường vốn", "Thiếu thị trường vốn dài hạn", "Mở cửa thị trường chứng khoán và ngân hàng ngoại lần đầu tiên.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/ETH"),
                    E("Thanh toán Kiều hối Số & Ví Web3 Kiều bào", "ECONOMY", 70.0, 21.0, "Thấp · Dòng kiều hối lớn", "Kênh chuyển tiền truyền thống phí 7%", "Theo dõi hạ tầng thanh toán xuyên biên giới số hóa.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Canh tác Lạc hậu Thiếu Phân bón & Cơ giới hóa", "AGRICULTURE", 9.5, -3.1, "Nông nghiệp tưới tiêu & Chuỗi lạnh", 66.0, "Áp lực tăng năng suất lương thực."),
                    D("Độc quyền Ngân hàng & Viễn thông Đóng kín", "ECONOMY", 4.8, -8.4, "Ngân hàng mở, Telebirr & M-Pesa", 85.0, "Cải cách mở cửa cạnh tranh."),
                    D("Sử dụng Củi đốt Sinh khối Gây Phá rừng", "ENERGY", 6.2, -5.2, "Lưới điện sạch đô thị & Bếp điện", 74.0, "Điện hóa sinh hoạt bằng điện thủy điện.")
                }),

            // 41. ARGENTINA (AR)
            new("AR", 610, 68.0, 39.0, "Lithium, Vaca Muerta & Phần mềm +20%", 20.5, "Tam giác Lithium & Nông nghiệp Carbon thấp",
                "Argentina nắm giữ các động lực xuất khẩu ngoại tệ cực mạnh: Tam giác Lithium, mỏ khí/dầu đá phiến Vaca Muerta, nông nghiệp đậu tương và trung tâm kỹ sư phần mềm Nam Mỹ.",
                new() {
                    M("Kinh tế Bảo hộ Nhập khẩu Kém Hiệu quả", "INDUSTRY", 12.4, -2.2, 74.0, "Xuất khẩu Năng lượng, Khoáng sản & Dịch vụ Tri thức", "Cải cách mở cửa đầu tư lớn (RIGI) thu hút dòng vốn hạ tầng."),
                    M("Tài chính Tiền mặt & Lạm phát Nội tệ", "ECONOMY", 10.8, -1.5, 85.0, "Fintech (MercadoPago), Thanh toán Số & Tài sản Neo USD", "Tỷ lệ sử dụng ví điện tử và tài sản số phòng hộ lạm phát cao nhất Mỹ Latinh."),
                    M("Nhập khẩu Khí đốt Mùa đông", "ENERGY", 6.2, -14.0, 88.0, "Tự chủ và Xuất khẩu Khí đốt Vaca Muerta", "Đường ống mới biến Argentina từ nước nhập khẩu thành nước xuất khẩu năng lượng ròng.")
                },
                new() {
                    R("Khai thác & Tinh chế Lithium (Tam giác Lithium Tây Bắc)", "ENERGY", 11.4, 24.5, 85.0, 36.0, "Dự báo vươn lên top 3 nhà sản xuất lithium toàn cầu phục vụ chuỗi pin EV.", "https://www.iea.org/"),
                    R("Khí đốt & Dầu đá phiến Vaca Muerta (Neuquén)", "ENERGY", 12.8, 20.5, 82.0, 39.0, "Trữ lượng khí đá phiến lớn thứ 2 thế giới bắt đầu xuất khẩu sang Brazil và Chile.", "https://www.worldbank.org/en/country/argentina"),
                    R("Xuất khẩu Dịch vụ Phần mềm, AI & Unicorn Tech (MercadoLibre/Globant)", "SCIENCE", 11.2, 16.8, 79.0, 45.0, "Đội ngũ kỹ sư trình độ cao phục vụ trực tiếp múi giờ Hoa Kỳ.", "https://www.imf.org/en/Countries/ARG"),
                    R("Nông nghiệp Chính xác Xuất khẩu (Đậu tương, Ngô, Thịt bò)", "AGRICULTURE", 15.6, 12.4, 73.0, 26.0, "Ứng dụng gieo hạt trực tiếp không cày xới bảo tồn carbon đất.", "https://www.fao.org/"),
                    R("Hệ sinh thái Fintech MercadoPago & Tài sản Số Phòng hộ", "ECONOMY", 10.5, 19.2, 81.0, 38.0, "Thanh toán QR và quản lý dòng tiền số phổ cập toàn dân.", "https://www.bis.org/")
                },
                new() {
                    E("Nhà máy Hóa lỏng LNG Vaca Muerta Xuất khẩu Châu Âu & Châu Á", "ENERGY", 87.0, 26.5, "Rất cao · Luật ưu đãi RIGI", "Khí đốt bị kẹt nội địa thiếu đường ống", "Xuất khẩu khí sạch trực tiếp ra thị trường toàn cầu từ 2027+.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Khai thác Lithium Chiết xuất Trực tiếp (DLE) Tiết kiệm Nước", "ENERGY", 85.0, 25.0, "Rất cao · Vốn Rio Tinto/Arcadium", "Hồ bay hơi truyền thống mất 18 tháng", "Tăng gấp đôi tốc độ thu hồi lithium cho pin xe điện.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/argentina"),
                    E("Cụm Dự án Đồng Khổng lồ Vùng Andes (San Juan / Salta)", "INDUSTRY", 82.0, 22.4, "Rất cao · Nhu cầu đồng chuyển đổi xanh", "Mỏ đồng chưa được đầu tư hạ tầng", "Cung ứng đồng cho lưới điện AI và xe điện toàn cầu.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/ARG"),
                    E("Tokenization Nông sản & Thanh toán Stablecoin Thương mại", "ECONOMY", 78.0, 24.0, "Thấp · Cộng đồng Web3 mạnh nhất LatAm", "Rào cản thanh toán ngoại hối chậm", "Theo dõi áp dụng tài sản số trong thanh toán B2B và bảo toàn giá trị.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Hạt nhân Mô-đun Nhỏ CAREM & Công nghệ Vũ trụ Vệ tinh", "SCIENCE", 73.0, 18.5, "Cao · INVAP", "Thiết bị y tế & năng lượng nhập khẩu", "Xuất khẩu lò phản ứng nghiên cứu và vệ tinh radar.", "THEO DÕI", "https://www.world-nuclear.org/")
                },
                new() {
                    D("Lắp ráp Hàng tiêu dùng Bảo hộ Giá cao", "INDUSTRY", 5.8, -6.2, "Nhập khẩu cạnh tranh & Xuất khẩu khoáng sản/nông nghiệp", 74.0, "Mở cửa thị trường loại bỏ doanh nghiệp kém hiệu quả."),
                    D("Nhập khẩu Nhiên liệu Hóa thạch Mùa đông", "ENERGY", 3.4, -15.0, "Khí Vaca Muerta & Điện gió Patagonia", 88.0, "Đảo ngược cán cân thương mại năng lượng."),
                    D("Giao dịch Tiền mặt Bị Mất giá Nhanh", "ECONOMY", 4.2, -9.8, "Ví số & Thanh toán QR", 85.0, "Chuyển sang tài sản số và ví điện tử.")
                }),

            // 42. CHILE (CL)
            new("CL", 350, 70.2, 38.0, "Đồng, Lithium & Hydro Xanh +18%", 18.0, "Khai khoáng Tự hành & Cáp quang Thái Bình Dương",
                "Chile là nhà cung cấp đồng số 1 và lithium số 2 thế giới — hai kim loại cốt lõi của mọi tua-bin gió, xe điện và Data Center AI — song hành với năng lượng mặt trời sa mạc Atacama.",
                new() {
                    M("Khai thác Đồng Hầm lò Nồng độ Quặng Giảm Dùng Điện Than", "INDUSTRY", 17.5, 1.4, 79.0, "Khai khoáng Tự hành Dùng 100% Điện Mặt trời & Nước Biển Khử mặn", "Các mỏ đồng Chile chuyển sang điện tái tạo và tái chế nước biển."),
                    M("Nhiệt điện Than Đang Đóng cửa Sớm", "ENERGY", 7.4, -11.2, 87.0, "Mặt trời Atacama + BESS Pin Lớn Nhất LatAm", "Kế hoạch loại bỏ hoàn toàn nhiệt điện than trước 2035."),
                    M("Nông nghiệp Truyền thống Vùng Trung tâm", "AGRICULTURE", 7.2, 1.8, 66.0, "Trái cây Chuỗi lạnh Xuất khẩu Châu Á & Hải sản Tuần hoàn", "Đẩy mạnh xuất khẩu cherry, việt quất sang Trung Quốc và Mỹ.")
                },
                new() {
                    R("Khai thác & Tinh chế Đồng Sạch (Codelco/BHP) Cho Lưới điện AI & EV", "INDUSTRY", 22.4, 15.8, 82.0, 36.0, "Nhu cầu đồng toàn cầu thiếu hụt cấu trúc giúp biên lợi nhuận Chile duy trì cao.", "https://www.worldbank.org/en/country/chile"),
                    R("Lithium Sa mạc Atacama & Hợp tác Công-Tư Chiết xuất Mới", "ENERGY", 10.6, 18.0, 81.0, 44.0, "Đẩy mạnh công nghệ chiết xuất trực tiếp bảo vệ hệ sinh thái muối.", "https://www.iea.org/countries/chile"),
                    R("Điện Mặt trời Sa mạc Atacama + Hệ thống Pin Lưu trữ BESS Quy mô GW", "ENERGY", 11.2, 22.5, 85.0, 30.0, "Pin BESS giải quyết triệt để tình trạng cắt giảm công suất điện mặt trời ban ngày.", "https://www.iea.org/countries/chile"),
                    R("Nuôi trồng Cá hồi Sạch & Xuất khẩu Nông sản Chuỗi lạnh sang Châu Á", "AGRICULTURE", 9.4, 11.2, 71.0, 26.0, "Hưởng lợi từ các FTA xuyên Thái Bình Dương.", "https://www.fao.org/"),
                    R("Trung tâm Dữ liệu & Cáp quang Humboldt Kết nối Nam Mỹ – Châu Á/Úc", "SCIENCE", 7.8, 17.4, 77.0, 41.0, "Google và chính phủ Chile đầu tư cáp quang biển xuyên Nam Thái Bình Dương.", "https://www.oecd.org/en/countries/chile.html")
                },
                new() {
                    E("Cụm Hydro Xanh & Amoniac Xanh Gió Cực Mạnh Patagonia (Magallanes)", "ENERGY", 88.0, 27.0, "Rất cao · Hệ số gió >60% tại Eo biển Magellan", "Nhiên liệu hóa thạch hàng hải", "Sản xuất nhiên liệu tổng hợp e-Fuels và amoniac xanh xuất khẩu.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/chile"),
                    E("Siêu Cáp quang Humboldt (Chile – Úc – Châu Á) & Data Center AI Santiago", "SCIENCE", 83.0, 23.5, "Cao · Kết nối số Nam Bán Cầu", "Lưu lượng đi vòng qua Bắc Mỹ", "Giảm 50% độ trễ kết nối Nam Mỹ – Châu Á.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/chile.html"),
                    E("Pin Lưu trữ Lưới điện BESS & Tái sử dụng Pin Mỏ Xe tải", "ENERGY", 86.0, 25.4, "Cao · Atacama Storage Boom", "Điện khí nhập khẩu vào ban đêm", "Cấp điện sạch 24/7 cho các mỏ đồng.", "NÊN ĐẦU TƯ", "https://www.iea.org/countries/chile"),
                    E("Công nghệ Khai khoáng Tự hành & Cảm biến AI Lọc Quặng", "INDUSTRY", 79.0, 19.8, "Cao · Nâng hiệu suất thu hồi đồng", "Quặng hàm lượng thấp tốn điện nghiền", "Tăng tỷ lệ thu hồi kim loại từ bãi thải mỏ cũ.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/chile"),
                    E("Fintech Mở (Ley Fintech) & Tokenization Khoáng sản", "ECONOMY", 72.0, 20.0, "Trung bình · CMF Chile", "Tài trợ thương mại hàng hóa truyền thống", "Theo dõi khung Open Finance và tài chính số.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than (Cắt giảm 100% tới 2035)", "ENERGY", 4.5, -12.5, "Mặt trời Atacama + BESS", 89.0, "Chuyển đổi lưới điện nhanh nhất Mỹ Latinh."),
                    D("Khai khoáng Tiêu tốn Nước Ngọt Sa mạc", "INDUSTRY", 5.2, -6.4, "Nước biển khử mặn & Công nghệ DLE", 82.0, "Bắt buộc dùng nước biển hoặc tái chế."),
                    D("Bán lẻ Cửa hàng Cũ Truyền thống", "SERVICES", 4.8, -2.9, "TMĐT & Fintech", 70.0, "Thị trường bán lẻ tập trung và số hóa cao.")
                }),

            // 43. COLOMBIA (CO)
            new("CO", 405, 64.5, 36.5, "Fintech, Du lịch & Nông sản Đặc sản +16%", 16.8, "Nearshoring Dịch vụ Số & Năng lượng Sạch Andes",
                "Colombia chuyển dịch từ phụ thuộc dầu thô/than đá sang dịch vụ số gần bờ cho Mỹ, du lịch sinh thái-văn hóa, nông sản đặc sản và năng lượng gió vùng La Guajira.",
                new() {
                    M("Xuất khẩu Than đá & Dầu thô Truyền thống", "ENERGY", 13.5, -2.1, 71.0, "Điện Gió La Guajira, Mặt trời & Du lịch Sinh thái", "Chính sách hạn chế cấp phép mỏ hóa thạch mới thúc đẩy đa dạng hóa."),
                    M("Nông nghiệp Cà phê Bán thô Không Thương hiệu", "AGRICULTURE", 10.2, 1.9, 68.0, "Cà phê Đặc sản, Bơ Hass & Chuỗi lạnh Xuất khẩu", "Định vị thương hiệu đặc sản biên lợi nhuận cao."),
                    M("Thương mại Tiền mặt Đô thị", "ECONOMY", 10.8, -2.4, 79.0, "Fintech RappiPay / Nequi & Thanh toán Tức thì Bre-B", "Hệ thống thanh toán tức thì quốc gia Bre-B thúc đẩy tài chính số.")
                },
                new() {
                    R("Dịch vụ Công nghệ Nearshoring (IT, BPO Song ngữ & Sáng tạo cho Mỹ)", "SERVICES", 12.6, 17.8, 80.0, 36.0, "Medellín và Bogotá trở thành hub kỹ sư phần mềm cùng múi giờ với New York.", "https://www.worldbank.org/en/country/colombia"),
                    R("Hệ sinh thái Fintech (Nequi, Nu Colombia, Bre-B) & TMĐT", "ECONOMY", 11.8, 18.4, 82.0, 37.0, "Thâm nhập ngân hàng số tăng vọt trong giới trẻ.", "https://www.imf.org/en/Countries/COL"),
                    R("Du lịch Văn hóa, Sinh thái & Làm việc Từ xa (Medellín/Cartagena)", "SERVICES", 13.2, 16.8, 76.0, 34.0, "Lượng khách quốc tế tăng trưởng nhanh nhất Nam Mỹ.", "https://www.worldbank.org/en/country/colombia"),
                    R("Nông nghiệp Đặc sản (Cà phê Specialty, Bơ, Hoa tươi Xuất khẩu Mỹ)", "AGRICULTURE", 11.4, 11.6, 71.0, 26.0, "Cung cấp phần lớn hoa tươi và cà phê cao cấp cho Bắc Mỹ.", "https://www.fao.org/"),
                    R("Năng lượng Mặt trời & Thủy điện Sạch Khu vực Andes", "ENERGY", 8.8, 15.2, 74.0, 28.0, "Mở rộng công suất tái tạo bù đắp El Niño.", "https://www.iea.org/")
                },
                new() {
                    E("Cụm Điện gió Ngoài khơi & Hydro Xanh Caribe (La Guajira)", "ENERGY", 82.0, 23.5, "Rất cao · Gió ổn định vùng Caribe", "Nhiệt điện than xuất khẩu", "Phục vụ tàu biển qua kênh Panama và xuất khẩu amoniac sạch.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Hệ thống Thanh toán Tức thì Bre-B & Tokenization Kiều hối", "ECONOMY", 80.0, 22.8, "Trung bình · Banco de la República", "Thanh toán tiền mặt và phí chuyển tiền cao", "Mở khóa tín dụng số cho hàng triệu hộ kinh doanh nhỏ.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/"),
                    E("Thị trường Tín chỉ Carbon Rừng Amazon-Andes & Bảo tồn Sinh học", "ENERGY", 78.0, 21.5, "Trung bình · Đa dạng sinh học top 2 TG", "Khai thác lâm nghiệp truyền thống", "Thu hút vốn bảo tồn quốc tế.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/"),
                    E("Hạ tầng Đường sắt Tải hàng & Cảng Thái Bình Dương – Caribe", "CONSTRUCTION", 75.0, 16.4, "Rất cao · Kết nối vượt dãy Andes", "Vận tải xe tải đèo núi chi phí cao", "Giảm chi phí logistics xuất khẩu nông sản.", "THEO DÕI", "https://www.imf.org/en/Countries/COL"),
                    E("AI Y tế & Dược phẩm Sinh học Khu vực Andean", "HEALTHCARE", 73.0, 17.5, "Trung bình · Cải cách y tế số", "Quản lý hồ sơ y tế phân mảnh", "Tăng hiệu suất bệnh viện và tiếp cận y tế từ xa.", "THEO DÕI", "https://www.who.int/")
                },
                new() {
                    D("Khai thác Than đá Xuất khẩu Truyền thống", "ENERGY", 6.4, -5.8, "Điện gió La Guajira & Mặt trời", 74.0, "Thị trường châu Âu giảm nhập khẩu than nhiệt."),
                    D("Lắp ráp Hàng hóa Tiêu dùng Kém Cạnh tranh", "INDUSTRY", 5.2, -3.4, "Dịch vụ số nearshoring & Du lịch", 69.0, "Chi phí logistics nội địa cao."),
                    D("Giao dịch Tiền mặt Phi chính thức", "ECONOMY", 5.8, -7.2, "Bre-B & Fintech", 82.0, "Chuyển đổi thanh toán tức thì.")
                }),

            // 44. NEW ZEALAND (NZ)
            new("NZ", 268, 66.0, 35.0, "AgriTech Sạch, Địa nhiệt & Space +15%", 15.8, "Phóng Vệ tinh Rocket Lab & Nông nghiệp 0-Methane",
                "New Zealand biến lợi thế nông nghiệp sữa-hải sản chuẩn mực toàn cầu, điện sạch >85% (thủy điện/địa nhiệt) và bệ phóng tên lửa thương mại (Rocket Lab) thành động lực tăng trưởng mới.",
                new() {
                    M("Chăn nuôi Bò sữa Truyền thống Phát thải Khí mê-tan", "AGRICULTURE", 13.8, 1.4, 72.0, "AgriTech Giảm phát thải, Sữa A2/Hữu cơ & Protein Sinh học", "Áp lực từ chuỗi bán lẻ toàn cầu đòi hỏi giảm dấu chân carbon trên mỗi lít sữa."),
                    M("Xuất khẩu Gỗ Tròn Thô", "AGRICULTURE", 6.4, 0.8, 67.0, "Vật liệu Gỗ Kỹ thuật & Tín chỉ Carbon Rừng", "Nâng cấp chế biến gỗ trong nước."),
                    M("Bán lẻ Truyền thống Thiếu Tự động hóa", "SERVICES", 11.2, 1.8, 65.0, "TMĐT & Dịch vụ Du lịch Sinh thái Cao cấp", "Số hóa chuỗi bán lẻ nội địa.")
                },
                new() {
                    R("Nông nghiệp Sữa – Thịt – Kiwi (Zespri) Chính xác & Truy xuất Carbon", "AGRICULTURE", 16.4, 11.8, 76.0, 29.0, "Fonterra và Zespri dẫn đầu thế giới về thương hiệu nông sản giá trị cao.", "https://www.fao.org/"),
                    R("Công nghệ Vũ trụ Thương mại & Phóng Vệ tinh Nhỏ (Rocket Lab Mahia)", "SCIENCE", 7.2, 22.4, 83.0, 38.0, "Bãi phóng tên lửa tư nhân hoạt động thường xuyên hàng đầu thế giới ngoài Mỹ.", "https://www.oecd.org/en/countries/new-zealand.html"),
                    R("Du lịch Sinh thái Cao cấp & Sản xuất Điện ảnh/VFX (Wētā FX)", "SERVICES", 15.2, 14.5, 74.0, 41.0, "Kết hợp thiên nhiên bảo tồn với công nghệ kỹ xảo điện ảnh và game.", "https://www.worldbank.org/"),
                    R("Năng lượng Địa nhiệt Sạch, Thủy điện & Gió Ngoài khơi", "ENERGY", 9.4, 15.8, 79.0, 31.0, "Hướng tới mục tiêu 100% điện tái tạo trước 2030.", "https://www.iea.org/countries/new-zealand"),
                    R("Fintech Kế toán Đám mây (Xero) & Ngân hàng Mở", "ECONOMY", 10.6, 14.2, 75.0, 46.0, "Xuất khẩu phần mềm tài chính SME sang Úc, Anh, Bắc Mỹ.", "https://www.imf.org/en/Countries/NZL")
                },
                new() {
                    E("Công nghệ Giảm Khí Mê-tan Chăn nuôi & Lên men Chính xác Sữa", "AGRICULTURE", 86.0, 22.0, "Cao · R&D Nông nghiệp NZ", "Chăn nuôi phát thải cao", "Xuất khẩu công nghệ phụ gia thức ăn và giống bò ít phát thải ra toàn cầu.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Hạ tầng Trung tâm Dữ liệu Xanh Đảo Nam Dùng 100% Thủy điện", "SCIENCE", 82.0, 23.5, "Cao · Khí hậu mát + Điện sạch", "Data Center phụ thuộc điện than", "Đặt cụm đào tạo AI và lưu trữ đám mây Microsoft/AWS tại Auckland & Southland.", "NÊN ĐẦU TƯ", "https://www.oecd.org/en/countries/new-zealand.html"),
                    E("Vận tải Hàng hóa Không gian & Dịch vụ Vệ tinh Châu Á-TBD", "SCIENCE", 80.0, 24.5, "Cao · Rocket Lab Ecosystem", "Dịch vụ phóng vệ tinh đắt đỏ", "Phát triển chòm sao vệ tinh quan sát đại dương và khí hậu.", "NÊN ĐẦU TƯ", "https://www.weforum.org/"),
                    E("Nuôi trồng Hải sản Biển Sâu & Công nghệ Sinh học Tảo Biển", "AGRICULTURE", 75.0, 18.4, "Trung bình · Kinh tế biển xanh", "Đánh bắt ven bờ giới hạn", "Tảo biển làm nguyên liệu giảm khí thải và dược phẩm.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Fintech Ngân hàng Mở & Tài sản Số Chuẩn hóa Châu Đại Dương", "ECONOMY", 71.0, 19.0, "Trung bình · RBNZ", "Chuyển khoản liên quốc gia chậm", "Theo dõi khung quản lý tài sản số và thanh toán thời gian thực.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Nhiệt điện Than/Khí Dự phòng Đảo Bắc", "ENERGY", 3.8, -9.2, "Địa nhiệt, Pin BESS & Điện gió", 85.0, "Thay thế bằng pin lưới điện và địa nhiệt."),
                    D("Xuất khẩu Gỗ Tròn Chưa Qua Chế biến", "AGRICULTURE", 4.1, -3.5, "Gỗ kỹ thuật & Tín chỉ carbon", 70.0, "Tăng giá trị chế biến nội địa."),
                    D("Dịch vụ Tài chính Giấy tờ Truyền thống", "ECONOMY", 4.6, -4.8, "SaaS Kế toán Xero & Fintech", 80.0, "Số hóa toàn diện khối SME.")
                }),

            // 45. PAKISTAN (PK)
            new("PK", 385, 64.0, 38.5, "Bùng nổ Solar Áp mái & IT +21%", 21.5, "Lưới Điện Mặt trời Phân tán & Freelancer AI",
                "Pakistan chứng kiến cuộc cách mạng điện mặt trời áp mái tự phát lớn nhất thế giới để thoát giá điện lưới đắt đỏ, song hành với xuất khẩu IT và số hóa fintech RAAST.",
                new() {
                    M("Nhiệt điện Nhập khẩu Dầu FO/LNG Giá Đắt", "ENERGY", 13.4, -5.8, 86.0, "Điện Mặt trời Áp mái + Pin Lưu trữ Lithium", "Hộ gia đình và nhà máy dệt may nhập hàng chục GW tấm pin mặt trời giá rẻ."),
                    M("Dệt may Gia công Giá rẻ Không Chứng chỉ Xanh", "INDUSTRY", 15.2, 1.1, 69.0, "Dệt may Tuần hoàn Dùng Điện Mặt trời & May mặc Giá trị cao", "Giảm giá thành sản xuất nhờ điện mặt trời tự chủ."),
                    M("Kinh tế Tiền mặt Phi chính thức", "ECONOMY", 11.4, -2.5, 78.0, "Hệ thống RAAST, Easypaisa & JazzCash", "Mở rộng nhanh thanh toán tức thì không phí cho 245 triệu dân.")
                },
                new() {
                    R("Lắp đặt Điện Mặt trời + Pin BESS Phân tán (Quy mô >17 GW/năm)", "ENERGY", 11.8, 28.5, 89.0, 27.0, "Tốc độ chuyển đổi sang điện mặt trời tư nhân nhanh bậc nhất thế giới.", "https://www.iea.org/"),
                    R("Xuất khẩu Phần mềm IT, Freelancer Toàn cầu & Fintech RAAST", "SCIENCE", 9.6, 21.5, 83.0, 42.0, "Đứng top đầu thế giới về lực lượng freelancer lập trình/AI và tăng trưởng xuất khẩu IT.", "https://www.worldbank.org/en/country/pakistan"),
                    R("Nông nghiệp Hiện đại hóa (Lúa gạo, Bông, Xoài, Sữa) & Chăn nuôi", "AGRICULTURE", 21.4, 10.4, 67.0, 22.0, "Cơ giới hóa nông trại lớn và đầu tư tưới tiêu vùng Punjab.", "https://www.fao.org/"),
                    R("Hạ tầng Hành lang Kinh tế CPEC Giai đoạn 2 (Cảng Gwadar & Đường sắt ML-1)", "CONSTRUCTION", 9.2, 14.2, 72.0, 19.0, "Kết nối cảng biển Ả Rập với khu vực Tây Trung Quốc và Trung Á.", "https://www.imf.org/en/Countries/PAK"),
                    R("Dược phẩm Nội địa & Vật tư Y tế Xuất khẩu Trung Á", "HEALTHCARE", 6.8, 13.8, 70.0, 31.0, "Mở rộng xuất khẩu thuốc generic sang Afghanistan và Trung Á.", "https://www.who.int/")
                },
                new() {
                    E("Hệ sinh thái Pin Lưu trữ BESS Đô thị & Nhà máy Dùng 100% Điện Mặt trời", "ENERGY", 91.0, 31.0, "Trung bình · Hoàn vốn <2.5 năm", "Lưới điện quốc gia giá cao & cắt điện", "Nhu cầu pin lưu trữ tăng bùng nổ theo sau làn sóng lắp tấm pin.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Khai khoáng Đồng & Vàng Reko Diq (Balochistan)", "INDUSTRY", 83.0, 24.0, "Rất cao · Liên doanh Barrick Gold + Saudi", "Khoáng sản chưa khai thác", "Một trong những mỏ đồng chưa khai thác lớn nhất thế giới.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/pakistan"),
                    E("Xuất khẩu Dịch vụ AI, An ninh mạng & KPO Y tế cho Vùng Vịnh", "SCIENCE", 82.0, 24.5, "Thấp · 245 triệu dân trẻ", "Thất nghiệp sinh viên kỹ thuật", "Kết nối trực tiếp nhu cầu chuyển đổi số của Saudi Arabia và UAE.", "NÊN ĐẦU TƯ", "https://www.imf.org/en/Countries/PAK"),
                    E("Xe máy Điện & Xe 3 Bánh Điện Đô thị", "ENERGY", 78.0, 22.0, "Trung bình · Tiết kiệm xăng nhập khẩu", "Xe máy xăng cũ", "Giảm nhập siêu dầu mỏ và ô nhiễm Lahore/Karachi.", "NÊN ĐẦU TƯ", "https://www.adb.org/"),
                    E("Thanh toán Kiều hối Số RAAST & Tài sản Số Quản lý Mới (PVARA)", "ECONOMY", 74.0, 23.0, "Thấp · Dòng kiều hối >30B$/năm", "Chuyển tiền không chính thức Hawala", "Theo dõi khung quản lý tài sản số và thanh toán kiều hối tức thì.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Phát điện Độc quyền Dựa vào Dầu FO & Than Nhập khẩu", "ENERGY", 7.4, -10.2, "Solar áp mái + BESS & Thủy điện", 87.0, "Khách hàng rời bỏ lưới điện quốc gia sang tự sản xuất."),
                    D("Nông nghiệp Lạc hậu Kém Cơ giới hóa", "AGRICULTURE", 8.2, -2.8, "AgriTech tưới nhỏ giọt & Kho lạnh", 66.0, "Thiệt hại lũ lụt và thiếu chuỗi lạnh."),
                    D("Chuyển tiền Phi chính thức & Tiền mặt", "ECONOMY", 5.1, -8.5, "RAAST & Ví điện tử", 82.0, "Số hóa thanh toán thuế và kiều hối.")
                }),

            // 46. BANGLADESH (BD)
            new("BD", 485, 66.5, 41.0, "Dệt may Xanh, Cảng & Fintech +18%", 18.0, "Thoát khỏi LDC 2026: Điện tử & Kinh tế Số",
                "Bangladesh (công xưởng dệt may số 2 thế giới) đang nâng cấp lên nhà máy xanh chuẩn LEED cao nhất toàn cầu, mở rộng cảng nước sâu Matarbari và đa dạng hóa sang điện tử - dược phẩm.",
                new() {
                    M("Dệt may Gia công Giá rẻ Chưa Đạt chuẩn Môi trường", "INDUSTRY", 17.5, 1.8, 76.0, "Nhà máy Dệt may Xanh LEED Platinum & Thời trang Kỹ thuật", "Bangladesh dẫn đầu thế giới về số lượng nhà máy xanh chuẩn LEED."),
                    M("Vận tải Sông Bộ Phân mảnh", "SERVICES", 9.6, 1.5, 72.0, "Cảng Nước sâu Matarbari, Metro Dhaka & Cầu Padma", "Mở khóa tắc nghẽn xuất khẩu hàng hóa."),
                    M("Tài chính Tiền mặt Nông thôn", "ECONOMY", 10.4, -2.2, 83.0, "Ví điện tử bKash / Nagad & Tín dụng Số", "Hơn 75 triệu người dùng bKash thúc đẩy tiêu dùng nội địa.")
                },
                new() {
                    R("Dệt may Xanh Chuẩn LEED & Tự động hóa Chuỗi Cung ứng (RMG 4.0)", "INDUSTRY", 22.8, 13.4, 80.0, 23.0, "Giữ vững thị phần xuất khẩu >45 tỷ USD sang EU và Mỹ nhờ tiêu chuẩn xanh.", "https://www.worldbank.org/en/country/bangladesh"),
                    R("Hệ sinh thái Fintech bKash/Nagad & Thương mại Số 173M Dân", "ECONOMY", 11.4, 19.6, 84.0, 34.0, "Thanh toán di động phủ khắp từ thành thị tới nông thôn.", "https://www.imf.org/en/Countries/BGD"),
                    R("Hạ tầng Siêu Cảng Matarbari, Cầu Padma & Đường sắt Đô thị Dhaka", "CONSTRUCTION", 12.2, 16.5, 76.0, 19.0, "Tạo cửa ngõ biển sâu cho cả vùng Đông Bắc Ấn Độ và vịnh Bengal.", "https://www.adb.org/"),
                    R("Xuất khẩu Dược phẩm Generic & Chế biến Thủy sản Xuất khẩu", "HEALTHCARE", 7.8, 15.8, 73.0, 33.0, "Đáp ứng >97% nhu cầu thuốc nội địa và xuất khẩu sang >150 nước.", "https://www.who.int/"),
                    R("Dịch vụ Freelancer CNTT & Gia công Số", "SCIENCE", 6.4, 18.0, 75.0, 39.0, "Lực lượng kỹ sư trẻ đông đảo trên các sàn làm việc toàn cầu.", "https://www.worldbank.org/en/country/bangladesh")
                },
                new() {
                    E("Lắp ráp Điện tử Tiêu dùng, Pin Xe 2-3 Bánh & Đóng tàu Nhỏ Xuất khẩu", "INDUSTRY", 85.0, 24.0, "Cao · Đa dạng hóa hậu tốt nghiệp LDC 2026", "Phụ thuộc 84% kim ngạch vào dệt may", "Đón làn sóng dịch chuyển gia công từ Trung Quốc.", "NÊN ĐẦU TƯ", "https://www.worldbank.org/en/country/bangladesh"),
                    E("Năng lượng Mặt trời Áp mái KCN & Cáp Điện Sạch Khu vực", "ENERGY", 83.0, 22.5, "Cao · Giảm phụ thuộc nhập khẩu LNG", "Nhiệt điện khí/dầu giá cao", "Lắp đặt solar trên mái hàng nghìn nhà máy dệt may.", "NÊN ĐẦU TƯ", "https://www.iea.org/"),
                    E("Trung tâm Trung chuyển Vịnh Bengal (Matarbari Deep-Sea Hub)", "SERVICES", 80.0, 19.5, "Rất cao · Cửa ngõ Nam Á", "Cảng Chittagong quá tải phụ thuộc tàu trung chuyển", "Tiếp nhận tàu container lớn đi thẳng châu Âu/Mỹ.", "NÊN ĐẦU TƯ", "https://www.adb.org/"),
                    E("Thương mại Điện tử B2B & Chuỗi Lạnh Nông sản/Thủy sản", "AGRICULTURE", 76.0, 17.8, "Trung bình · 173 triệu người tiêu dùng", "Chuỗi phân phối nhiều tầng trung gian", "Giảm thất thoát nông sản vùng đồng bằng sông Hằng.", "NÊN ĐẦU TƯ", "https://www.fao.org/"),
                    E("Thanh toán Số Xuyên biên giới & Kiều hối Digital Takas", "ECONOMY", 72.0, 21.0, "Trung bình · Bangladesh Bank", "Kiều hối qua kênh phi chính thức", "Theo dõi cải cách thanh toán kiều hối >24 tỷ USD/năm.", "THEO DÕI TOÀN CẦU", "https://www.bis.org/")
                },
                new() {
                    D("Xưởng Dệt may Nhỏ Lạc hậu Không Xử lý Nước thải", "INDUSTRY", 6.8, -6.2, "Nhà máy xanh LEED & Thời trang kỹ thuật", 79.0, "Nhãn hàng EU/Mỹ cắt đơn hàng không đạt chuẩn ESG."),
                    D("Nhiệt điện Dầu Chạy Thue Giá Đắt", "ENERGY", 5.2, -7.5, "Solar áp mái công nghiệp & Điện gió ven biển", 78.0, "Gánh nặng ngoại tệ nhập khẩu nhiên liệu."),
                    D("Giao dịch Tiền mặt & Chuyển tiền Kiều hối Thủ công", "ECONOMY", 4.9, -8.4, "bKash, Nagad & Ngân hàng số", 84.0, "Ưu đãi chính sách cho kiều hối qua kênh số.")
                })
        };

        return list.ToDictionary(x => x.GeoCode, StringComparer.OrdinalIgnoreCase);
    }
}
