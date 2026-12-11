using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Động cơ Phân tích Địa chính trị, Nguyên thủ Quốc gia, Đối thủ Chiến lược,
/// Cơ chế Bù đắp Điểm yếu 2027–2036 và Chỉ số Niềm tin Tương lai cho 14 nền kinh tế lớn.
/// Thay thế hoàn toàn phép chiếu nhân cơ học bằng mô hình đa nhân tố minh bạch.
/// </summary>
public class GeopoliticalForecastEngine
{
    public const string FormulaSummaryLabel =
        "Biến động = f(Ma sát Lãnh đạo & Thuế quan, Dịch chuyển China+1, Bù đắp điểm yếu đích, Niềm tin 2026➔2036, Sóng ngành)";

    private sealed record CountrySeed(
        string GeoCode,
        string CountryNameVi,
        string FlagEmoji,
        string RegionTag,
        string LeaderName,
        string LeaderRole,
        string TermContext,
        string LeadershipStyleTag,
        string PersonalityAndDoctrine,
        int Confidence2026,
        int Confidence2036,
        string ConfidenceRationaleVi,
        double CatchUp2036PullPct,
        string MacroOutlookSummaryVi,
        StrategicRivalItemDto[] Rivals,
        CountryWeaknessItemDto[] Weaknesses2026,
        CatchUpDriverItemDto[] CatchUpDrivers);

    private sealed record BilateralRule(
        string CountryA,
        string CountryB,
        string RelationshipStatus,
        string RelationshipLabelVi,
        double LeaderFrictionImpactPct,
        double TariffDragPct,
        double ChinaPlusOneReroutingBonusPct,
        string StrategicThesisVi,
        string[] KeyFlashpoints,
        string VietnamSpilloverVi);

    private static readonly IReadOnlyList<CountrySeed> CountrySeeds = new[]
    {
        new CountrySeed(
            GeoCode: "US",
            CountryNameVi: "Hoa Kỳ",
            FlagEmoji: "🇺🇸",
            RegionTag: "Bắc Mỹ · Siêu cường Công nghệ & Tài chính",
            LeaderName: "Donald Trump (2025–2029) & Chu kỳ Hậu-2029",
            LeaderRole: "Tổng thống Hoa Kỳ",
            TermContext: "Nhiệm kỳ 2 (2025–2029) theo học thuyết America First; bầu cử 2028 mở ra chu kỳ 2029–2036 duy trì đồng thuận lưỡng đảng về tự chủ chip/AI và kiềm chế Trung Quốc.",
            LeadershipStyleTag: "Giao dịch trực diện · Thuế quan đối ứng · Phi điều tiết",
            PersonalityAndDoctrine: "Phong cách đàm phán trực diện kiểu thương nhân (transactional), dùng thuế quan đối ứng và kiểm soát xuất khẩu chip làm đòn bẩy buộc tập đoàn rút nhà máy khỏi Trung Quốc hoặc sản xuất tại Mỹ. Đồng thời cắt thuế doanh nghiệp, nới lỏng thủ tục năng lượng – AI để giữ vị thế số 1 về điện toán và đồng USD.",
            Confidence2026: 76,
            Confidence2036: 81,
            ConfidenceRationaleVi: "Niềm tin 2026 chịu nhiễu ngắn hạn từ thuế quan và thâm hụt ngân sách, nhưng tăng lên 81 vào 2036 nhờ Mỹ nắm trọn hệ sinh thái AI lõi, vốn mạo hiểm sâu nhất thế giới, tự chủ năng lượng LNG/hạt nhân SMR và năng suất lao động bứt phá.",
            CatchUp2036PullPct: 16.0,
            MacroOutlookSummaryVi: "Bất ổn chính sách thương mại 2026–2028 tạo rung lắc ngắn hạn nhưng lại buộc chuỗi cung ứng toàn cầu tái cấu trúc xoay quanh trục Mỹ – đồng minh. Hậu-2029, lợi thế AI + năng lượng rẻ giúp Mỹ giữ vai trò đầu tàu cầu tiêu dùng và vốn công nghệ.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Trung Quốc",
                    FrictionType = "Đối đầu Toàn diện (Chip, AI, Thuế quan, Biển Đông)",
                    IntensityScore = 94,
                    RivalStrategyVi = "Trung Quốc đẩy mạnh tự chủ bán dẫn nội địa, trợ cấp xe điện/pin mặt trời/AI mã nguồn mở và mở rộng thanh toán bằng NDT để phá vòng vây công nghệ Mỹ.",
                    ImpactSummaryVi = "Thương mại song phương Mỹ–Trung thu hẹp mạnh ở hàng công nghệ cao & lắp ráp trực tiếp (-40% đến -58%), kích hoạt làn sóng chuyển đơn hàng sang Việt Nam, Ấn Độ và Mexico."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "DE",
                    RivalNameVi = "Liên minh Châu Âu / Đức",
                    FrictionType = "Cạnh tranh Trợ cấp Công nghiệp & Thuế quan Ô tô/Xanh",
                    IntensityScore = 54,
                    RivalStrategyVi = "EU áp thuế biên giới carbon CBAM, siết quy định AI/Big Tech Mỹ và bơm gói tái công nghiệp hóa để giữ vốn sản xuất ở lại châu Âu.",
                    ImpactSummaryVi = "Tạo ma sát thương mại cục bộ ở ô tô, thép và dịch vụ số nhưng vẫn giữ liên minh tài chính – quốc phòng chặt chẽ."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "RU",
                    RivalNameVi = "Nga",
                    FrictionType = "Trừng phạt Tài chính, Năng lượng & Địa chính trị",
                    IntensityScore = 88,
                    RivalStrategyVi = "Nga né hệ thống SWIFT, bán dầu khí chiết khấu cho châu Á và gắn kết trục năng lượng – quốc phòng với Trung Quốc.",
                    ImpactSummaryVi = "Thương mại Mỹ–Nga gần như đóng băng; Mỹ hưởng lợi lớn từ xuất khẩu LNG sang châu Âu thay thế khí đốt Nga."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Nợ công cao (~124% GDP) & chi phí trả lãi lớn",
                    Severity = "Cao",
                    DetailVi = "Thâm hụt tài khóa kéo dài khiến lợi suất trái phiếu kho bạc Mỹ duy trì vùng cao, gây sức ép định giá tài sản và tỷ giá toàn cầu."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Lưới điện cũ nghẽn khi Data Center AI tăng vọt",
                    Severity = "Cao",
                    DetailVi = "Nhu cầu điện cho siêu trung tâm dữ liệu AI tăng gấp 3 lần trong khi thời gian đấu nối lưới truyền tải mất 4–6 năm."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Phụ thuộc nhập khẩu đất hiếm, linh kiện & sản xuất phần cứng",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Chi phí nhân công Mỹ đắt gấp 5–8 lần châu Á khiến nhiều khâu sản xuất phần cứng khó hồi hương 100%."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Điện hạt nhân module nhỏ (SMR) + khí đá phiến cấp điện riêng cho AI",
                    RealizationHorizon = "2028–2035",
                    OffsetPowerScore = 86,
                    OffsetsWeakness = "Lưới điện cũ nghẽn khi Data Center AI tăng vọt",
                    DetailVi = "Các hãng hyperscaler Mỹ ký hợp đồng trực tiếp điện hạt nhân SMR và tái khởi động nhà máy điện hạt nhân, tháo nút thắt năng lượng AI."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Tăng năng suất 2,5–3%/năm nhờ AI Tác nhân & Robot công nghiệp",
                    RealizationHorizon = "2027–2036",
                    OffsetPowerScore = 88,
                    OffsetsWeakness = "Nợ công cao (~124% GDP) & chi phí trả lãi lớn",
                    DetailVi = "Tự động hóa phần mềm doanh nghiệp và nhà máy robot hóa giúp GDP thực tăng nhanh hơn chi phí nợ, ổn định tỷ lệ nợ/GDP hậu-2030."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Mạng lưới Friend-shoring (CHIPS Act + trục VN/IN/MX/TW/JP)",
                    RealizationHorizon = "2027–2033",
                    OffsetPowerScore = 82,
                    OffsetsWeakness = "Phụ thuộc nhập khẩu đất hiếm, linh kiện & sản xuất phần cứng",
                    DetailVi = "Kết hợp nhà máy fab tiên tiến tại Arizona/Texas với chuỗi đóng gói – lắp ráp tại Việt Nam, Ấn Độ, Mexico và Malaysia."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "CN",
            CountryNameVi: "Trung Quốc",
            FlagEmoji: "🇨🇳",
            RegionTag: "Đông Á · Siêu công xưởng Tự chủ Công nghệ",
            LeaderName: "Tập Cận Bình (Xi Jinping)",
            LeaderRole: "Chủ tịch nước & Tổng Bí thư ĐCS Trung Quốc",
            TermContext: "Quyền lực tập trung cao độ xuyên suốt giai đoạn 2026–2032+; định hướng chiến lược 'Lực lượng sản xuất chất lượng mới' (New Quality Productive Forces).",
            LeadershipStyleTag: "Kiên định dài hạn · Tập trung nhà nước · Tự chủ lõi",
            PersonalityAndDoctrine: "Tư duy kỷ luật, ưu tiên an ninh quốc gia và tự chủ công nghệ lõi (bán dẫn, AI, hàng không, năng lượng mới) lên trên tăng trưởng bất động sản ngắn hạn. Sẵn sàng chịu đau ngắn hạn để thanh lọc nợ địa phương và dồn toàn bộ nguồn lực ngân hàng quốc doanh vào sản xuất công nghệ cao, 'nhà máy tối' (dark factories) và xuất khẩu sang Global South.",
            Confidence2026: 64,
            Confidence2036: 62,
            ConfidenceRationaleVi: "Niềm tin dòng vốn phương Tây giảm nhẹ từ 64 xuống 62 do rủi ro thuế quan Mỹ–EU, giảm phát kéo dài và dư địa bất động sản cạn; tuy nhiên niềm tin về năng lực sản xuất xanh – robot – AI giá rẻ của Trung Quốc vẫn cực mạnh tại châu Á và Global South.",
            CatchUp2036PullPct: 12.0,
            MacroOutlookSummaryVi: "Trung Quốc không sụp đổ mà chuyển hóa mạnh: mất thị phần xuất khẩu trực tiếp sang Mỹ (-40%+) nhưng bù đắp bằng xuất khẩu máy móc, linh kiện trung gian, xe điện và hạ tầng năng lượng sạch sang ASEAN (đặc biệt Việt Nam, Indonesia), Trung Đông, Mỹ Latinh và châu Phi.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "US",
                    RivalNameVi = "Hoa Kỳ",
                    FrictionType = "Chiến tranh Thuế quan, Cấm vận Chip EUV & AI",
                    IntensityScore = 94,
                    RivalStrategyVi = "Mỹ áp thuế đối ứng 45–60%+, chặn chip AI tiên tiến và ép đồng minh hạn chế đầu tư công nghệ vào Trung Quốc.",
                    ImpactSummaryVi = "Kéo tụt mạnh dòng xuất khẩu trực tiếp TQ➔Mỹ nhưng kích thích doanh nghiệp TQ lập nhà máy vệ tinh tại Việt Nam, Mexico, Hungary và Ả Rập Xê Út."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "IN",
                    RivalNameVi = "Ấn Độ",
                    FrictionType = "Tranh giành Vị thế Công xưởng Sản xuất & Ảnh hưởng Châu Á",
                    IntensityScore = 76,
                    RivalStrategyVi = "Ấn Độ tận dụng dân số trẻ, gói trợ cấp PLI và quan hệ ấm với Mỹ để hút dây chuyền iPhone, điện tử và dược phẩm rời khỏi Trung Quốc.",
                    ImpactSummaryVi = "Cạnh tranh trực diện ở phân khúc lắp ráp phổ thông, buộc Trung Quốc leo lên phân khúc robot, pin thể rắn và thiết bị công nghiệp."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "DE",
                    RivalNameVi = "Liên minh Châu Âu / Đức",
                    FrictionType = "Thuế chống trợ cấp Xe điện EV & Chống bán phá giá Xanh",
                    IntensityScore = 68,
                    RivalStrategyVi = "EU áp thuế bổ sung lên xe điện sản xuất tại TQ và siết kiểm tra chuỗi cung ứng pin/điện mặt trời.",
                    ImpactSummaryVi = "Thúc đẩy hãng xe & pin TQ chuyển từ xuất khẩu nguyên chiếc sang liên doanh lắp ráp ngay trong lòng EU và ASEAN."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Khủng hoảng dư cung Bất động sản & nợ chính quyền địa phương",
                    Severity = "Rất cao",
                    DetailVi = "Giá nhà giảm làm suy yếu niềm tin tiêu dùng nội địa (tiêu dùng hộ gia đình chỉ ~39% GDP), tạo áp lực giảm phát kéo dài."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Già hóa dân số nhanh & thu hẹp lực lượng lao động trẻ",
                    Severity = "Cao",
                    DetailVi = "Dân số trong độ tuổi lao động giảm ~6–8 triệu người/năm, đẩy chi phí nhân công công xưởng tăng liên tục."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Bị chặn máy quang khắc EUV & GPU AI đầu bảng của Mỹ/Hà Lan",
                    Severity = "Cao",
                    DetailVi = "Hạn chế năng lực sản xuất chip tiến trình dưới 3nm trong ngắn hạn."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Siêu tự động hóa 'Nhà máy tối' (Dark Factories) & Robot hình người",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 90,
                    OffsetsWeakness = "Già hóa dân số nhanh & thu hẹp lực lượng lao động trẻ",
                    DetailVi = "Trung Quốc chiếm >50% lượng robot công nghiệp lắp mới toàn cầu, bù đắp trực tiếp thiếu hụt nhân công bằng sản xuất không đèn 24/7."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Hệ sinh thái AI mã nguồn mở chi phí siêu thấp + tự chủ chip DUV/RISC-V",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 82,
                    OffsetsWeakness = "Bị chặn máy quang khắc EUV & GPU AI đầu bảng của Mỹ/Hà Lan",
                    DetailVi = "Tối ưu thuật toán AI hiệu suất cao trên cụm chip nội địa (Huawei Ascend, RISC-V) và đóng gói tiên tiến để thu hẹp khoảng cách điện toán."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Xuất khẩu chuỗi cung ứng xanh (EV, BESS, Solar) sang Global South & ASEAN",
                    RealizationHorizon = "2027–2036",
                    OffsetPowerScore = 84,
                    OffsetsWeakness = "Khủng hoảng dư cung Bất động sản & nợ chính quyền địa phương",
                    DetailVi = "Chuyển dòng vốn từ bất động sản sang xuất khẩu thiết bị chuyển dịch năng lượng và linh kiện trung gian sang các trung tâm China+1."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "VN",
            CountryNameVi: "Việt Nam",
            FlagEmoji: "🇻🇳",
            RegionTag: "Đông Nam Á · Trung tâm China+1 & Kỷ nguyên Vươn mình",
            LeaderName: "TBT Tô Lâm & Thủ tướng Phạm Minh Chính",
            LeaderRole: "Tổng Bí thư ĐCS VN & Thủ tướng Chính phủ",
            TermContext: "Đại hội XIV (2026–2031) & tầm nhìn 2036: 'Kỷ nguyên vươn mình của dân tộc', đặt mục tiêu tăng trưởng GDP hai chữ số dựa trên cải cách thể chế, hạ tầng chiến lược và kinh tế số.",
            LeadershipStyleTag: "Cải cách thể chế quyết liệt · Tinh gọn bộ máy · Ngoại giao Cây tre",
            PersonalityAndDoctrine: "TBT Tô Lâm thúc đẩy cuộc cách mạng tinh gọn bộ máy hành chính, tháo gỡ điểm nghẽn pháp lý ('điểm nghẽn của điểm nghẽn') và đặt kinh tế tư nhân – khoa học công nghệ (Nghị quyết 57) làm động lực đột phá. Thủ tướng Phạm Minh Chính điều hành thực chiến theo phương châm 'chỉ bàn làm, không bàn lùi', đốc thúc tiến độ cao tốc, sân bay Long Thành, lưới điện 500kV và giữ cân bằng khéo léo Ngoại giao Cây tre với cả Mỹ, Trung Quốc, Nhật, Hàn, EU.",
            Confidence2026: 72,
            Confidence2036: 86,
            ConfidenceRationaleVi: "Niềm tin dài hạn tăng mạnh +14 điểm (72 ➔ 86) nhờ bộ máy tinh gọn giảm chi phí tuân thủ, mạng lưới 17+ FTA, vị trí sát vách chuỗi cung ứng Hoa Nam nhưng hưởng lợi trực tiếp từ làn sóng Friend-shoring của Mỹ, Đài Loan, Nhật và Hàn Quốc.",
            CatchUp2036PullPct: 28.0,
            MacroOutlookSummaryVi: "Việt Nam là một trong 3 quốc gia hưởng lợi cấu trúc lớn nhất thập kỷ 2026–2036. Dù 2026 còn đối mặt rủi ro kiểm soát xuất xứ từ Mỹ và áp lực điện sạch, việc triển khai nhanh Quy hoạch điện VIII + DPPA, đường sắt tốc độ cao, cảng nước sâu và trung tâm AI/OSAT giúp Việt Nam bứt phá lên nấc thang giá trị cao.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "IN",
                    RivalNameVi = "Ấn Độ",
                    FrictionType = "Cạnh tranh Hút FDI Điện tử, Lắp ráp & Dịch vụ IT",
                    IntensityScore = 72,
                    RivalStrategyVi = "Ấn Độ tung gói trợ cấp PLI hàng chục tỷ USD, thị trường nội địa 1,4 tỷ dân và đội ngũ kỹ sư IT khổng lồ để giành đơn hàng Apple, bán dẫn và AI Cloud.",
                    ImpactSummaryVi = "Ép Việt Nam phải nhanh hơn về thủ tục đất đai, cảng biển và chuyển từ gia công lắp ráp sang đóng gói chip OSAT + AI chuyên ngành."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "ID",
                    RivalNameVi = "Indonesia",
                    FrictionType = "Cạnh tranh Hút FDI ASEAN, Pin EV & Chuỗi cung ứng Xanh",
                    IntensityScore = 66,
                    RivalStrategyVi = "Indonesia tận dụng độc quyền niken toàn cầu, quy mô thị trường 280 triệu dân và chính sách chế biến sâu (downstreaming) để hút tỷ USD nhà máy pin/EV.",
                    ImpactSummaryVi = "Việt Nam thắng thế ở chuỗi cung ứng điện tử – bán dẫn – logistics gần Hoa Nam, trong khi Indonesia mạnh về nguyên liệu pin và tài nguyên."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "MX",
                    RivalNameVi = "Mexico",
                    FrictionType = "Cạnh tranh Xuất khẩu Trực tiếp vào Thị trường Mỹ",
                    IntensityScore = 64,
                    RivalStrategyVi = "Mexico dựa vào hiệp định USMCA và đường biên giới đất liền với Mỹ để hút nhà máy ô tô, điện gia dụng và thiết bị công nghiệp (Nearshoring).",
                    ImpactSummaryVi = "Hàng cồng kềnh có xu hướng về Mexico, nhưng điện tử tinh vi, linh kiện bán dẫn và dệt may/nông sản chế biến vẫn dồn về Việt Nam."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Nguy cơ thiếu điện sạch 24/7 cho KCN công nghệ cao & Data Center",
                    Severity = "Cao",
                    DetailVi = "Nhu cầu điện miền Bắc và các cụm Data Center/OSAT tăng 11–13%/năm trong khi nguồn điện nền sạch và truyền tải cần mở rộng gấp."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Áp lực chứng minh xuất xứ (ROO) & rủi ro thuế đối ứng Mỹ do thặng dư thương mại lớn",
                    Severity = "Cao",
                    DetailVi = "Thặng dư thương mại với Mỹ vượt >120 tỷ USD khiến hàng trung chuyển từ Trung Quốc dễ bị Mỹ soi thuế chống lẩn tránh."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Chi phí logistics còn ~16,5% GDP & thiếu kỹ sư bán dẫn/AI bậc cao",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Tỷ lệ nội địa hóa phụ trợ mới ~35–40%, phụ thuộc nhiều linh kiện nhập khẩu từ Trung Quốc và Hàn Quốc."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Quy hoạch điện VIII, cơ chế mua điện trực tiếp DPPA & Điện hạt nhân Ninh Thuận / SMR",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 88,
                    OffsetsWeakness = "Nguy cơ thiếu điện sạch 24/7 cho KCN công nghệ cao & Data Center",
                    DetailVi = "Mở khóa điện gió ngoài khơi, pin lưu trữ BESS, điện khí LNG và tái khởi động điện hạt nhân đảm bảo điện sạch ổn định cho fab chip và GPU Cloud."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Cải cách tinh gọn bộ máy + Cảng nước sâu Cái Mép/Lạch Huyện + Đường sắt liên vận & Sân bay Long Thành",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 91,
                    OffsetsWeakness = "Chi phí logistics còn ~16,5% GDP & thiếu kỹ sư bán dẫn/AI bậc cao",
                    DetailVi = "Kéo chi phí logistics xuống dưới 12% GDP, rút ngắn một nửa thời gian cấp phép dự án FDI và kết nối trực tiếp vận tải container xuyên biên giới."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Tăng mua LNG/máy bay/công nghệ Mỹ + nội địa hóa 50.000 kỹ sư bán dẫn & trung tâm tài chính quốc tế TP.HCM/Đà Nẵng",
                    RealizationHorizon = "2027–2036",
                    OffsetPowerScore = 85,
                    OffsetsWeakness = "Áp lực chứng minh xuất xứ (ROO) & rủi ro thuế đối ứng Mỹ do thặng dư thương mại lớn",
                    DetailVi = "Cân bằng thương mại chủ động với Mỹ đồng thời nâng hàm lượng giá trị gia tăng nội địa để đạt chuẩn xuất xứ sạch."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "IN",
            CountryNameVi: "Ấn Độ",
            FlagEmoji: "🇮🇳",
            RegionTag: "Nam Á · Siêu cực Tăng trưởng Mới & Đối trọng Sản xuất",
            LeaderName: "Narendra Modi",
            LeaderRole: "Thủ tướng Ấn Độ",
            TermContext: "Nhiệm kỳ 3 (2024–2029) & tầm nhìn Viksit Bharat 2047; ưu tiên hạ tầng quốc gia Gati Shakti, tự chủ bán dẫn và ngoại giao đa phương thực dụng.",
            LeadershipStyleTag: "Chủ nghĩa dân tộc kinh tế · Make in India · Hạ tầng số DPI",
            PersonalityAndDoctrine: "Lãnh đạo mạnh mẽ, tập trung quyền lực điều hành vào đại dự án hạ tầng vật lý (cao tốc, cảng biển, sân bay) và hạ tầng số công (Aadhaar, UPI). Kết hợp trợ cấp sản xuất PLI với bảo hộ thị trường nội địa khéo léo, vừa bắt tay công nghệ với Mỹ vừa giữ nguồn năng lượng giá rẻ từ Nga/Trung Đông.",
            Confidence2026: 74,
            Confidence2036: 88,
            ConfidenceRationaleVi: "Niềm tin dài hạn vọt lên 88 (+14 điểm) — mức tăng tốc mạnh nhất trong nhóm G20 — nhờ dân số vàng 1,45 tỷ người, tăng trưởng GDP bền vững 6,5–7,5%/năm, chuyển đổi dịch vụ IT sang AI Cloud và vai trò đối trọng chiến lược được phương Tây ưu ái.",
            CatchUp2036PullPct: 29.0,
            MacroOutlookSummaryVi: "Ấn Độ vươn lên nền kinh tế lớn thứ 3 thế giới trước 2030. Dịch vụ BPO thủ công giảm mạnh do AI nhưng được bù đắp vượt trội bởi trung tâm năng lực toàn cầu (GCC), dịch vụ Agentic AI, dược phẩm sinh học và cụm sản xuất điện tử – bán dẫn mới.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Trung Quốc",
                    FrictionType = "Cạnh tranh Trực diện Hút vốn Chuỗi cung ứng & Biên giới",
                    IntensityScore = 78,
                    RivalStrategyVi = "Trung Quốc duy trì lợi thế chuỗi cung ứng phụ trợ dày đặc và giá thành sản xuất thấp hơn Ấn Độ 15–20%.",
                    ImpactSummaryVi = "Ấn Độ phải nhập linh kiện trung gian từ TQ trong ngắn hạn nhưng đang từng bước thay thế ở khâu lắp ráp cuối và vi mạch."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "VN",
                    RivalNameVi = "Việt Nam",
                    FrictionType = "Cạnh tranh Điểm đến China+1 (Điện tử, Dệt may, OSAT)",
                    IntensityScore = 68,
                    RivalStrategyVi = "Việt Nam có độ mở thương mại cao hơn, cảng biển sát chuỗi cung ứng Đông Á và thủ tục FDI linh hoạt hơn.",
                    ImpactSummaryVi = "Hai nền kinh tế chia sẻ làn sóng dịch chuyển khỏi TQ: Ấn Độ thắng quy mô thị trường nội địa & GCC AI, Việt Nam thắng tốc độ xuất khẩu & chuỗi cung ứng liền kề."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Thủ tục đất đai – thuế quan nội địa phức tạp & tỷ lệ đô thị hóa còn thấp",
                    Severity = "Cao",
                    DetailVi = "Khác biệt quy định giữa các bang và thuế nhập khẩu linh kiện cao từng làm chậm tiến độ nhà máy mới."
                },
                new CountryWeaknessItemDto
                {
                    Title = "AI tự động hóa đe dọa mảng BPO / Call-center truyền thống",
                    Severity = "Cao",
                    DetailVi = "Hàng triệu nhân sự gia công nhập liệu và tổng đài cơ bản chịu áp lực chuyển đổi nhanh."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Phụ thuộc nặng nhập khẩu dầu thô & năng lượng hóa thạch",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Nhập khẩu >85% nhu cầu dầu khiến cán cân thương mại nhạy cảm với cú sốc giá năng lượng Trung Đông."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Siêu lưới điện mặt trời 500GW + Hydro xanh & Hạ tầng Gati Shakti",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 88,
                    OffsetsWeakness = "Phụ thuộc nặng nhập khẩu dầu thô & năng lượng hóa thạch",
                    DetailVi = "Giảm mạnh chi phí năng lượng công nghiệp và tỷ trọng nhập khẩu hóa thạch bằng cụm siêu năng lượng mặt trời Gujarat/Rajasthan."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Nâng cấp từ BPO sang 2.400+ Trung tâm R&D & AI Cloud toàn cầu (GCC)",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 92,
                    OffsetsWeakness = "AI tự động hóa đe dọa mảng BPO / Call-center truyền thống",
                    DetailVi = "Các tập đoàn Fortune 500 đặt trung tâm kỹ thuật AI, an ninh mạng và thiết kế vi mạch quy mô lớn tại Bengaluru, Hyderabad và Pune."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Cụm Fab bán dẫn Tata/Micron & đơn giản hóa thuế GST/hải quan số",
                    RealizationHorizon = "2028–2036",
                    OffsetPowerScore = 84,
                    OffsetsWeakness = "Thủ tục đất đai – thuế quan nội địa phức tạp & tỷ lệ đô thị hóa còn thấp",
                    DetailVi = "Hành lang vận tải hàng hóa chuyên biệt (DFC) và số hóa hải quan cắt giảm 30% thời gian thông quan cảng biển."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "DE",
            CountryNameVi: "Liên minh Châu Âu / Đức",
            FlagEmoji: "🇪🇺",
            RegionTag: "Châu Âu · Đầu tàu Công nghiệp Chính xác & Chuẩn ESG",
            LeaderName: "Friedrich Merz (Đức) & Ursula von der Leyen (EC)",
            LeaderRole: "Thủ tướng Đức & Chủ tịch Ủy ban Châu Âu",
            TermContext: "Giai đoạn 2025–2030+: Chuyển trục sang Báo cáo Draghi — nới lỏng phanh nợ để đầu tư quốc phòng, lưới điện sạch, AI công nghiệp và cải cách năng lực cạnh tranh EU.",
            LeadershipStyleTag: "Kỷ luật công nghiệp · Chuẩn mực xanh CBAM · Cải cách Draghi",
            PersonalityAndDoctrine: "Friedrich Merz mang tư duy bảo thủ thân doanh nghiệp, quyết liệt gỡ bỏ quan liêu, nới phanh nợ cho hạ tầng – quốc phòng và giữ chân công nghiệp Đức. Ursula von der Leyen kiên định dùng quyền lực thị trường chung (CBAM, AI Act, quy chuẩn ESG) để định chuẩn luật chơi thương mại toàn cầu và giảm phụ thuộc năng lượng Nga lẫn đất hiếm Trung Quốc.",
            Confidence2026: 60,
            Confidence2036: 67,
            ConfidenceRationaleVi: "Niềm tin 2026 ở vùng thấp (60) do cú sốc giá năng lượng hậu-Nga và suy thoái công nghiệp ô tô Đức, nhưng hồi phục lên 67 vào 2036 khi gói đầu tư lưới điện, quốc phòng, tự động hóa công nghiệp và chuẩn CBAM phát huy hiệu quả.",
            CatchUp2036PullPct: 10.0,
            MacroOutlookSummaryVi: "EU/Đức không còn dựa vào khí đốt rẻ của Nga hay xuất khẩu xe xăng sang Trung Quốc; thay vào đó tái sinh bằng cơ khí chính xác, năng lượng gió biển Bắc, thiết bị quang khắc (ASML), dược phẩm, quốc phòng và xuất khẩu dịch vụ chuẩn hóa ESG/CBAM sang ASEAN – trong đó Việt Nam là đối tác FTA trọng yếu.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "RU",
                    RivalNameVi = "Nga",
                    FrictionType = "Cắt đứt Năng lượng, Trừng phạt Toàn diện & An ninh Châu Âu",
                    IntensityScore = 92,
                    RivalStrategyVi = "Nga chuyển hướng toàn bộ dầu khí sang châu Á và gây sức ép an ninh buộc EU phải tăng chi tiêu quốc phòng mạnh.",
                    ImpactSummaryVi = "Thương mại năng lượng Nga➔EU sụt giảm sâu và vĩnh viễn (-70%+), tái định hình hoàn toàn bản đồ năng lượng châu Âu."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Trung Quốc",
                    FrictionType = "Cạnh tranh Xe điện EV, Công nghiệp Nặng & Giảm rủi ro (De-risking)",
                    IntensityScore = 70,
                    RivalStrategyVi = "Xe điện và máy móc Trung Quốc giá rẻ hơn 25–35% đang lấn sân ngay tại thị trường Đức và châu Âu.",
                    ImpactSummaryVi = "Ép các tập đoàn Đức đa dạng hóa chuỗi cung ứng sang Việt Nam, Ấn Độ, Mexico và Đông Âu."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "US",
                    RivalNameVi = "Hoa Kỳ",
                    FrictionType = "Cạnh tranh Thuế quan Ô tô & Hút vốn Công nghiệp (IRA/Thuế Trump)",
                    IntensityScore = 58,
                    RivalStrategyVi = "Mỹ dùng giá năng lượng rẻ bằng 1/3 châu Âu và đe dọa thuế quan để kéo nhà máy hóa chất, ô tô Đức sang đất Mỹ.",
                    ImpactSummaryVi = "Tạo lực cản nhẹ lên xuất khẩu hàng hóa EU➔Mỹ nhưng đẩy mạnh đầu tư trực tiếp của doanh nghiệp châu Âu ra nước ngoài."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Giá điện công nghiệp cao gấp 2,5–3 lần Mỹ & Trung Quốc",
                    Severity = "Rất cao",
                    DetailVi = "Mất nguồn khí đốt đường ống Nga làm xói mòn lợi thế ngành hóa chất, thép và chế tạo nặng tại Đức."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Chậm chân trong chuyển đổi xe điện phần mềm & mô hình AI nền tảng",
                    Severity = "Cao",
                    DetailVi = "Các hãng xe truyền thống Đức mất thị phần mạnh tại Trung Quốc trước BYD và các hãng xe điện thông minh."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Thủ tục hành chính rườm rà & già hóa dân số nhanh",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Quy định phức tạp làm chậm tốc độ mở rộng startup công nghệ và phê duyệt dự án hạ tầng."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Quỹ hạ tầng & quốc phòng 500+ tỷ EUR của Đức + Liên minh Điện gió Biển Bắc",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 78,
                    OffsetsWeakness = "Giá điện công nghiệp cao gấp 2,5–3 lần Mỹ & Trung Quốc",
                    DetailVi = "Đầu tư mạnh vào lưới truyền tải Bắc–Nam, lưu trữ hydro/BESS và điện gió ngoài khơi kéo dần giá điện công nghiệp xuống sau 2029."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Cơ chế thuế Carbon CBAM & Xuất khẩu Dịch vụ ESG/Kỹ thuật Xanh",
                    RealizationHorizon = "2027–2036",
                    OffsetPowerScore = 82,
                    OffsetsWeakness = "Chậm chân trong chuyển đổi xe điện phần mềm & mô hình AI nền tảng",
                    DetailVi = "Biến tiêu chuẩn xanh thành lợi thế thương mại bảo vệ công nghiệp sạch EU và tạo nhu cầu dịch vụ kiểm toán carbon toàn cầu."
                },
                new CatchUpDriverItemDto
                {
                    Title = "AI Công nghiệp (Industrial AI), Robot chính xác & Tự chủ Thiết bị Chip (ASML/Zeiss)",
                    RealizationHorizon = "2028–2036",
                    OffsetPowerScore = 80,
                    OffsetsWeakness = "Thủ tục hành chính rườm rà & già hóa dân số nhanh",
                    DetailVi = "Kết hợp nền tảng cơ khí chính xác với AI vận hành nhà máy để giữ biên lợi nhuận cao ở thiết bị y tế, hàng không và máy móc bán dẫn."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "JP",
            CountryNameVi: "Nhật Bản",
            FlagEmoji: "🇯🇵",
            RegionTag: "Đông Á · Trung tâm Vốn Rẻ, Vật liệu Chip & Robot",
            LeaderName: "Chính phủ Cải cách LDP Nhật Bản (Hậu-2025)",
            LeaderRole: "Thủ tướng Nhật Bản & Liên minh Kinh tế An ninh",
            TermContext: "Chu kỳ 2026–2036 thoát giảm phát 30 năm, bình thường hóa lãi suất BOJ thận trọng, ưu tiên Đạo luật An ninh Kinh tế và tái công nghiệp hóa bán dẫn Rapidus/TSMC Kumamoto.",
            LeadershipStyleTag: "Đồng thuận thận trọng · An ninh kinh tế · Tái sinh công nghiệp lõi",
            PersonalityAndDoctrine: "Điều hành bằng đồng thuận thể chế chặt chẽ giữa chính phủ, METI và các tập đoàn Keiretsu. Kiên trì rót vốn ưu đãi vực dậy ngành bán dẫn (Kumamoto, Hokkaido), thúc đẩy quản trị doanh nghiệp tăng ROE và đẩy mạnh xuất khẩu vốn FDI sang Đông Nam Á (Việt Nam, Ấn Độ, Mỹ) nhằm bù đắp thị trường nội địa già hóa.",
            Confidence2026: 70,
            Confidence2036: 75,
            ConfidenceRationaleVi: "Niềm tin tăng ổn định từ 70 lên 75 nhờ thoát khỏi giảm phát mãn tính, cải cách quản trị doanh nghiệp TSE hút vốn ngoại, và vai trò không thể thay thế trong vật liệu bán dẫn, robot chính xác và nguồn vốn FDI chất lượng cao.",
            CatchUp2036PullPct: 11.0,
            MacroOutlookSummaryVi: "Dân số già hạn chế tăng trưởng nội địa, nhưng Nhật Bản trở thành 'kho vốn & công nghệ nền' hàng đầu châu Á: rót mạnh vốn vào dịch vụ Cloud/AI tại Việt Nam, xây cụm chip tại Kyushu và dẫn đầu giải pháp kinh tế bạc (Silver Economy).",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Trung Quốc",
                    FrictionType = "Cạnh tranh Xe điện tại ASEAN & Kiểm soát Thiết bị Bán dẫn",
                    IntensityScore = 76,
                    RivalStrategyVi = "Xe điện Trung Quốc đánh mạnh vào thị phần ô tô truyền thống của Toyota/Honda tại Thái Lan và Indonesia.",
                    ImpactSummaryVi = "Thúc đẩy tập đoàn Nhật dồn lực sang xe hybrid/pin thể rắn, vật liệu chip và chuyển dịch mạnh dịch vụ phần mềm sang Việt Nam."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "KR",
                    RivalNameVi = "Hàn Quốc",
                    FrictionType = "Cạnh tranh Công nghệ Pin, Đóng tàu & Vật liệu Điện tử",
                    IntensityScore = 52,
                    RivalStrategyVi = "Hàn Quốc quyết liệt trong chip nhớ HBM AI và hạ tầng điện hạt nhân xuất khẩu.",
                    ImpactSummaryVi = "Hợp tác an ninh dưới ô Mỹ nhưng cạnh tranh sát sao đơn hàng hạ tầng và công nghiệp tại Đông Nam Á."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Già hóa dân số nghiêm trọng nhất G7 & thiếu hụt nhân lực IT/dịch vụ",
                    Severity = "Rất cao",
                    DetailVi = "Hơn 30% dân số trên 65 tuổi tạo nút thắt lao động trầm trọng ở y tế, vận tải và chuyển đổi số doanh nghiệp."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Chậm chuyển đổi số (DX) tại khối doanh nghiệp vừa và nhỏ",
                    Severity = "Cao",
                    DetailVi = "Nhiều hệ thống phần mềm doanh nghiệp cũ kỹ cần hiện đại hóa lên Cloud AI."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Nợ công ~250% GDP & biến động đồng Yên khi BOJ nâng lãi suất",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Dư địa nới lỏng tiền tệ hẹp hơn thập kỷ trước."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Liên minh Kỹ sư AI/Cloud Nhật – Việt & Tự động hóa Robot dịch vụ",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 84,
                    OffsetsWeakness = "Già hóa dân số nghiêm trọng nhất G7 & thiếu hụt nhân lực IT/dịch vụ",
                    DetailVi = "Thuê ngoài chuyển đổi số và AI Agent từ Việt Nam/Ấn Độ kết hợp robot chăm sóc y tế, bù đắp thiếu hụt lao động nội địa."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Tái sinh cụm Bán dẫn Kumamoto (TSMC) + Hokkaido (Rapidus) & Pin thể rắn",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 82,
                    OffsetsWeakness = "Chậm chuyển đổi số (DX) tại khối doanh nghiệp vừa và nhỏ",
                    DetailVi = "Khóa chặt vai trò độc quyền về hóa chất quang khắc, wafer silicon và thiết bị sản xuất chip toàn cầu."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Tái khởi động điện hạt nhân an toàn & Cải cách thị trường vốn TSE",
                    RealizationHorizon = "2027–2033",
                    OffsetPowerScore = 76,
                    OffsetsWeakness = "Nợ công ~250% GDP & biến động đồng Yên khi BOJ nâng lãi suất",
                    DetailVi = "Giảm hóa đơn nhập khẩu LNG và kéo dòng vốn tổ chức quốc tế quay lại cổ phiếu công nghiệp Nhật."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "KR",
            CountryNameVi: "Hàn Quốc",
            FlagEmoji: "🇰🇷",
            RegionTag: "Đông Á · Thủ phủ Chip nhớ AI HBM & Công nghiệp Cao",
            LeaderName: "Chính phủ Hàn Quốc & Liên minh Chaebol K-Chips",
            LeaderRole: "Tổng thống Hàn Quốc & Hội đồng Chiến lược Bán dẫn",
            TermContext: "Giai đoạn 2026–2036: Ổn định thể chế hậu biến động chính trị 2024–2025, dồn 470 tỷ USD vào siêu cụm bán dẫn Yongin và mở rộng trục sản xuất tại Việt Nam – Mỹ.",
            LeadershipStyleTag: "Tốc độ Chaebol · Siêu tập trung công nghệ · Xuất khẩu văn hóa & kỹ thuật",
            PersonalityAndDoctrine: "Dù chính trường nội địa phân cực, đồng thuận chiến lược giữa Nhà nước và các Chaebol (Samsung, SK Hynix, Hyundai, LG) về giữ ngôi vương bộ nhớ AI (HBM), pin EV, quốc phòng và công nghiệp nội dung (K-Content) luôn nhất quán và thực thi ở tốc độ cao.",
            Confidence2026: 72,
            Confidence2036: 78,
            ConfidenceRationaleVi: "Niềm tin tăng từ 72 lên 78 nhờ nắm giữ >80% thị phần chip nhớ băng thông rộng HBM cho toàn bộ hạ tầng AI toàn cầu, bứt phá xuất khẩu quốc phòng – điện hạt nhân và hệ sinh thái sản xuất sâu rộng tại Việt Nam & Mỹ.",
            CatchUp2036PullPct: 15.0,
            MacroOutlookSummaryVi: "Hàn Quốc bù đắp nút thắt dân số siêu già bằng tự động hóa nhà máy cao nhất thế giới và duy trì cứ điểm sản xuất chiến lược số 1 tại Việt Nam (Bắc Ninh, Thái Nguyên, Hải Phòng), mở rộng sang AI, thương mại điện tử xuyên biên giới và chuỗi lạnh ASEAN.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Trung Quốc",
                    FrictionType = "Cạnh tranh Pin EV, Màn hình OLED, Đóng tàu & Thị phần Điện thoại",
                    IntensityScore = 80,
                    RivalStrategyVi = "CATL, BYD và BOE của Trung Quốc cạnh tranh quyết liệt về giá pin, màn hình và xe điện ngay trên sân toàn cầu.",
                    ImpactSummaryVi = "Hàn Quốc rút dần công suất thấp khỏi Trung Quốc, đẩy mạnh đầu tư sang Việt Nam, Mỹ và Ba Lan."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "TW",
                    RivalNameVi = "Đài Loan",
                    FrictionType = "Cạnh tranh Gia công Chip tiên tiến (Samsung Foundry vs TSMC)",
                    IntensityScore = 66,
                    RivalStrategyVi = "TSMC giữ lợi thế áp đảo ở tiến trình 2nm và đóng gói CoWoS cho Nvidia/Apple.",
                    ImpactSummaryVi = "Hàn Quốc phản công bằng độc quyền chip nhớ HBM4 và tích hợp trọn gói bộ nhớ + logic cho trung tâm dữ liệu AI."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Tỷ lệ sinh thấp nhất thế giới (~0,75) & nợ hộ gia đình cao",
                    Severity = "Rất cao",
                    DetailVi = "Sức mua nội địa tăng chậm và thiếu hụt lao động trẻ trong các ngành dịch vụ – đóng tàu."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Kẹt giữa sức ép kiểm soát chip của Mỹ và thị trường Trung Quốc",
                    Severity = "Cao",
                    DetailVi = "Nhà máy chip nhớ của Samsung/SK tại Trung Quốc gặp hạn chế nâng cấp thiết bị thế hệ mới."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Siêu cụm Bán dẫn Yongin & Độc quyền Bộ nhớ AI HBM4/HBM5",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 90,
                    OffsetsWeakness = "Kẹt giữa sức ép kiểm soát chip của Mỹ và thị trường Trung Quốc",
                    DetailVi = "Mỗi GPU AI thế hệ mới cần lượng bộ nhớ HBM gấp 3–4 lần, bảo đảm dòng ngoại tệ khổng lồ suốt thập kỷ."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Mật độ Robot công nghiệp số 1 thế giới + Cứ điểm sản xuất/R&D tại Việt Nam",
                    RealizationHorizon = "2027–2036",
                    OffsetPowerScore = 85,
                    OffsetsWeakness = "Tỷ lệ sinh thấp nhất thế giới (~0,75) & nợ hộ gia đình cao",
                    DetailVi = "Tối ưu hóa chi phí bằng nhà máy thông minh trong nước và hệ sinh thái kỹ sư/sản xuất quy mô lớn tại Việt Nam – ASEAN."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "TW",
            CountryNameVi: "Đài Loan",
            FlagEmoji: "🇹🇼",
            RegionTag: "Đông Á · Trái tim Đúc chip & Phần cứng Máy chủ AI Thế giới",
            LeaderName: "Lại Thanh Đức (Lai Ching-te)",
            LeaderRole: "Tổng thống Đài Loan",
            TermContext: "Nhiệm kỳ 2024–2028 & chu kỳ hậu-2028: Thực thi chiến lược '5 Ngành Công nghiệp Tin cậy' (Bán dẫn, AI, Quốc phòng, An ninh, Truyền thông) và đa dạng hóa cụm sản xuất ra nước ngoài.",
            LeadershipStyleTag: "Kiên định chủ quyền công nghệ · Liên kết Mỹ–Nhật · Đa dạng hóa rủi ro eo biển",
            PersonalityAndDoctrine: "Lại Thanh Đức có lập trường cứng rắn về tự chủ và gắn kết sâu vào chuỗi cung ứng 'dân chủ tin cậy' của Mỹ – Nhật – châu Âu. Đồng thời hỗ trợ các tập đoàn phần cứng Đài Loan (Foxconn, Pegatron, Wistron, ASE) mở rộng mạnh cụm sản xuất máy chủ AI và đóng gói OSAT sang Việt Nam, Mỹ, Nhật và Mexico để phân tán rủi ro địa chính trị.",
            Confidence2026: 71,
            Confidence2036: 68,
            ConfidenceRationaleVi: "Năng lực công nghệ lõi ở đỉnh cao tuyệt đối, nhưng chỉ số niềm tin dài hạn điều chỉnh nhẹ từ 71 xuống 68 do phần bù rủi ro địa chính trị eo biển Đài Loan khiến khách hàng toàn cầu yêu cầu chiến lược 'Taiwan+1' (đặt thêm fab tại Mỹ/Nhật và OSAT/AI server tại Việt Nam).",
            CatchUp2036PullPct: 14.0,
            MacroOutlookSummaryVi: "Đài Loan vẫn giữ ngai vàng đúc chip tiên tiến (2nm/A16) và thiết kế máy chủ AI đến 2036, đồng thời trở thành nhà xuất khẩu công nghệ – vốn FDI bán dẫn & điện tử tăng tốc mạnh nhất sang Việt Nam, Mỹ và Nhật Bản.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Trung Quốc",
                    FrictionType = "Căng thẳng Địa chính trị Eo biển & Cạnh tranh Chuỗi cung ứng Điện tử",
                    IntensityScore = 91,
                    RivalStrategyVi = "Trung Quốc gia tăng sức ép quân sự/kinh tế kết hợp xây chuỗi cung ứng nội địa thay thế linh kiện Đài Loan.",
                    ImpactSummaryVi = "Thúc đẩy các tập đoàn Đài Loan chuyển dịch nhanh đơn hàng xuất Mỹ từ nhà máy tại Trung Quốc sang Việt Nam, Ấn Độ và Mexico."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "KR",
                    RivalNameVi = "Hàn Quốc",
                    FrictionType = "Cạnh tranh Đúc chip Tiên tiến & Đóng gói 3D",
                    IntensityScore = 64,
                    RivalStrategyVi = "Samsung Foundry & Intel Foundry đầu tư lớn để giành lại đơn hàng tiến trình dưới 2nm từ TSMC.",
                    ImpactSummaryVi = "Đài Loan giữ vững lợi thế nhờ hệ sinh thái thiết kế – đóng gói CoWoS và chuỗi máy chủ AI toàn diện."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Rủi ro địa chính trị eo biển khiến khách hàng đòi phân tán sản xuất",
                    Severity = "Rất cao",
                    DetailVi = "Các hãng Mỹ/EU yêu cầu có nguồn cung dự phòng ngoài đảo Đài Loan cho chip và máy chủ AI."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Thiếu điện nền sạch & phụ thuộc 97% năng lượng nhập khẩu",
                    Severity = "Cao",
                    DetailVi = "Các nhà máy EUV siêu tốn điện chịu rủi ro gián đoạn lưới điện vào cao điểm mùa hè."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Mạng lưới 'TSMC Toàn cầu' (Mỹ–Nhật–Đức) + Cụm OSAT & AI Server tại Việt Nam",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 88,
                    OffsetsWeakness = "Rủi ro địa chính trị eo biển khiến khách hàng đòi phân tán sản xuất",
                    DetailVi = "Biến rủi ro tập trung thành mạng lưới sản xuất đa cực mà Đài Loan vẫn nắm trọn R&D, bản quyền và biên lợi nhuận lõi."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Điện gió ngoài khơi eo biển + Lưới lưu trữ BESS & Tối ưu năng lượng chip AI",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 76,
                    OffsetsWeakness = "Thiếu điện nền sạch & phụ thuộc 97% năng lượng nhập khẩu",
                    DetailVi = "Đa dạng hóa nguồn cung điện tái tạo và dự trữ LNG chiến lược cho các khu công nghệ Hsinchu – Tainan."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "RU",
            CountryNameVi: "Liên bang Nga",
            FlagEmoji: "🇷🇺",
            RegionTag: "Á – Âu · Cường quốc Năng lượng & Kinh tế Pháo đài",
            LeaderName: "Vladimir Putin",
            LeaderRole: "Tổng thống Liên bang Nga",
            TermContext: "Nhiệm kỳ 2024–2030+ với quyền lực tập trung tuyệt đối; chuyển dịch dài hạn sang 'Kinh tế pháo đài' hướng Đông và phi đô-la hóa thương mại.",
            LeadershipStyleTag: "Cứng rắn địa chính trị · Kinh tế chiến lược nhà nước · Xoay trục hướng Đông",
            PersonalityAndDoctrine: "Ưu tiên tuyệt đối chủ quyền chiến lược, công nghiệp quốc phòng và an ninh tài nguyên hơn hội nhập tài chính phương Tây. Chấp nhận đứt gãy dài hạn với EU/Mỹ để xây dựng hành lang thanh toán nội tệ, đường ống năng lượng và hành lang vận tải Bắc–Nam kết nối Trung Quốc, Ấn Độ, Iran và Trung Đông.",
            Confidence2026: 38,
            Confidence2036: 32,
            ConfidenceRationaleVi: "Niềm tin vốn quốc tế giảm từ 38 xuống 32 do lệnh trừng phạt phương Tây kéo dài dai dẳng, thiếu hụt công nghệ lõi bán dẫn/AI phương Tây, lạm phát cơ cấu và cạn kiệt lao động kỹ thuật; dòng vốn vào Nga gần như chỉ giới hạn trong khối đối tác phi phương Tây.",
            CatchUp2036PullPct: -10.0,
            MacroOutlookSummaryVi: "Nga duy trì sức bền tài nguyên nhờ dầu khí, phân bón, ngũ cốc và kim loại chiến lược bán sang Trung Quốc – Ấn Độ, nhưng dòng chảy thương mại – tài chính với châu Âu thu hẹp sâu vĩnh viễn và tăng trưởng năng suất công nghệ tụt hậu so với nhóm dẫn đầu AI.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "DE",
                    RivalNameVi = "Liên minh Châu Âu / Đức",
                    FrictionType = "Cấm vận Toàn diện, Đóng băng Tài sản & Cắt đứt Khí đốt",
                    IntensityScore = 92,
                    RivalStrategyVi = "EU thay thế hoàn toàn khí đốt Nga bằng LNG Mỹ/Qatar và điện tái tạo, đồng thời siết trừng phạt đội tàu dầu bóng tối.",
                    ImpactSummaryVi = "Xóa sổ hành lang năng lượng Nga➔Châu Âu từng trị giá hàng trăm tỷ USD."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "US",
                    RivalNameVi = "Hoa Kỳ",
                    FrictionType = "Trừng phạt Thứ cấp Tài chính, Công nghệ & Kiểm soát Xuất khẩu",
                    IntensityScore = 88,
                    RivalStrategyVi = "Mỹ đe dọa trừng phạt thứ cấp lên ngân hàng nước thứ ba thanh toán hàng lưỡng dụng cho Nga.",
                    ImpactSummaryVi = "Làm tăng mạnh chi phí giao dịch thanh toán quốc tế và kéo lùi tốc độ tiếp cận công nghệ AI/chip hiện đại của Nga."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Cô lập tài chính SWIFT & thiếu hụt linh kiện bán dẫn, máy móc chính xác",
                    Severity = "Rất cao",
                    DetailVi = "Chi phí nhập khẩu thay thế tăng cao, lệ thuộc sâu vào nhà cung cấp Trung Quốc và giá bán tài nguyên bị ép chiết khấu."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Lãi suất cao, lạm phát dai dẳng & thiếu hụt lao động kỹ thuật trầm trọng",
                    Severity = "Rất cao",
                    DetailVi = "Kinh tế tập trung chi tiêu công/quốc phòng lấn át đầu tư tư nhân và dịch vụ tiêu dùng."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Đường ống Power of Siberia 2, Tuyến hàng hải Bắc Cực & Hành lang Bắc–Nam",
                    RealizationHorizon = "2028–2036",
                    OffsetPowerScore = 54,
                    OffsetsWeakness = "Cô lập tài chính SWIFT & thiếu hụt linh kiện bán dẫn, máy móc chính xác",
                    DetailVi = "Bù đắp một phần doanh thu xuất khẩu năng lượng & ngũ cốc bằng thị trường Trung Quốc, Ấn Độ và Trung Đông."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Thanh toán nội tệ song phương & Tự chủ nông nghiệp – điện hạt nhân xuất khẩu",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 48,
                    OffsetsWeakness = "Lãi suất cao, lạm phát dai dẳng & thiếu hụt lao động kỹ thuật trầm trọng",
                    DetailVi = "Giữ ổn định nguồn thu từ lúa mì, phân bón và dự án điện hạt nhân Rosatom tại châu Á – châu Phi nhưng khó bù đắp khoảng cách công nghệ AI."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "ID",
            CountryNameVi: "Indonesia",
            FlagEmoji: "🇮🇩",
            RegionTag: "Đông Nam Á · Thủ phủ Niken, Pin EV & Thị trường 280 Triệu Dân",
            LeaderName: "Prabowo Subianto",
            LeaderRole: "Tổng thống Indonesia",
            TermContext: "Nhiệm kỳ 2024–2029 (hướng tới 2034): Mục tiêu tăng trưởng 8%/năm, tiếp nối chiến lược chế biến sâu khoáng sản (Downstreaming), quỹ đầu tư quốc gia Danantara và an ninh lương thực – năng lượng.",
            LeadershipStyleTag: "Quốc gia tài nguyên quyết đoán · Chế biến sâu · Cân bằng không liên kết",
            PersonalityAndDoctrine: "Prabowo điều hành quyết liệt theo phong cách lãnh đạo mạnh, đặt tự chủ lương thực, năng lượng sinh học và chế biến sâu tài nguyên (niken, bauxite, đồng) làm trụ cột. Duy trì lập trường không liên kết thực dụng: nhận vốn luyện kim/pin từ Trung Quốc và Trung Đông đồng thời hút Data Center AI và thương mại số từ Mỹ – Singapore.",
            Confidence2026: 69,
            Confidence2036: 79,
            ConfidenceRationaleVi: "Niềm tin tăng +10 điểm (69 ➔ 79) nhờ quy mô dân số trẻ lớn nhất ASEAN, quyền lực chuỗi cung ứng pin xe điện toàn cầu và làn sóng vốn Trung Đông + Singapore rót mạnh vào FinTech, TMĐT và trung tâm dữ liệu.",
            CatchUp2036PullPct: 21.0,
            MacroOutlookSummaryVi: "Indonesia là đối thủ cạnh tranh FDI lớn nhất của Việt Nam tại ASEAN nhưng theo hướng bổ trợ: Indonesia thống trị chuỗi nguyên liệu pin EV và thị trường tiêu dùng số 280 triệu dân, đang mở rộng mạnh FinTech và logistics đảo.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "VN",
                    RivalNameVi = "Việt Nam",
                    FrictionType = "Cạnh tranh Hút FDI Sản xuất & Trung tâm Tăng trưởng ASEAN",
                    IntensityScore = 66,
                    RivalStrategyVi = "Việt Nam dẫn trước về độ mở thương mại, chuỗi cung ứng điện tử – bán dẫn và chi phí logistics đất liền sát Trung Quốc.",
                    ImpactSummaryVi = "Indonesia cạnh tranh bằng ưu thế tài nguyên pin EV và thị trường tiêu dùng nội địa lớn gấp gần 3 lần."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "SG",
                    RivalNameVi = "Singapore",
                    FrictionType = "Cạnh tranh Hút Data Center, Thanh toán Số & Cảng Trung chuyển",
                    IntensityScore = 54,
                    RivalStrategyVi = "Singapore nắm trung tâm vốn tài chính và luật pháp minh bạch hàng đầu thế giới.",
                    ImpactSummaryVi = "Hình thành hành lang hợp tác – cạnh tranh Batam/Jakarta ↔ Singapore về điện sạch và Data Center AI."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Chi phí logistics liên đảo cao & phụ thuộc nặng điện than cho luyện niken",
                    Severity = "Cao",
                    DetailVi = "Phát thải carbon cao ở các KCN niken khiến pin sản xuất tại Indonesia gặp khó với quy chuẩn xanh Mỹ (IRA) và EU CBAM."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Áp lực thâm hụt ngân sách từ các chương trình an sinh lớn & tỷ giá Rupiah",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Nhà đầu tư trái phiếu theo sát kỷ luật tài khóa của chính quyền mới."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Xanh hóa KCN Niken bằng Thủy điện/Địa nhiệt + Quỹ đầu tư quốc gia Danantara",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 82,
                    OffsetsWeakness = "Chi phí logistics liên đảo cao & phụ thuộc nặng điện than cho luyện niken",
                    DetailVi = "Hạ cường độ phát thải của chuỗi pin EV để đủ chuẩn xuất sang châu Âu và mở rộng cảng nước sâu kết nối quần đảo."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Bùng nổ Kinh tế Số, FinTech & Cụm Data Center AI Batam – Jakarta",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 85,
                    OffsetsWeakness = "Áp lực thâm hụt ngân sách từ các chương trình an sinh lớn & tỷ giá Rupiah",
                    DetailVi = "Hút hàng chục tỷ USD vốn quỹ chủ quyền UAE/Saudi và hãng công nghệ Mỹ – Singapore vào dịch vụ số hóa nội địa."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "MX",
            CountryNameVi: "Mexico",
            FlagEmoji: "🇲🇽",
            RegionTag: "Bắc Mỹ · Cửa ngõ Nearshoring Số 1 vào Thị trường Mỹ",
            LeaderName: "Claudia Sheinbaum",
            LeaderRole: "Tổng thống Mexico",
            TermContext: "Nhiệm kỳ 2024–2030: Trọng tâm đàm phán rà soát hiệp định USMCA 2026 với chính quyền Trump, kế hoạch 'Plan México' thay thế nhập khẩu châu Á và hiện đại hóa năng lượng sạch.",
            LeadershipStyleTag: "Kỹ trị thực dụng · Cân bằng khéo với Washington · Plan México",
            PersonalityAndDoctrine: "Là nhà khoa học khí hậu có phong cách điềm tĩnh, kỷ luật và mềm dẻo nhưng kiên quyết khi đàm phán với Donald Trump. Chủ động triển khai 'Plan México' tăng tỷ lệ nội địa hóa Bắc Mỹ và kiểm soát hàng trung chuyển Trung Quốc để giữ vững đặc quyền miễn thuế USMCA vào thị trường Mỹ.",
            Confidence2026: 66,
            Confidence2036: 75,
            ConfidenceRationaleVi: "Niềm tin 2026 bị kìm hãm bởi lo ngại thuế quan Trump và đàm phán USMCA 2026, nhưng bật lên 75 vào 2036 khi thỏa thuận Bắc Mỹ ổn định trở lại và làn sóng Nearshoring ô tô, thiết bị y tế, máy chủ AI tăng tốc.",
            CatchUp2036PullPct: 18.0,
            MacroOutlookSummaryVi: "Mexico vượt Trung Quốc trở thành đối tác xuất khẩu hàng hóa số 1 vào Mỹ và duy trì lợi thế địa lý tuyệt đối cho hàng công nghiệp nặng/ô tô, dù phải cạnh tranh trực diện với Việt Nam ở mảng điện tử và kiểm soát chặt an ninh – điện nước miền Bắc.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "VN",
                    RivalNameVi = "Việt Nam",
                    FrictionType = "Cạnh tranh Trực diện Đơn hàng Thay thế Trung Quốc vào Mỹ",
                    IntensityScore = 64,
                    RivalStrategyVi = "Việt Nam có chi phí lao động cạnh tranh hơn và hệ sinh thái linh kiện điện tử dày đặc sát Hoa Nam.",
                    ImpactSummaryVi = "Mexico thắng mảng ô tô, thiết bị điện công nghiệp & giao hàng nhanh Bắc Mỹ; Việt Nam thắng mảng điện tử tiêu dùng & đóng gói chip."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "US",
                    RivalNameVi = "Hoa Kỳ",
                    FrictionType = "Sức ép Đàm phán USMCA 2026, Thuế quan & Kiểm soát Biên giới",
                    IntensityScore = 62,
                    RivalStrategyVi = "Chính quyền Trump dùng đe dọa thuế 25% để ép Mexico chặn hàng trung chuyển từ Trung Quốc và kiểm soát nhập cư.",
                    ImpactSummaryVi = "Gây biến động ngắn hạn 2026–2027 nhưng dài hạn lại củng cố vai trò không thể thay thế của chuỗi cung ứng Bắc Mỹ."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Thiếu điện, nước tại các bang KCN phía Bắc & rủi ro an ninh vận tải",
                    Severity = "Cao",
                    DetailVi = "Monterrey và Bajío quá tải lưới điện/nguồn nước khi hàng trăm nhà máy Nearshoring đổ về cùng lúc."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Rủi ro cải cách tư pháp & sức ép thuế quan USMCA từ Washington",
                    Severity = "Cao",
                    DetailVi = "Làm doanh nghiệp FDI trì hoãn quyết định giải ngân lớn trong giai đoạn 2025–2026."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Plan México: Đầu tư 23 tỷ USD lưới điện sạch CFE + Hành lang liên đại dương Tehuantepec",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 80,
                    OffsetsWeakness = "Thiếu điện, nước tại các bang KCN phía Bắc & rủi ro an ninh vận tải",
                    DetailVi = "Mở rộng điện mặt trời/khí tự nhiên và đường sắt vận tải hàng hóa kết nối hai bờ đại dương giảm tải kênh đào Panama."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Tăng nội địa hóa Bắc Mỹ (USMCA 2.0) & Cụm lắp ráp Máy chủ AI/Ô tô điện",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 82,
                    OffsetsWeakness = "Rủi ro cải cách tư pháp & sức ép thuế quan USMCA từ Washington",
                    DetailVi = "Sau khi chốt khung USMCA mới, dòng vốn Mỹ – Nhật – Đài Loan giải ngân mạnh vào nhà máy gần biên giới Texas."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "SG",
            CountryNameVi: "Singapore",
            FlagEmoji: "🇸🇬",
            RegionTag: "Đông Nam Á · Thủ phủ Tài chính, FinTech & Điều phối Vốn ASEAN",
            LeaderName: "Lawrence Wong",
            LeaderRole: "Thủ tướng & Bộ trưởng Tài chính Singapore",
            TermContext: "Thế hệ lãnh đạo 4G (2024–2035+): Chiến lược 'Forward Singapore', biến Singapore thành siêu trung tâm quản lý tài sản, AI đáng tin cậy, thanh toán Nexus và trung chuyển xanh của toàn châu Á.",
            LeadershipStyleTag: "Kỹ trị tinh hoa · Trung lập tin cậy · Đi trước chuẩn mực toàn cầu",
            PersonalityAndDoctrine: "Lawrence Wong là nhà kinh tế học bài bản, điều hành minh bạch, dự báo cao và kiên định giữ vị thế 'thụy sĩ của châu Á' — không chọn phe Mỹ hay Trung Quốc để hút dòng vốn gia tộc, quỹ đầu tư và trụ sở khu vực từ cả hai phía, đồng thời rót mạnh vốn điều phối sang Việt Nam (VSIP thế hệ mới), Malaysia (JS-SEZ) và Indonesia.",
            Confidence2026: 85,
            Confidence2036: 91,
            ConfidenceRationaleVi: "Chỉ số niềm tin cao nhất châu Á (85 ➔ 91) nhờ ổn định thể chế tuyệt đối, pháp quyền minh bạch, hạ tầng tài chính số dẫn đầu thế giới và vị thế hưởng lợi kép mỗi khi địa chính trị Mỹ–Trung căng thẳng.",
            CatchUp2036PullPct: 19.0,
            MacroOutlookSummaryVi: "Càng phân mảnh toàn cầu, Singapore càng giàu lên nhờ vai trò trung tâm định giá, tài trợ thương mại, bảo hiểm hàng hải và thanh toán tức thời ASEAN. Hành lang vốn Singapore ➔ Việt Nam và Singapore ➔ Indonesia tăng tốc mạnh nhất mảng FinTech, KCN xanh và Data Center.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "SA",
                    RivalNameVi = "Trung Đông (UAE / Ả Rập Xê Út)",
                    FrictionType = "Cạnh tranh Hút Quỹ Gia tộc (Family Office), Tài sản số & Trụ sở Khu vực",
                    IntensityScore = 58,
                    RivalStrategyVi = "Dubai và Riyadh tung ưu đãi thuế 0% và nguồn vốn quỹ chủ quyền khổng lồ để hút giới siêu giàu và startup AI/Web3.",
                    ImpactSummaryVi = "Singapore phản công bằng độ sâu thị trường vốn ASEAN, khung quản trị AI tin cậy và mạng lưới thanh toán xuyên biên giới."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "CN",
                    RivalNameVi = "Hồng Kông / Trung Quốc",
                    FrictionType = "Cạnh tranh Trung tâm Tài chính & Quản lý Tài sản Châu Á",
                    IntensityScore = 62,
                    RivalStrategyVi = "Hồng Kông nắm cửa ngõ vốn vào Trung Quốc đại lục và đang phục hồi mảng IPO công nghệ.",
                    ImpactSummaryVi = "Singapore giữ ưu thế áp đảo cho dòng vốn quốc tế tìm điểm đậu trung lập đầu tư vào Đông Nam Á và Ấn Độ."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Giới hạn diện tích đất, chi phí văn phòng – nhân sự đắt đỏ & khan hiếm điện xanh nội đảo",
                    Severity = "Cao",
                    DetailVi = "Không thể xây thêm siêu trung tâm dữ liệu AI hay nhà máy lớn ngay trên đảo quốc do hạn chế năng lượng và đất đai."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Thuế tối thiểu toàn cầu 15% (Pillar Two) giảm lợi thế ưu đãi thuế thuần túy",
                    Severity = "Trung bình",
                    DetailVi = "Phải chuyển từ cạnh tranh thuế suất thấp sang cạnh tranh bằng hệ sinh thái R&D, nhân tài và trợ cấp đổi mới."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Đặc khu Johor–Singapore (JS-SEZ) + Nhập khẩu điện sạch từ Việt Nam/ASEAN",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 90,
                    OffsetsWeakness = "Giới hạn diện tích đất, chi phí văn phòng – nhân sự đắt đỏ & khan hiếm điện xanh nội đảo",
                    DetailVi = "Mở rộng 'hậu phương' đất đai, điện sạch và Data Center AI sang Johor, Batam và hành lang điện gió ngoài khơi Việt Nam – Singapore."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Mạng thanh toán tức thời Project Nexus + Trung tâm Tín chỉ Carbon & AI Governance",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 88,
                    OffsetsWeakness = "Thuế tối thiểu toàn cầu 15% (Pillar Two) giảm lợi thế ưu đãi thuế thuần túy",
                    DetailVi = "Khóa chặt vai trò bộ não tài chính số của 700 triệu dân ASEAN và dòng vốn ESG châu Á."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "SA",
            CountryNameVi: "Ả Rập Xê Út",
            FlagEmoji: "🇸🇦",
            RegionTag: "Trung Đông · Siêu quỹ Vốn Chủ quyền & Chuyển đổi Hậu-Dầu mỏ",
            LeaderName: "Mohammed bin Salman (MBS)",
            LeaderRole: "Thái tử & Thủ tướng Ả Rập Xê Út",
            TermContext: "Quyền lực ổn định dài hạn xuyên suốt 2026–2036+: Giai đoạn nước rút Vision 2030, World Expo 2030, World Cup 2034 và tầm nhìn chuyển sang siêu cường AI – năng lượng sạch – du lịch.",
            LeadershipStyleTag: "Táo bạo siêu dự án · Vốn chủ quyền PIF · Ngoại giao đa cực thực dụng",
            PersonalityAndDoctrine: "MBS có tư duy cải cách tốc độ cao, sẵn sàng chi hàng trăm tỷ USD từ quỹ PIF (~1 nghìn tỷ USD) để bứt thoát khỏi phụ thuộc dầu mỏ trước khi nhu cầu dầu đạt đỉnh. Khéo léo bắt tay cả Mỹ (hạ tầng AI GPU, quốc phòng), Trung Quốc (điện mặt trời, EV, hạ tầng) và mở rộng đầu tư mạnh sang Đông Nam Á – Ấn Độ.",
            Confidence2026: 68,
            Confidence2036: 80,
            ConfidenceRationaleVi: "Niềm tin tăng mạnh +12 điểm (68 ➔ 80) nhờ điều chỉnh thực tế hóa các siêu dự án, tập trung vốn vào hạ tầng AI năng lượng siêu rẻ, logistics Biển Đỏ, du lịch toàn cầu (Expo 2030, World Cup 2034) và tài trợ vốn xanh cho châu Á.",
            CatchUp2036PullPct: 24.0,
            MacroOutlookSummaryVi: "Dù xuất khẩu dầu thô tăng chậm lại do chuyển dịch năng lượng toàn cầu, Ả Rập Xê Út bù đắp ngoạn mục bằng việc biến điện mặt trời giá rẻ nhất thế giới thành siêu trung tâm điện toán AI, hydro xanh và nguồn cung vốn đầu tư hàng đầu cho ASEAN/Ấn Độ.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "SG",
                    RivalNameVi = "UAE & Các trung tâm Tài chính Châu Á",
                    FrictionType = "Cạnh tranh Trụ sở Khu vực (RHQ), Du lịch & Vốn Công nghệ",
                    IntensityScore = 60,
                    RivalStrategyVi = "Dubai và Singapore đi trước hàng thập kỷ về độ mở pháp lý, du lịch và hệ sinh thái tài chính quốc tế.",
                    ImpactSummaryVi = "Riyadh buộc các tập đoàn đa quốc gia mở trụ sở vùng (RHQ) và bơm vốn PIF tạo cầu đột biến về dịch vụ tư vấn, xây dựng và AI."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "US",
                    RivalNameVi = "Mỹ (Đá phiến) & Làn sóng Xe điện EV Toàn cầu",
                    FrictionType = "Cạnh tranh Thị phần Dầu thô & Rủi ro Đỉnh cầu Hóa thạch",
                    IntensityScore = 68,
                    RivalStrategyVi = "Sản lượng dầu Mỹ kỷ lục kết hợp xe điện Trung Quốc/EU làm trần giá dầu khó vượt ngưỡng cao bền vững.",
                    ImpactSummaryVi = "Tạo động lực sinh tồn ép Ả Rập Xê Út tăng tốc chuyển dịch sang nền kinh tế phi dầu mỏ và dịch vụ công nghệ."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Ngân sách vẫn phụ thuộc ~60% doanh thu dầu mỏ & chi phí siêu dự án lớn",
                    Severity = "Cao",
                    DetailVi = "Giá dầu dưới 80 USD/thùng buộc Riyadh phải giãn tiến độ một số hạng mục NEOM để ưu tiên dự án sinh lời cao."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Phụ thuộc nhân lực kỹ thuật cao nhập khẩu & căng thẳng an ninh Biển Đỏ",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Cần xây dựng năng lực công nghệ nội sinh bền vững song song với thuê chuyên gia toàn cầu."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Siêu trung tâm AI 'Project Transcendence' chạy bằng Điện mặt trời siêu rẻ ($0.015/kWh)",
                    RealizationHorizon = "2027–2035",
                    OffsetPowerScore = 88,
                    OffsetsWeakness = "Ngân sách vẫn phụ thuộc ~60% doanh thu dầu mỏ & chi phí siêu dự án lớn",
                    DetailVi = "Tận dụng quỹ PIF + điện mặt trời rẻ nhất hành tinh để trở thành nhà xuất khẩu năng lực tính toán AI toàn cầu."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Cú hích Expo 2030 + World Cup 2034 & Quỹ đầu tư số/hạ tầng sang ASEAN",
                    RealizationHorizon = "2028–2036",
                    OffsetPowerScore = 85,
                    OffsetsWeakness = "Phụ thuộc nhân lực kỹ thuật cao nhập khẩu & căng thẳng an ninh Biển Đỏ",
                    DetailVi = "Tạo dòng thu dịch vụ du lịch, hàng không, tài chính và lợi tức danh mục đầu tư toàn cầu bền vững hậu-2030."
                }
            }
        ),

        new CountrySeed(
            GeoCode: "GB",
            CountryNameVi: "Vương quốc Anh",
            FlagEmoji: "🇬🇧",
            RegionTag: "Châu Âu · Siêu cường Dịch vụ Tài chính, AI Nghiên cứu & Công nghệ Sinh học",
            LeaderName: "Keir Starmer",
            LeaderRole: "Thủ tướng Vương quốc Anh",
            TermContext: "Nhiệm kỳ 2024–2029 (đa số Nghị viện ổn định): Chiến lược 'Reset' quan hệ thương mại thực dụng với EU, cải cách quy hoạch xây dựng – năng lượng sạch và giữ vị thế top 3 thế giới về AI/FinTech.",
            LeadershipStyleTag: "Kỹ trị ôn hòa · Tái thiết thể chế · Thực dụng dịch vụ & AI",
            PersonalityAndDoctrine: "Keir Starmer mang phong cách luật sư kỹ trị, thận trọng tài khóa nhưng kiên quyết cải cách quy hoạch hạ tầng để khơi thông đầu tư tư nhân, hàn gắn ma sát hậu-Brexit với EU và ưu tiên nhóm ngành dịch vụ xuất khẩu giá trị cao (Tài chính London, AI, Khoa học đời sống, Năng lượng gió biển Bắc).",
            Confidence2026: 65,
            Confidence2036: 73,
            ConfidenceRationaleVi: "Niềm tin hồi phục từ 65 lên 73 nhờ chấm dứt thập kỷ bất ổn chính trị hậu-Brexit, cải thiện tiếp cận thị trường EU, gia nhập CPTPP (kết nối trực tiếp Việt Nam & APAC) và vị thế cường quốc dịch vụ số/AI đứng thứ 2 thế giới sau Mỹ.",
            CatchUp2036PullPct: 12.0,
            MacroOutlookSummaryVi: "Anh không cạnh tranh sản xuất đại trà mà tăng tốc mạnh ở xuất khẩu dịch vụ tài chính xanh, phần mềm AI, công nghệ sinh học và thương mại CPTPP với Việt Nam – Singapore – Nhật Bản.",
            Rivals: new[]
            {
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "DE",
                    RivalNameVi = "Trung tâm Tài chính EU (Frankfurt / Paris / Amsterdam)",
                    FrictionType = "Cạnh tranh Thị phần Tài chính, Thanh toán bù trừ & Vốn Cổ phần",
                    IntensityScore = 56,
                    RivalStrategyVi = "EU nỗ lực kéo giao dịch phái sinh và niêm yết cổ phiếu rời London sang lục địa châu Âu.",
                    ImpactSummaryVi = "London vẫn giữ lợi thế thanh khoản và FinTech vượt trội nhờ tái thiết lập đối thoại quy chuẩn tài chính với EU."
                },
                new StrategicRivalItemDto
                {
                    RivalGeoCode = "US",
                    RivalNameVi = "Hoa Kỳ (New York / Silicon Valley)",
                    FrictionType = "Hút Chảy máu Công ty Công nghệ & Niêm yết Chứng khoán",
                    IntensityScore = 62,
                    RivalStrategyVi = "Thị trường vốn Mỹ định giá cao gấp 1,5–2 lần London khiến nhiều kỳ lân công nghệ Anh chuyển niêm yết sang NASDAQ.",
                    ImpactSummaryVi = "Buộc Anh cải cách quỹ hưu trí (Mansion House) để bơm hàng chục tỷ bảng vào startup AI và hạ tầng trong nước."
                }
            },
            Weaknesses2026: new[]
            {
                new CountryWeaknessItemDto
                {
                    Title = "Ma sát thương mại hàng hóa hậu-Brexit & năng suất khu vực công thấp",
                    Severity = "Cao",
                    DetailVi = "Thủ tục biên giới với EU làm giảm năng lực cạnh tranh của doanh nghiệp sản xuất vừa và nhỏ tại Anh."
                },
                new CountryWeaknessItemDto
                {
                    Title = "Chi phí năng lượng cao & tắc nghẽn phê duyệt dự án hạ tầng/nhà ở",
                    Severity = "Trung bình-Cao",
                    DetailVi = "Kìm hãm tốc độ tăng trưởng GDP thực trong nửa đầu thập kỷ."
                }
            },
            CatchUpDrivers: new[]
            {
                new CatchUpDriverItemDto
                {
                    Title = "Kế hoạch AI Opportunities + Gỡ nút thắt Quy hoạch & Great British Energy",
                    RealizationHorizon = "2027–2034",
                    OffsetPowerScore = 79,
                    OffsetsWeakness = "Chi phí năng lượng cao & tắc nghẽn phê duyệt dự án hạ tầng/nhà ở",
                    DetailVi = "Xây dựng các Vùng Tăng trưởng AI (AI Growth Zones) đi kèm điện gió ngoài khơi Biển Bắc và cải cách cấp phép nhanh."
                },
                new CatchUpDriverItemDto
                {
                    Title = "Tái kết nối thực dụng EU + Khai thác CPTPP (Việt Nam, Singapore, Nhật, Úc)",
                    RealizationHorizon = "2027–2036",
                    OffsetPowerScore = 81,
                    OffsetsWeakness = "Ma sát thương mại hàng hóa hậu-Brexit & năng suất khu vực công thấp",
                    DetailVi = "Mở rộng xuất khẩu dịch vụ tài chính xanh, kiểm toán ESG, giáo dục và dược phẩm sinh học sang châu Á – Thái Bình Dương."
                }
            }
        )
    };

    private static readonly Dictionary<string, CountrySeed> SeedMap =
        CountrySeeds.ToDictionary(x => x.GeoCode, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Ma trận ma sát / đồng minh song phương (có hướng & đối xứng fallback) giữa các cặp nền kinh tế lớn.
    /// </summary>
    private static readonly IReadOnlyList<BilateralRule> BilateralRules = new[]
    {
        new BilateralRule(
            "US", "CN",
            "RIVAL_HIGH_FRICTION", "Đối đầu Chiến lược · Thuế quan & Cấm vận Chip",
            LeaderFrictionImpactPct: -24.0,
            TariffDragPct: -34.0,
            ChinaPlusOneReroutingBonusPct: -18.0,
            StrategicThesisVi: "Va chạm trực diện giữa học thuyết America First (thuế đối ứng & chặn chip AI của Donald Trump, duy trì hậu-2029) và chiến lược tự chủ công nghệ lõi của Tập Cận Bình khiến thương mại & dòng vốn trực tiếp Mỹ↔Trung bị tách rời cấu trúc.",
            KeyFlashpoints: new[]
            {
                "Thuế quan đối ứng 45–60%+ đánh trực diện vào hàng tiêu dùng, EV và linh kiện xuất thẳng từ Trung Quốc",
                "Kiểm soát xuất khẩu GPU AI, thiết bị quang khắc & hạn chế đầu tư công nghệ Mỹ vào Trung Quốc",
                "Cuộc đua tiêu chuẩn AI, chuỗi khoáng sản đất hiếm và rủi ro địa chính trị eo biển Đài Loan"
            },
            VietnamSpilloverVi: "Việt Nam hưởng lợi ròng cực lớn từ dòng vốn & đơn hàng rời Trung Quốc (China+1), nhưng bắt buộc kiểm soát chặt quy tắc xuất xứ (ROO) và cân bằng thương mại với Mỹ để tránh thuế chống lẩn tránh."
        ),
        new BilateralRule(
            "US", "VN",
            "CHINA_PLUS_ONE_BRIDGE", "Đối tác Chiến lược Toàn diện · Trục China+1 & AI/OSAT",
            LeaderFrictionImpactPct: 16.0,
            TariffDragPct: -6.0,
            ChinaPlusOneReroutingBonusPct: 34.0,
            StrategicThesisVi: "Ngoại giao Cây tre & cải cách thể chế của TBT Tô Lâm – TT Phạm Minh Chính kết hợp chiến lược tách rời khỏi Trung Quốc của Washington đưa Việt Nam thành mắt xích trọng yếu về đóng gói bán dẫn OSAT, điện tử và dịch vụ AI/Cloud (chỉ chịu ma sát nhẹ về cân bằng thặng dư thương mại, được hóa giải qua mua LNG/máy bay/công nghệ Mỹ).",
            KeyFlashpoints: new[]
            {
                "Cân bằng thặng dư thương mại >120 tỷ USD thông qua nhập khẩu LNG, hàng không và thiết bị công nghệ Mỹ",
                "Truy xuất xuất xứ nguyên liệu sạch (ROO) không trung chuyển trá hình từ Trung Quốc",
                "Đáp ứng nguồn điện sạch DPPA và nhân lực kỹ sư cho cụm AI Cloud – OSAT Mỹ tại VN"
            },
            VietnamSpilloverVi: "Tuyến tăng tốc hàng đầu thập kỷ 2026–2036: dịch vụ AI/SaaS, đóng gói chip và xuất khẩu hàng công nghệ sạch từ Việt Nam sang Mỹ mở rộng vượt bậc."
        ),
        new BilateralRule(
            "CN", "VN",
            "CHINA_PLUS_ONE_BRIDGE", "Hành lang Linh kiện Trung gian & Đường sắt Liên vận China+1",
            LeaderFrictionImpactPct: 14.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 28.0,
            StrategicThesisVi: "Sự kết nối thực dụng giữa lãnh đạo hai nước (TBT Tô Lâm ↔ Tập Cận Bình) thúc đẩy đường sắt liên vận khổ tiêu chuẩn, kho lạnh thông minh và làn sóng doanh nghiệp sản xuất Trung Quốc mở nhà máy hoàn thiện tại Việt Nam để phục vụ thị trường ASEAN và toàn cầu.",
            KeyFlashpoints: new[]
            {
                "Nâng tỷ lệ nội địa hóa tại Việt Nam để tránh rủi ro Mỹ áp thuế chống lẩn tránh xuất xứ",
                "Kết nối đường sắt khổ 1.435mm Lào Cai – Hà Nội – Hải Phòng & thông quan cửa khẩu thông minh",
                "Cạnh tranh hàng giá rẻ TMĐT xuyên biên giới TQ vào thị trường bán lẻ nội địa VN"
            },
            VietnamSpilloverVi: "Logistics thông minh, KCN miền Bắc và chuỗi cung ứng phụ trợ Việt Nam bứt phá mạnh; yêu cầu doanh nghiệp nội địa nâng cấp tự động hóa để không bị hàng giá rẻ ép biên lợi nhuận."
        ),
        new BilateralRule(
            "TW", "VN",
            "STRATEGIC_ALLY", "Tuyến Taiwan+1 · Bán dẫn OSAT & Máy chủ AI",
            LeaderFrictionImpactPct: 18.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 32.0,
            StrategicThesisVi: "Chiến lược phân tán rủi ro eo biển của chính quyền Lại Thanh Đức và các tập đoàn Đài Loan (Foxconn, Pegatron, ASE) trùng khớp hoàn toàn với cải cách KCN & bán dẫn của Việt Nam, tạo cú hích lớn nhất vào cụm Bắc Ninh – Hải Phòng – Đà Nẵng.",
            KeyFlashpoints: new[]
            {
                "Chuyển dịch dây chuyền máy chủ AI và đóng gói kiểm thử bán dẫn từ đại lục sang Việt Nam",
                "Đào tạo nhanh 50.000 kỹ sư vi mạch và cấp điện ổn định 24/7 cho nhà máy phòng sạch"
            },
            VietnamSpilloverVi: "Đài Loan là đòn bẩy công nghệ trực tiếp giúp Việt Nam bước vào chuỗi giá trị bán dẫn và máy chủ AI toàn cầu giai đoạn 2027–2036."
        ),
        new BilateralRule(
            "SG", "VN",
            "STRATEGIC_ALLY", "Hành lang Vốn Tài chính Số, VSIP Xanh & Điện sạch ASEAN",
            LeaderFrictionImpactPct: 16.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 24.0,
            StrategicThesisVi: "Thủ tướng Lawrence Wong và lãnh đạo Việt Nam nâng cấp quan hệ Đối tác Chiến lược Toàn diện: kết nối thanh toán tức thời ASEAN Nexus, KCN sinh thái VSIP thế hệ mới và xuất khẩu điện gió ngoài khơi từ Việt Nam sang Singapore.",
            KeyFlashpoints: new[]
            {
                "Hành lang truyền tải điện sạch dưới biển Việt Nam ➔ Singapore",
                "Liên thông FinTech, tài trợ chuỗi cung ứng và trung tâm tài chính quốc tế TP.HCM/Đà Nẵng"
            },
            VietnamSpilloverVi: "Singapore đóng vai trò 'cầu vốn chuẩn quốc tế' giúp doanh nghiệp Việt Nam tiếp cận tín dụng xanh và thanh toán B2B toàn cầu với chi phí thấp."
        ),
        new BilateralRule(
            "JP", "VN",
            "STRATEGIC_ALLY", "Liên minh Chuyển đổi số AI/Cloud & Hạ tầng ODA Thế hệ mới",
            LeaderFrictionImpactPct: 15.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 22.0,
            StrategicThesisVi: "Nhật Bản đối mặt già hóa dân số và thiếu hụt kỹ sư DX nghiêm trọng, đẩy mạnh đặt trung tâm phát triển AI/Cloud, nhà máy linh kiện sạch và vốn đầu tư dài hạn vào Việt Nam.",
            KeyFlashpoints: new[]
            {
                "Chuyển dịch từ gia công phần mềm truyền thống sang vận hành Cloud AI & an ninh mạng",
                "Đầu tư hạ tầng đô thị TOD, cảng biển và chuyển dịch năng lượng AZEC"
            },
            VietnamSpilloverVi: "Tạo nguồn cầu xuất khẩu dịch vụ CNTT biên lợi nhuận cao và ổn định suốt 10 năm cho doanh nghiệp công nghệ Việt Nam."
        ),
        new BilateralRule(
            "KR", "VN",
            "STRATEGIC_ALLY", "Cứ điểm Sản xuất Điện tử, R&D & TMĐT Xuyên biên giới",
            LeaderFrictionImpactPct: 14.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 24.0,
            StrategicThesisVi: "Các Chaebol Hàn Quốc thu hẹp sản xuất phổ thông tại Trung Quốc và tiếp tục nâng cấp Việt Nam từ cứ điểm lắp ráp lên trung tâm R&D, thiết bị bán dẫn, chuỗi lạnh và bán lẻ số.",
            KeyFlashpoints: new[]
            {
                "Nâng cấp nhà máy Samsung/LG/Amkor tại VN sang sản phẩm AI & đóng gói bán dẫn",
                "Cân đối tác động thuế tối thiểu toàn cầu 15% bằng quỹ hỗ trợ đầu tư công nghệ cao"
            },
            VietnamSpilloverVi: "Giữ vững nền tảng xuất khẩu điện tử tỷ USD và lan tỏa mạnh sang dịch vụ chuỗi lạnh, bán lẻ và giải trí số."
        ),
        new BilateralRule(
            "DE", "VN",
            "CHINA_PLUS_ONE_BRIDGE", "Đối tác EVFTA · Chuẩn Carbon CBAM & Đa dạng hóa De-risking EU",
            LeaderFrictionImpactPct: 12.0,
            TariffDragPct: -4.0,
            ChinaPlusOneReroutingBonusPct: 20.0,
            StrategicThesisVi: "Chính phủ Friedrich Merz & EC thúc đẩy giảm phụ thuộc Trung Quốc (De-risking) qua mạng lưới EVFTA với Việt Nam; hàng xuất khẩu VN phải vượt rào thuế carbon CBAM nhưng mở ra thị trường lớn cho dịch vụ ESG, kiểm toán xanh và cơ khí chế tạo.",
            KeyFlashpoints: new[]
            {
                "Áp dụng đầy đủ thuế biên giới carbon EU CBAM từ 2026 lên thép, nhôm, xi măng và mở rộng dần sang dệt may/nhựa",
                "Tiêu chuẩn chống phá rừng EUDR cho cà phê, gỗ và cao su Việt Nam"
            },
            VietnamSpilloverVi: "Thúc đẩy nhanh thị trường tư vấn ESG, năng lượng sạch DPPA và chế biến nông sản/công nghiệp đạt chuẩn xanh tại Việt Nam."
        ),
        new BilateralRule(
            "US", "IN",
            "STRATEGIC_ALLY", "Trục Đối trọng Châu Á · Siêu hành lang AI Cloud & Chuỗi cung ứng",
            LeaderFrictionImpactPct: 18.0,
            TariffDragPct: -5.0,
            ChinaPlusOneReroutingBonusPct: 30.0,
            StrategicThesisVi: "Dù Trump gây áp lực buộc Modi hạ thuế nhập khẩu song phương, lợi ích chiến lược đối trọng Trung Quốc giữ cho hợp tác công nghệ iCET, AI Cloud, quốc phòng và sản xuất Apple/bán dẫn Mỹ↔Ấn Độ bứt phá mạnh.",
            KeyFlashpoints: new[]
            {
                "Đàm phán cắt giảm thuế quan song phương Mỹ–Ấn trong giai đoạn 2026–2028",
                "Mở rộng 2.400+ trung tâm R&D AI (GCC) của tập đoàn Mỹ tại Ấn Độ"
            },
            VietnamSpilloverVi: "Ấn Độ cạnh tranh trực diện hút vốn lắp ráp & AI từ Mỹ; Việt Nam cần giữ lợi thế về tốc độ thông quan, cảng nước sâu và chi phí hạ tầng."
        ),
        new BilateralRule(
            "US", "MX",
            "CHINA_PLUS_ONE_BRIDGE", "Hành lang Nearshoring USMCA · Ma sát Ngắn hạn, Tích hợp Dài hạn",
            LeaderFrictionImpactPct: 6.0,
            TariffDragPct: -8.0,
            ChinaPlusOneReroutingBonusPct: 28.0,
            StrategicThesisVi: "Đàm phán rà soát USMCA 2026 giữa Donald Trump và Claudia Sheinbaum tạo sóng gió thuế quan ngắn hạn, nhưng vì lợi ích sống còn của chuỗi cung ứng ô tô – công nghiệp Bắc Mỹ, hai nước sẽ chốt khung nội địa hóa chặt hơn để thay thế hàng Trung Quốc.",
            KeyFlashpoints: new[]
            {
                "Rà soát hiệp định USMCA 2026 & siết quy tắc xuất xứ linh kiện ô tô/điện tử từ Trung Quốc",
                "Nút thắt điện nước tại các cụm nhà máy Nearshoring phía Bắc Mexico"
            },
            VietnamSpilloverVi: "Đơn hàng công nghiệp nặng & ô tô dịch chuyển về Mexico, trong khi đơn hàng điện tử tinh vi và linh kiện châu Á vẫn chọn Việt Nam làm cứ điểm tối ưu."
        ),
        new BilateralRule(
            "DE", "RU",
            "SANCTIONED_FREEZE", "Đóng băng Trừng phạt · Đứt gãy Năng lượng Dài hạn",
            LeaderFrictionImpactPct: -34.0,
            TariffDragPct: -42.0,
            ChinaPlusOneReroutingBonusPct: -12.0,
            StrategicThesisVi: "Đối đầu địa chính trị giữa Vladimir Putin và liên minh EU/Đức (Merz – von der Leyen) khóa chặt các gói trừng phạt tài chính – năng lượng; châu Âu vĩnh viễn thay thế khí đốt Nga bằng LNG Mỹ/Qatar và điện tái tạo.",
            KeyFlashpoints: new[]
            {
                "Xóa bỏ hoàn toàn phụ thuộc khí đốt & dầu mỏ Nga vào châu Âu trước 2028",
                "EU tăng mạnh ngân sách quốc phòng và kiểm soát chặt hàng lưỡng dụng"
            },
            VietnamSpilloverVi: "Dòng vốn công nghiệp Đức/EU đẩy mạnh tìm điểm sản xuất năng lượng ổn định tại châu Á – trong đó Việt Nam và Ấn Độ hưởng lợi rõ rệt."
        ),
        new BilateralRule(
            "US", "RU",
            "SANCTIONED_FREEZE", "Trừng phạt Tài chính & Cấm vận Công nghệ Toàn diện",
            LeaderFrictionImpactPct: -32.0,
            TariffDragPct: -40.0,
            ChinaPlusOneReroutingBonusPct: -10.0,
            StrategicThesisVi: "Mỹ duy trì phong tỏa tài chính SWIFT và kiểm soát xuất khẩu công nghệ cao sang Nga; ngay cả khi đàm phán địa chính trị có hạ nhiệt cục bộ, các rào cản công nghệ chiến lược vẫn tồn tại xuyên suốt thập kỷ.",
            KeyFlashpoints: new[]
            {
                "Trừng phạt thứ cấp ngân hàng quốc tế và đội tàu dầu Nga",
                "Mỹ chiếm lĩnh thị phần xuất khẩu LNG sang châu Âu thay thế Nga"
            },
            VietnamSpilloverVi: "Doanh nghiệp xuất nhập khẩu và ngân hàng Việt Nam phải tuân thủ chặt chuẩn kiểm tra trừng phạt quốc tế khi giao dịch đa thị trường."
        ),
        new BilateralRule(
            "RU", "CN",
            "STRATEGIC_ALLY", "Trục Năng lượng Chiết khấu & Thanh toán Nội tệ Hướng Đông",
            LeaderFrictionImpactPct: 16.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 18.0,
            StrategicThesisVi: "Vladimir Putin và Tập Cận Bình củng cố hành lang năng lượng – ngũ cốc – hàng công nghiệp thanh toán bằng NDT/Rúp nhằm vô hiệu hóa trừng phạt phương Tây.",
            KeyFlashpoints: new[]
            {
                "Đàm phán giá khí đường ống Power of Siberia 2 và rủi ro trừng phạt thứ cấp lên ngân hàng TQ",
                "Hàng công nghiệp và ô tô Trung Quốc thay thế hoàn toàn thương hiệu phương Tây tại Nga"
            },
            VietnamSpilloverVi: "Nguồn năng lượng chiết khấu giúp Trung Quốc duy trì giá thành sản xuất công nghiệp thấp, tăng áp lực cạnh tranh giá lên hàng chế tạo khu vực."
        ),
        new BilateralRule(
            "RU", "IN",
            "STRATEGIC_ALLY", "Đối tác Năng lượng Giá rẻ & Quốc phòng Truyền thống",
            LeaderFrictionImpactPct: 12.0,
            TariffDragPct: -3.0,
            ChinaPlusOneReroutingBonusPct: 14.0,
            StrategicThesisVi: "Narendra Modi giữ ngoại giao đa phương độc lập, tiếp tục mua dầu thô chiết khấu và phân bón Nga để kiềm chế lạm phát nội địa Ấn Độ mà vẫn duy trì hợp tác công nghệ cao với Mỹ.",
            KeyFlashpoints: new[]
            {
                "Cơ chế thanh toán Rupee/Dirham tránh trừng phạt thứ cấp phương Tây",
                "Đảm bảo nguồn dầu giá rẻ làm bệ đỡ tăng trưởng GDP 7% của Ấn Độ"
            },
            VietnamSpilloverVi: "Ấn Độ giữ được chi phí năng lượng thấp hơn mặt bằng châu Á, nâng sức cạnh tranh công nghiệp so với các nước nhập khẩu năng lượng thuần."
        ),
        new BilateralRule(
            "VN", "IN",
            "STRATEGIC_COMPETITOR", "Cạnh tranh Hút FDI China+1 · Bổ trợ Chuỗi Giá trị",
            LeaderFrictionImpactPct: 6.0,
            TariffDragPct: -2.0,
            ChinaPlusOneReroutingBonusPct: 12.0,
            StrategicThesisVi: "Cả TBT Tô Lâm – TT Phạm Minh Chính và Thủ tướng Narendra Modi đều đẩy mạnh cải cách để giành lấy làn sóng chuỗi cung ứng rời Trung Quốc: Việt Nam thắng về tốc độ xuất khẩu, độ mở FTA và chuỗi điện tử Đông Á; Ấn Độ thắng về quy mô dân số 1,45 tỷ, trợ cấp PLI và cụm dịch vụ AI toàn cầu.",
            KeyFlashpoints: new[]
            {
                "Cuộc đua thu hút nhà máy Apple, bán dẫn OSAT và cụm Data Center của Big Tech Mỹ",
                "Cạnh tranh xuất khẩu dệt may, dược phẩm và dịch vụ phần mềm AI sang Mỹ – EU"
            },
            VietnamSpilloverVi: "Áp lực cạnh tranh từ Ấn Độ là cú hích buộc Việt Nam phải đi nhanh hơn về điện sạch DPPA, cắt giảm thủ tục và tiến vào khâu thiết kế – đóng gói bán dẫn."
        ),
        new BilateralRule(
            "VN", "ID",
            "STRATEGIC_COMPETITOR", "Song mã Tăng trưởng ASEAN · Điện tử VN vs Tài nguyên Pin ID",
            LeaderFrictionImpactPct: 8.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 14.0,
            StrategicThesisVi: "Việt Nam (Tô Lâm – Phạm Minh Chính) và Indonesia (Prabowo Subianto) là hai cực hút FDI mạnh nhất Đông Nam Á nhưng phân vai rõ: Việt Nam dẫn đầu xuất khẩu công nghệ – điện tử – dịch vụ số, còn Indonesia nắm độc quyền niken – chuỗi pin EV và thị trường tiêu dùng 280 triệu dân.",
            KeyFlashpoints: new[]
            {
                "Cạnh tranh hút dòng vốn FDI sản xuất xanh và Data Center AI khu vực ASEAN",
                "Hợp tác chuỗi cung ứng pin xe điện (nguyên liệu Indonesia ↔ lắp ráp/điện tử Việt Nam)"
            },
            VietnamSpilloverVi: "Việt Nam cần duy trì ưu thế tốc độ cải cách thể chế và độ sạch của lưới điện để vượt Indonesia trong phân khúc FDI công nghệ cao chuẩn ESG."
        ),
        new BilateralRule(
            "US", "DE",
            "MANAGED_DECOUPLING", "Đồng minh Đại Tây Dương · Ma sát Thuế quan Ô tô & Trợ cấp Xanh",
            LeaderFrictionImpactPct: -4.0,
            TariffDragPct: -10.0,
            ChinaPlusOneReroutingBonusPct: 8.0,
            StrategicThesisVi: "Donald Trump gây sức ép thuế quan lên ô tô Đức và yêu cầu châu Âu tăng chi quốc phòng, trong khi Friedrich Merz – Ursula von der Leyen phản ứng bằng gói tự chủ hạ tầng – quốc phòng EU; thương mại hàng hóa chậm lại nhưng dòng vốn đầu tư & dịch vụ số vẫn gắn kết.",
            KeyFlashpoints: new[]
            {
                "Thuế quan Mỹ vào ô tô/thép EU và quy định của EU siết Big Tech Mỹ",
                "Châu Âu tăng mạnh mua LNG và vũ khí Mỹ để cân bằng thương mại"
            },
            VietnamSpilloverVi: "Các tập đoàn công nghiệp Đức đẩy mạnh dịch chuyển công suất xuất khẩu sang Việt Nam (hưởng lợi EVFTA) để né chi phí năng lượng cao tại châu Âu."
        ),
        new BilateralRule(
            "US", "TW",
            "STRATEGIC_ALLY", "Liên minh Bán dẫn Tiên tiến · Co-location Arizona & Đài Loan",
            LeaderFrictionImpactPct: 16.0,
            TariffDragPct: -4.0,
            ChinaPlusOneReroutingBonusPct: 24.0,
            StrategicThesisVi: "Chính quyền Mỹ thúc đẩy TSMC mở rộng nhà máy tiến trình 2nm ngay tại Arizona song song với chuỗi máy chủ AI Đài Loan cung ứng độc quyền cho các siêu trung tâm dữ liệu Mỹ.",
            KeyFlashpoints: new[]
            {
                "Áp lực từ Washington yêu cầu sản xuất tỷ trọng lớn chip AI ngay trên đất Mỹ",
                "Rủi ro an ninh eo biển thúc đẩy chiến lược Taiwan+1 sang Mỹ, Nhật và Việt Nam"
            },
            VietnamSpilloverVi: "Các nhà cung cấp cấp 1 của Đài Loan đặt thêm cụm lắp ráp máy chủ AI và đóng gói OSAT tại Việt Nam để phục vụ trực tiếp đơn hàng Mỹ."
        ),
        new BilateralRule(
            "CN", "TW",
            "RIVAL_HIGH_FRICTION", "Căng thẳng Eo biển · Tách rời Chuỗi Phần cứng Công nghệ cao",
            LeaderFrictionImpactPct: -22.0,
            TariffDragPct: -18.0,
            ChinaPlusOneReroutingBonusPct: -14.0,
            StrategicThesisVi: "Ma sát chính trị giữa Bắc Kinh và chính quyền Lại Thanh Đức khiến các tập đoàn công nghệ Đài Loan liên tục giảm tỷ trọng sản xuất đặt tại Trung Quốc đại lục để né rủi ro cấm vận kép.",
            KeyFlashpoints: new[]
            {
                "Chuyển dịch dây chuyền lắp ráp Apple/Nvidia của hãng Đài Loan rời đại lục",
                "Kiểm soát xuất khẩu công nghệ lõi và nhân lực kỹ sư bán dẫn qua eo biển"
            },
            VietnamSpilloverVi: "Là nguồn cung dòng vốn FDI điện tử & bán dẫn lớn nhất đổ vào miền Bắc Việt Nam trong giai đoạn 2026–2034."
        ),
        new BilateralRule(
            "US", "JP",
            "STRATEGIC_ALLY", "Liên minh Công nghệ & An ninh Thái Bình Dương",
            LeaderFrictionImpactPct: 14.0,
            TariffDragPct: -4.0,
            ChinaPlusOneReroutingBonusPct: 18.0,
            StrategicThesisVi: "Mỹ và Nhật Bản phối hợp chặt trong chuỗi vật liệu bán dẫn, đóng tàu, năng lượng hạt nhân SMR và đầu tư trực tiếp của các tập đoàn Nhật vào thị trường Mỹ.",
            KeyFlashpoints: new[]
            {
                "Đàm phán thuế ô tô/thép nhẹ nhưng gắn kết sâu về chip AI và quốc phòng",
                "Nhật Bản tiếp tục là nhà đầu tư FDI trực tiếp số 1 tại Hoa Kỳ"
            },
            VietnamSpilloverVi: "Trục Mỹ–Nhật thúc đẩy chuẩn chuỗi cung ứng xanh và tin cậy tại Việt Nam và ASEAN."
        ),
        new BilateralRule(
            "US", "KR",
            "STRATEGIC_ALLY", "Liên minh Bộ nhớ AI HBM, Pin EV & Công nghiệp Đóng tàu",
            LeaderFrictionImpactPct: 12.0,
            TariffDragPct: -5.0,
            ChinaPlusOneReroutingBonusPct: 20.0,
            StrategicThesisVi: "Hàn Quốc là nhà cung cấp chip nhớ HBM không thể thay thế cho cuộc đua AI của Mỹ; các tập đoàn Samsung, SK, Hyundai đầu tư hàng chục tỷ USD nhà máy trực tiếp tại Mỹ để vô hiệu hóa rủi ro thuế quan.",
            KeyFlashpoints: new[]
            {
                "Cân chỉnh ưu đãi CHIPS Act/IRA dưới chính quyền Mỹ mới",
                "Hợp tác đóng tàu, năng lượng hạt nhân và chuỗi cung ứng chip nhớ AI"
            },
            VietnamSpilloverVi: "Việt Nam giữ vai trò mắt xích sản xuất linh kiện & đóng gói trung gian quan trọng nối Hàn Quốc với thị trường Mỹ."
        ),
        new BilateralRule(
            "CN", "DE",
            "MANAGED_DECOUPLING", "Giảm rủi ro (De-risking) · Cạnh tranh Xe điện & Máy móc",
            LeaderFrictionImpactPct: -12.0,
            TariffDragPct: -16.0,
            ChinaPlusOneReroutingBonusPct: -6.0,
            StrategicThesisVi: "Đức và EU chuyển từ phụ thuộc xuất khẩu vào Trung Quốc sang bảo vệ công nghiệp nội khối bằng thuế chống trợ cấp xe điện và giảm rủi ro chuỗi cung ứng nguyên liệu chiến lược.",
            KeyFlashpoints: new[]
            {
                "Thuế chống trợ cấp EU lên xe điện sản xuất tại Trung Quốc",
                "Hãng xe Đức mất thị phần tại Trung Quốc và chuyển dịch vốn sang ASEAN/Ấn Độ/Mỹ"
            },
            VietnamSpilloverVi: "Kích thích cả hãng châu Âu lẫn hãng Trung Quốc mở rộng cụm sản xuất xuất khẩu tại Việt Nam."
        ),
        new BilateralRule(
            "CN", "IN",
            "STRATEGIC_COMPETITOR", "Cạnh tranh Siêu công xưởng Châu Á · Giảm lệ thuộc Chuỗi cung ứng",
            LeaderFrictionImpactPct: -14.0,
            TariffDragPct: -12.0,
            ChinaPlusOneReroutingBonusPct: -8.0,
            StrategicThesisVi: "Ấn Độ kiểm soát chặt đầu tư công nghệ nhạy cảm từ Trung Quốc và dùng gói PLI thay thế hàng thành phẩm TQ, dù ngắn hạn vẫn nhập khẩu máy móc và linh kiện công nghiệp.",
            KeyFlashpoints: new[]
            {
                "Cạnh tranh giành đơn hàng điện tử toàn cầu rời khỏi Trung Quốc",
                "Thâm hụt thương mại lớn của Ấn Độ với Trung Quốc ở khâu máy móc – hóa chất"
            },
            VietnamSpilloverVi: "Việt Nam đứng ở vị trí trung hòa giữa hai siêu thị trường, tận dụng được cả chuỗi linh kiện TQ lẫn làn sóng FDI công nghệ phương Tây."
        ),
        new BilateralRule(
            "SG", "ID",
            "STRATEGIC_ALLY", "Trục Vốn & Hạ tầng Số Batam – Singapore – Jakarta",
            LeaderFrictionImpactPct: 14.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 18.0,
            StrategicThesisVi: "Lawrence Wong và Prabowo Subianto đẩy mạnh kết nối hành lang điện sạch, cụm Data Center Batam và dòng vốn FinTech – TMĐT từ Singapore vào thị trường 280 triệu dân Indonesia.",
            KeyFlashpoints: new[]
            {
                "Xuất khẩu điện mặt trời Indonesia sang Singapore và cụm Data Center xanh Batam",
                "Thanh toán QR xuyên biên giới và tài trợ chuỗi cung ứng niken xanh"
            },
            VietnamSpilloverVi: "Tạo chuẩn mực liên kết năng lượng xanh – tài chính số nội khối ASEAN mà Việt Nam đang tham gia sâu."
        ),
        new BilateralRule(
            "SA", "US",
            "STRATEGIC_ALLY", "Liên minh Mới: Dầu mỏ ➔ Hạ tầng AI, Quốc phòng & Vốn PIF",
            LeaderFrictionImpactPct: 14.0,
            TariffDragPct: 0.0,
            ChinaPlusOneReroutingBonusPct: 16.0,
            StrategicThesisVi: "Mối quan hệ cá nhân mật thiết giữa Donald Trump và Thái tử MBS mở khóa dòng chip AI tiên tiến của Mỹ chảy vào siêu trung tâm dữ liệu Ả Rập Xê Út đổi lấy cam kết đầu tư hàng trăm tỷ USD của PIF vào kinh tế Mỹ.",
            KeyFlashpoints: new[]
            {
                "Cấp phép xuất khẩu hàng trăm nghìn GPU AI Mỹ sang cụm điện toán năng lượng rẻ tại Riyadh",
                "Cân bằng giá dầu giữa mục tiêu sản lượng Mỹ và ngân sách Vision 2030"
            },
            VietnamSpilloverVi: "Quỹ chủ quyền Trung Đông mở rộng đa dạng hóa danh mục sang hạ tầng xanh, cảng biển và trung tâm dữ liệu Đông Nam Á."
        ),
        new BilateralRule(
            "GB", "US",
            "STRATEGIC_ALLY", "Trục Tài chính – AI Anh – Mỹ & Dịch vụ Số",
            LeaderFrictionImpactPct: 10.0,
            TariffDragPct: -3.0,
            ChinaPlusOneReroutingBonusPct: 12.0,
            StrategicThesisVi: "Keir Starmer giữ quan hệ thực dụng với Washington, tránh được cú sốc thuế quan lớn nhờ cơ cấu thương mại cân bằng và tập trung vào dịch vụ tài chính, AI, dược phẩm và quốc phòng.",
            KeyFlashpoints: new[]
            {
                "Hợp tác quản trị AI, an ninh mạng và công nghệ sinh học London – Mỹ",
                "Cạnh tranh thu hút niêm yết doanh nghiệp công nghệ giữa London và New York"
            },
            VietnamSpilloverVi: "Tạo hành lang dịch vụ tài chính xanh và công nghệ cao kết nối Anh – Mỹ – CPTPP tới Việt Nam."
        )
    };

    /// <summary>
    /// Chuẩn hóa mã địa bàn (tỉnh/bang/khu vực) về mã quốc gia ISO-2 thuộc 14 nền kinh tế lớn (hoặc mã ISO-2 gốc).
    /// </summary>
    public static string NormalizeToMajorCountry(string? rawGeoCode)
    {
        if (string.IsNullOrWhiteSpace(rawGeoCode)) return "VN";
        var upper = rawGeoCode.Trim().ToUpperInvariant();
        if (upper == "EU" || upper == "REG-EU" || upper is "FR" or "NL" or "IT" or "ES" or "PL" or "SE" or "BE" or "AT")
            return "DE";
        if (upper == "AE" || upper == "QA" || upper == "REG-ME")
            return "SA";
        if (upper == "UK")
            return "GB";
        if (upper == "WORLD" || upper.StartsWith("REG-", StringComparison.Ordinal))
            return upper;

        var dash = upper.IndexOf('-');
        var iso = dash > 0 ? upper[..dash] : upper;
        if (iso == "EU") return "DE";
        if (iso == "UK") return "GB";
        return iso;
    }

    /// <summary>
    /// Lấy toàn bộ báo cáo Địa chính trị, Lãnh đạo, Đối thủ &amp; Niềm tin Tương lai cho 14 nền kinh tế tại một năm cụ thể.
    /// </summary>
    public GeopoliticalOverviewResponseDto GetOverview(int year = 2036)
    {
        int clampedYear = Math.Clamp(year, 2026, 2036);
        var countries = CountrySeeds.Select(s => BuildCountryDto(s, clampedYear)).ToList();

        var featuredPairs = new[]
        {
            ("US", "CN"),
            ("VN", "IN"),
            ("VN", "ID"),
            ("DE", "RU"),
            ("US", "VN"),
            ("CN", "TW")
        };

        var matchups = featuredPairs
            .Select(p => BuildBilateralDto(p.Item1, p.Item2, clampedYear))
            .ToList();

        var (regimeTitle, regimeThesis, post2029Note) = ResolveGlobalRegime(clampedYear);

        return new GeopoliticalOverviewResponseDto
        {
            Year = clampedYear,
            GlobalMacroRegimeTitleVi = regimeTitle,
            GlobalMacroRegimeThesisVi = regimeThesis,
            Post2029CycleNoteVi = post2029Note,
            ModelFormulaVi = FormulaSummaryLabel,
            Countries = countries,
            TopRivalMatchups = matchups
        };
    }

    /// <summary>
    /// So sánh đối đầu trực diện 2 nền kinh tế lớn theo năm (2026..2036).
    /// </summary>
    public GeopoliticalComparisonDto CompareCountries(string? codeA, string? codeB, int year = 2036)
    {
        int clampedYear = Math.Clamp(year, 2026, 2036);
        var normA = NormalizeToMajorCountry(codeA);
        var normB = NormalizeToMajorCountry(codeB);

        if (!SeedMap.ContainsKey(normA)) normA = "US";
        if (!SeedMap.ContainsKey(normB)) normB = normA == "CN" ? "US" : "CN";
        if (normA.Equals(normB, StringComparison.OrdinalIgnoreCase))
        {
            normB = normA == "VN" ? "IN" : normA == "US" ? "CN" : "US";
        }

        var profileA = BuildCountryDto(SeedMap[normA], clampedYear);
        var profileB = BuildCountryDto(SeedMap[normB], clampedYear);
        var bilateral = BuildBilateralDto(normA, normB, clampedYear);

        var rule = FindBilateralRule(normA, normB);
        var leaderClash =
            $"{profileA.CountryNameVi} ({profileA.LeaderName} — {profileA.LeadershipStyleTag}) đối diện {profileB.CountryNameVi} ({profileB.LeaderName} — {profileB.LeadershipStyleTag}): {bilateral.StrategicThesisVi}";

        int gap2026 = profileA.FutureConfidenceIndex2026 - profileB.FutureConfidenceIndex2026;
        int gapAtYear = profileA.FutureConfidenceIndexAtYear - profileB.FutureConfidenceIndexAtYear;
        int gap2036 = profileA.FutureConfidenceIndex2036 - profileB.FutureConfidenceIndex2036;

        string winnerVerdict;
        if (profileA.ConfidenceDelta2026To2036 > profileB.ConfidenceDelta2026To2036 + 2)
        {
            winnerVerdict = $"{profileA.CountryNameVi} cải thiện đà niềm tin mạnh hơn ({profileA.FutureConfidenceIndex2026}➔{profileA.FutureConfidenceIndex2036}, {(profileA.ConfidenceDelta2026To2036 >= 0 ? "+" : "")}{profileA.ConfidenceDelta2026To2036}) so với {profileB.CountryNameVi} ({profileB.FutureConfidenceIndex2026}➔{profileB.FutureConfidenceIndex2036}, {(profileB.ConfidenceDelta2026To2036 >= 0 ? "+" : "")}{profileB.ConfidenceDelta2026To2036}) nhờ cơ chế bù đắp điểm yếu phát huy hiệu quả rõ nét trong giai đoạn 2027–2036.";
        }
        else if (profileB.ConfidenceDelta2026To2036 > profileA.ConfidenceDelta2026To2036 + 2)
        {
            winnerVerdict = $"{profileB.CountryNameVi} bứt tốc đà niềm tin mạnh hơn ({profileB.FutureConfidenceIndex2026}➔{profileB.FutureConfidenceIndex2036}, {(profileB.ConfidenceDelta2026To2036 >= 0 ? "+" : "")}{profileB.ConfidenceDelta2026To2036}) so với {profileA.CountryNameVi} ({profileA.FutureConfidenceIndex2026}➔{profileA.FutureConfidenceIndex2036}, {(profileA.ConfidenceDelta2026To2036 >= 0 ? "+" : "")}{profileA.ConfidenceDelta2026To2036}), thu hút tỷ trọng vốn dài hạn tăng nhanh hơn vào {clampedYear}.";
        }
        else
        {
            winnerVerdict = $"Hai nền kinh tế duy trì thế cân bằng động vào năm {clampedYear}: {profileA.CountryNameVi} ({profileA.FutureConfidenceIndexAtYear}/100) vs {profileB.CountryNameVi} ({profileB.FutureConfidenceIndexAtYear}/100), phân hóa theo từng phân khúc công nghệ và chuỗi cung ứng riêng.";
        }

        var corridors = BuildShiftCorridorsSummary(profileA, profileB, bilateral);
        var vnSpillover = rule?.VietnamSpilloverVi
            ?? $"Diễn biến cạnh tranh giữa {profileA.CountryNameVi} và {profileB.CountryNameVi} tạo dư địa cho Việt Nam khai thác vị thế trung lập chuỗi cung ứng (Ngoại giao Cây tre) để hút thêm vốn FDI công nghệ và dịch vụ số.";

        return new GeopoliticalComparisonDto
        {
            Year = clampedYear,
            CountryA = profileA,
            CountryB = profileB,
            BilateralRelation = bilateral,
            LeaderClashAnalysisVi = leaderClash,
            ConfidenceGap2026 = gap2026,
            ConfidenceGapAtYear = gapAtYear,
            ConfidenceGap2036 = gap2036,
            WinnerBy2036VerdictVi = winnerVerdict,
            SupplyChainShiftCorridorsVi = corridors,
            VietnamSpilloverVi = vnSpillover
        };
    }

    /// <summary>
    /// Tính toán phân rã đa nhân tố cho một cạnh dòng chảy (SectorFlowEdge) ở năm dự báo 2027..2036.
    /// Không còn dùng hệ số nhân cứng; mọi % biến động đều truy xuất trực tiếp từ Lãnh đạo, Thuế quan,
    /// China+1, Bù đắp điểm yếu quốc gia đích, Niềm tin 2026➔2036 và Sóng ngành.
    /// </summary>
    public (double TotalChangePct, string ShiftStatus, string ShiftStatusLabelVi, string GeopoliticalThesis, FlowProjectionBreakdownDto Breakdown)
        EvaluateCorridorProjection(
            SectorFlowEdge edge,
            int targetYear,
            double rawSectorWave2036Pct,
            string sectorWaveReasonVi,
            bool isEmergingCorridor = false)
    {
        double rawProgress = Math.Clamp((targetYear - 2026) / 10.0, 0.0, 1.0);
        double progress = Math.Pow(rawProgress, 1.05);
        // Thuế quan & ma sát lãnh đạo tác động nhanh hơn ở chu kỳ 2027–2029, sau đó duy trì độ bám cấu trúc
        double tariffProgress = rawProgress <= 0
            ? 0.0
            : Math.Clamp(Math.Min(1.0, rawProgress * 1.42) * (targetYear >= 2030 ? 0.96 : 1.0), 0.0, 1.0);
        // Cơ chế bù đắp điểm yếu (điện hạt nhân SMR, lưới điện, cảng biển, fab) tăng tốc rõ từ 2029–2036
        double catchUpProgress = Math.Pow(rawProgress, 1.18);

        var srcCode = NormalizeToMajorCountry(edge.SourceGeoCode);
        var tgtCode = NormalizeToMajorCountry(edge.TargetGeoCode);
        var sector = (edge.SectorCode ?? string.Empty).Trim().ToUpperInvariant();
        var sub = (edge.SubIndustryCode ?? string.Empty).Trim().ToUpperInvariant();

        SeedMap.TryGetValue(srcCode, out var srcSeed);
        SeedMap.TryGetValue(tgtCode, out var tgtSeed);

        bool isDomestic = srcCode.Equals(tgtCode, StringComparison.OrdinalIgnoreCase);

        // 1. Ma sát lãnh đạo & Thuế quan + 2. Dịch chuyển China+1
        double leaderAndTariff2036;
        double rerouting2036;
        string relStatus;
        string relLabelVi;
        string bilateralSnippet;

        if (isDomestic)
        {
            relStatus = "DOMESTIC_REFORM";
            relLabelVi = "Nội địa · Cải cách Thể chế & Hạ tầng";
            leaderAndTariff2036 = srcSeed != null ? Math.Round(srcSeed.CatchUp2036PullPct * 0.45, 1) : 6.0;
            rerouting2036 = srcCode == "VN" ? 16.0 : srcCode == "IN" ? 14.0 : 4.0;
            bilateralSnippet = srcSeed != null
                ? $"Hành lang nội địa {srcSeed.CountryNameVi} hưởng lực đẩy cải cách dưới thời {srcSeed.LeaderName}"
                : "Hành lang nội địa gắn với đầu tư công và nâng cấp hạ tầng vùng";
        }
        else
        {
            var rule = FindBilateralRule(srcCode, tgtCode);
            if (rule != null)
            {
                relStatus = rule.RelationshipStatus;
                relLabelVi = rule.RelationshipLabelVi;

                double tariffSensitivity = sector switch
                {
                    "SCIENCE" => 1.28,
                    "INDUSTRY" => 1.20,
                    "ENERGY" when rule.RelationshipStatus == "SANCTIONED_FREEZE" => 1.35,
                    "SERVICES" => 0.72,
                    "HEALTHCARE" => 0.65,
                    _ => 1.0
                };
                if (sub is "SEMICONDUCTOR" or "AI_AUTOMATION" && rule.RelationshipStatus == "RIVAL_HIGH_FRICTION")
                {
                    tariffSensitivity = 1.40;
                }

                // Tách rõ ma sát lãnh đạo + thuế quan
                double rawFriction = rule.LeaderFrictionImpactPct + rule.TariffDragPct * tariffSensitivity;
                leaderAndTariff2036 = Math.Round(rawFriction, 1);
                rerouting2036 = Math.Round(rule.ChinaPlusOneReroutingBonusPct, 1);
                bilateralSnippet = rule.StrategicThesisVi;
            }
            else
            {
                // Quy tắc khu vực/mặc định cho các cặp ngoài ma trận 26 cặp trọng yếu (VD: AU->CN, US->MY, KR->TH, AE->ID)
                var (defStatus, defLabel, defFric, defReroute, defNote) = InferRegionalBilateralFallback(srcCode, tgtCode, srcSeed, tgtSeed);
                relStatus = defStatus;
                relLabelVi = defLabel;
                leaderAndTariff2036 = defFric;
                rerouting2036 = defReroute;
                bilateralSnippet = defNote;
            }
        }

        double leaderAndTariffAtYear = Math.Round(
            leaderAndTariff2036 < 0
                ? leaderAndTariff2036 * tariffProgress
                : leaderAndTariff2036 * progress,
            1);

        double reroutingAtYear = Math.Round(rerouting2036 * progress, 1);

        // 3. Mức bù đắp điểm yếu cấu trúc của nền kinh tế đích (2027–2036)
        double targetCatchUp2036 = tgtSeed != null
            ? tgtSeed.CatchUp2036PullPct
            : (tgtCode is "MY" or "TH" or "PH" ? 16.0 : 8.0);
        double catchUpAtYear = Math.Round(targetCatchUp2036 * catchUpProgress, 1);

        // 4. Tác động từ biến động Chỉ số Niềm tin Tương lai (2026 ➔ 2036)
        double srcConfDelta = srcSeed != null ? (srcSeed.Confidence2036 - srcSeed.Confidence2026) : 3.0;
        double tgtConfDelta = tgtSeed != null ? (tgtSeed.Confidence2036 - tgtSeed.Confidence2026) : 4.0;
        double confImpact2036 = (0.68 * tgtConfDelta + 0.32 * srcConfDelta) * 1.45;
        double confidenceAtYear = Math.Round(confImpact2036 * progress, 1);

        // 5. Sóng cấu trúc ngành (AI/Bán dẫn/Cloud/Chuỗi lạnh vs Hóa thạch/BPO thủ công)
        // Trên các cặp đối đầu thuế quan cao hoặc đóng băng cấm vận, sóng ngành dương bị giảm biên độ do rào cản chính trị
        double sectorDampener = relStatus switch
        {
            "SANCTIONED_FREEZE" => rawSectorWave2036Pct > 0 ? 0.25 : 1.20,
            "RIVAL_HIGH_FRICTION" => rawSectorWave2036Pct > 0 ? 0.35 : 1.15,
            _ => 1.0
        };
        double sectorWaveAtYear = Math.Round(rawSectorWave2036Pct * sectorDampener * progress, 1);

        double totalChangePct = Math.Round(
            Math.Clamp(
                leaderAndTariffAtYear + reroutingAtYear + catchUpAtYear + confidenceAtYear + sectorWaveAtYear,
                -78.0,
                295.0),
            1);

        string status;
        string statusLabelVi;
        if (isEmergingCorridor && totalChangePct > 0)
        {
            status = "EMERGING_2036";
            statusLabelVi = "Tuyến mới 2031–2036";
        }
        else if (totalChangePct <= -12.0)
        {
            status = "DECLINING";
            statusLabelVi = relStatus is "RIVAL_HIGH_FRICTION" or "SANCTIONED_FREEZE"
                ? "Thu hẹp do Thuế quan / Cấm vận"
                : "Thu hẹp / Thay thế";
        }
        else if (totalChangePct >= 55.0)
        {
            status = "SURGING";
            statusLabelVi = "Bứt phá mạnh";
        }
        else
        {
            status = "STABLE";
            statusLabelVi = "Ổn định / Tái cân bằng";
        }

        string srcLeader = srcSeed?.LeaderName ?? $"Điều hành {srcCode}";
        string tgtLeader = tgtSeed?.LeaderName ?? $"Điều hành {tgtCode}";
        string tgtCatchUpNote = tgtSeed?.CatchUpDrivers.FirstOrDefault()?.Title ?? "nâng cấp hạ tầng số & năng lượng sạch";
        string confSummary = tgtSeed != null
            ? $"Niềm tin {tgtSeed.CountryNameVi} {tgtSeed.Confidence2026}➔{tgtSeed.Confidence2036}/100"
            : "Niềm tin khu vực cải thiện";

        string thesis = isDomestic
            ? $"{srcLeader} thúc đẩy cải cách thể chế & {tgtCatchUpNote}. {confSummary}; {sectorWaveReasonVi}."
            : $"{srcLeader} ↔ {tgtLeader} ({relLabelVi}): {TrimSentence(bilateralSnippet, 195)} Điểm bù đắp đích: {tgtCatchUpNote}. {confSummary}.";

        string formulaSummary =
            $"Lãnh đạo & Thuế {FmtSigned(leaderAndTariffAtYear)}% · China+1 {FmtSigned(reroutingAtYear)}% · Bù đắp đích {FmtSigned(catchUpAtYear)}% · Niềm tin {FmtSigned(confidenceAtYear)}% · Sóng ngành {FmtSigned(sectorWaveAtYear)}% = {FmtSigned(totalChangePct)}%";

        var breakdown = new FlowProjectionBreakdownDto
        {
            SourceCountryCode = srcCode,
            TargetCountryCode = tgtCode,
            SourceLeaderName = srcLeader,
            TargetLeaderName = tgtLeader,
            RelationshipStatus = relStatus,
            RelationshipLabelVi = relLabelVi,
            LeaderAndTariffPct = leaderAndTariffAtYear,
            ReroutingBonusPct = reroutingAtYear,
            CatchUpRealizationPct = catchUpAtYear,
            FutureConfidencePct = confidenceAtYear,
            SectorWavePct = sectorWaveAtYear,
            TotalChangePct = totalChangePct,
            FormulaSummaryVi = formulaSummary
        };

        return (totalChangePct, status, statusLabelVi, thesis, breakdown);
    }

    private static CountryGeopoliticalProfileDto BuildCountryDto(CountrySeed s, int year)
    {
        double rawProgress = Math.Clamp((year - 2026) / 10.0, 0.0, 1.0);
        int confAtYear = (int)Math.Round(s.Confidence2026 + (s.Confidence2036 - s.Confidence2026) * rawProgress);
        double catchUpRealized = Math.Round(Math.Pow(rawProgress, 1.15) * 100.0, 1);
        int confDelta = s.Confidence2036 - s.Confidence2026;
        double netMomentum = Math.Round(s.CatchUp2036PullPct + confDelta * 1.2, 1);

        return new CountryGeopoliticalProfileDto
        {
            GeoCode = s.GeoCode,
            CountryNameVi = s.CountryNameVi,
            FlagEmoji = s.FlagEmoji,
            RegionTag = s.RegionTag,
            LeaderName = s.LeaderName,
            LeaderRole = s.LeaderRole,
            TermContext = s.TermContext,
            LeadershipStyleTag = s.LeadershipStyleTag,
            PersonalityAndDoctrine = s.PersonalityAndDoctrine,
            RivalsAndStrategicFriction = s.Rivals.ToList(),
            Current2026Weaknesses = s.Weaknesses2026.ToList(),
            CatchUpDrivers2027To2036 = s.CatchUpDrivers.ToList(),
            FutureConfidenceIndex2026 = s.Confidence2026,
            FutureConfidenceIndexAtYear = confAtYear,
            FutureConfidenceIndex2036 = s.Confidence2036,
            ConfidenceDelta2026To2036 = confDelta,
            ConfidenceRationaleVi = s.ConfidenceRationaleVi,
            CatchUpRealizationPctAtYear = catchUpRealized,
            NetStructuralMomentumPct = netMomentum,
            MacroOutlookSummaryVi = s.MacroOutlookSummaryVi
        };
    }

    private static BilateralFrictionDto BuildBilateralDto(string codeA, string codeB, int year)
    {
        double rawProgress = Math.Clamp((year - 2026) / 10.0, 0.0, 1.0);
        double progress = Math.Pow(rawProgress, 1.05);
        SeedMap.TryGetValue(codeA, out var seedA);
        SeedMap.TryGetValue(codeB, out var seedB);
        var nameA = seedA?.CountryNameVi ?? codeA;
        var nameB = seedB?.CountryNameVi ?? codeB;

        var rule = FindBilateralRule(codeA, codeB);
        if (rule != null)
        {
            double scale = year <= 2026 ? 1.0 : Math.Max(0.35, progress);
            return new BilateralFrictionDto
            {
                CountryA = codeA,
                CountryB = codeB,
                CountryANameVi = nameA,
                CountryBNameVi = nameB,
                RelationshipStatus = rule.RelationshipStatus,
                RelationshipLabelVi = rule.RelationshipLabelVi,
                LeaderFrictionImpactPct = Math.Round(rule.LeaderFrictionImpactPct * scale, 1),
                TariffDragPct = Math.Round(rule.TariffDragPct * scale, 1),
                ChinaPlusOneReroutingBonusPct = Math.Round(rule.ChinaPlusOneReroutingBonusPct * scale, 1),
                StrategicThesisVi = rule.StrategicThesisVi,
                KeyFlashpoints = rule.KeyFlashpoints.ToList()
            };
        }

        var (defStatus, defLabel, defFric, defReroute, defNote) = InferRegionalBilateralFallback(codeA, codeB, seedA, seedB);
        return new BilateralFrictionDto
        {
            CountryA = codeA,
            CountryB = codeB,
            CountryANameVi = nameA,
            CountryBNameVi = nameB,
            RelationshipStatus = defStatus,
            RelationshipLabelVi = defLabel,
            LeaderFrictionImpactPct = defFric,
            TariffDragPct = defFric < 0 ? Math.Round(defFric * 0.5, 1) : 0,
            ChinaPlusOneReroutingBonusPct = defReroute,
            StrategicThesisVi = defNote,
            KeyFlashpoints = new List<string>
            {
                $"Cạnh tranh thu hút vốn công nghệ cao & dịch vụ số giai đoạn 2026–{year}",
                "Tiêu chuẩn xuất xứ chuỗi cung ứng, năng lượng sạch và bảo vệ thị trường nội địa"
            }
        };
    }

    private static BilateralRule? FindBilateralRule(string codeA, string codeB)
    {
        foreach (var r in BilateralRules)
        {
            if (r.CountryA.Equals(codeA, StringComparison.OrdinalIgnoreCase) &&
                r.CountryB.Equals(codeB, StringComparison.OrdinalIgnoreCase))
            {
                return r;
            }
        }
        foreach (var r in BilateralRules)
        {
            if (r.CountryA.Equals(codeB, StringComparison.OrdinalIgnoreCase) &&
                r.CountryB.Equals(codeA, StringComparison.OrdinalIgnoreCase))
            {
                return r;
            }
        }
        return null;
    }

    private static (string Status, string LabelVi, double LeaderTariffPct, double ReroutePct, string Note)
        InferRegionalBilateralFallback(string srcCode, string tgtCode, CountrySeed? srcSeed, CountrySeed? tgtSeed)
    {
        bool involvesRu = srcCode == "RU" || tgtCode == "RU";
        bool involvesWest = srcCode is "US" or "DE" or "GB" or "JP" or "KR" or "TW" or "AU" or "CA" ||
                            tgtCode is "US" or "DE" or "GB" or "JP" or "KR" or "TW" or "AU" or "CA";
        if (involvesRu && involvesWest)
        {
            return (
                "SANCTIONED_FREEZE",
                "Trừng phạt Phương Tây ↔ Nga",
                -52.0,
                -10.0,
                "Hàng rào trừng phạt tài chính và kiểm soát xuất khẩu làm thu hẹp sâu lưu lượng thương mại trực tiếp."
            );
        }

        bool isChinaPlusOneTarget = tgtCode is "VN" or "IN" or "ID" or "MX" or "MY" or "TH" or "SG";
        bool isCapitalSource = srcCode is "US" or "JP" or "KR" or "TW" or "SG" or "DE" or "GB" or "SA" or "CN";
        if (isCapitalSource && isChinaPlusOneTarget)
        {
            return (
                "CHINA_PLUS_ONE_BRIDGE",
                "Mở rộng Chuỗi cung ứng & Dịch chuyển Vốn",
                8.0,
                18.0,
                $"{srcSeed?.CountryNameVi ?? srcCode} đẩy mạnh đa dạng hóa chuỗi cung ứng và dịch vụ số vào {tgtSeed?.CountryNameVi ?? tgtCode}."
            );
        }

        if (srcCode == "CN" || tgtCode == "CN")
        {
            return (
                "MANAGED_DECOUPLING",
                "Thương mại Tái cân bằng · Giảm phụ thuộc chọn lọc",
                -6.0,
                4.0,
                "Hành lang thương mại gắn với Trung Quốc tái cấu trúc theo hướng tăng linh kiện xanh/máy móc và giảm phụ thuộc một chiều."
            );
        }

        return (
            "NEUTRAL_TRADE",
            "Hợp tác Thương mại & Đầu tư Đa phương",
            5.0,
            6.0,
            "Quan hệ thương mại ổn định dựa trên mạng lưới FTA khu vực và bổ trợ chuỗi cung ứng."
        );
    }

    private static (string Title, string Thesis, string Post2029Note) ResolveGlobalRegime(int year)
    {
        if (year <= 2026)
        {
            return (
                "2026: Điểm Bùng phát Thuế quan Đối ứng & Tái định vị Chuỗi cung ứng",
                "Kinh tế thế giới năm 2026 chịu cú sốc tái định giá từ học thuyết America First (thuế quan đối ứng của Donald Trump), tự chủ công nghệ lõi của Tập Cận Bình, thuế carbon EU CBAM và cuộc đua hạ tầng AI toàn cầu.",
                "Giai đoạn 2026–2028 là 'cửa sổ rung lắc thuế quan' trước khi các dự án hạ tầng bù đắp (điện hạt nhân SMR, fab chip, cảng nước sâu, đường sắt liên vận) đi vào vận hành hàng loạt."
            );
        }
        if (year <= 2030)
        {
            return (
                $"{year}: Cao điểm Tái cấu trúc China+1, Friend-shoring & Cải cách Thể chế",
                $"Giai đoạn {year} ghi nhận sự tách lớp mạnh mẽ giữa các tuyến bị thuế quan/cấm vận kéo tụt (Mỹ↔Trung, EU↔Nga) và các nền kinh tế cầu nối đang bứt tốc bù đắp hạ tầng như Việt Nam, Ấn Độ, Indonesia, Mexico và Ả Rập Xê Út.",
                "Chu kỳ hậu-2029 tại Hoa Kỳ giảm dần tính bất ngờ trong phát ngôn thuế quan, nhưng đồng thuận lưỡng đảng về tự chủ bán dẫn, AI và kiểm soát xuất xứ chuỗi cung ứng vẫn duy trì ổn định."
            );
        }
        return (
            $"{year}: Kỷ nguyên Đa cực Công nghệ AI, Năng lượng Sạch & Chiến thắng của Nền kinh tế Bù đắp Nhanh",
            $"Tới năm {year}, bản đồ dòng vốn hoàn toàn khác 2026: những nước giải quyết xong điểm nghẽn 2026 (điện sạch DPPA/SMR, tinh gọn thể chế, logistics tự hành, nhân lực AI) như Việt Nam, Ấn Độ, Mỹ, Singapore và Ả Rập Xê Út hút trọn dòng vốn dịch vụ số & bán dẫn; trong khi các tuyến hóa thạch, gia công thủ công và hành lang đối đầu thuế quan thu hẹp sâu.",
            "Hậu-2029 chứng kiến trật tự thương mại đa cực mới: chuẩn xuất xứ sạch + chuẩn carbon CBAM + hạ tầng điện toán AI quyết định quyền định giá thay vì nhân công giá rẻ."
        );
    }

    private static List<string> BuildShiftCorridorsSummary(
        CountryGeopoliticalProfileDto a,
        CountryGeopoliticalProfileDto b,
        BilateralFrictionDto rel)
    {
        if (rel.RelationshipStatus == "RIVAL_HIGH_FRICTION")
        {
            return new List<string>
            {
                $"▼ Thu hẹp trực tiếp: Tuyến công nghệ cao & hàng lắp ráp trực tiếp {a.CountryNameVi} ↔ {b.CountryNameVi} chịu lực cản thuế quan/lãnh đạo ({FmtSigned(rel.LeaderFrictionImpactPct + rel.TariffDragPct)}%).",
                "▲ Bứt phá hưởng lợi: Dòng vốn & đơn hàng chuyển hướng mạnh sang Việt Nam (OSAT, điện tử, AI Cloud), Ấn Độ (GCC, lắp ráp) và Mexico (Nearshoring Bắc Mỹ).",
                "✨ Dịch chuyển cấu trúc: Doanh nghiệp chuyển từ xuất khẩu hàng thô sang đầu tư chuỗi phụ trợ nội địa đạt chuẩn xuất xứ sạch (ROO)."
            };
        }

        if (rel.RelationshipStatus == "SANCTIONED_FREEZE")
        {
            return new List<string>
            {
                $"▼ Đóng băng vĩnh viễn: Năng lượng hóa thạch & tài chính trực tiếp {a.CountryNameVi} ↔ {b.CountryNameVi} sụt giảm sâu ({FmtSigned(rel.LeaderFrictionImpactPct + rel.TariffDragPct)}%).",
                "▲ Tái định tuyến: Năng lượng chuyển hướng sang Trung Quốc/Ấn Độ; châu Âu đẩy mạnh LNG Mỹ, điện gió biển Bắc và dịch chuyển công nghiệp sang châu Á."
            };
        }

        if (rel.RelationshipStatus == "STRATEGIC_COMPETITOR")
        {
            return new List<string>
            {
                $"⚔️ Cạnh tranh song song: Cả {a.CountryNameVi} và {b.CountryNameVi} cùng hút vốn dịch chuyển khỏi Trung Quốc nhưng phân hóa theo thế mạnh bù đắp hạ tầng.",
                $"📈 Đường đua Niềm tin: {a.CountryNameVi} ({a.FutureConfidenceIndex2026}➔{a.FutureConfidenceIndex2036}) vs {b.CountryNameVi} ({b.FutureConfidenceIndex2026}➔{b.FutureConfidenceIndex2036}) quyết định tốc độ giải ngân FDI giai đoạn 2027–2036."
            };
        }

        return new List<string>
        {
            $"▲ Mở rộng chiến lược: Hành lang {a.CountryNameVi} ↔ {b.CountryNameVi} hưởng cộng hưởng lãnh đạo & dịch chuyển chuỗi cung ứng ({FmtSigned(rel.LeaderFrictionImpactPct + rel.ChinaPlusOneReroutingBonusPct)}%).",
            $"✨ Trọng tâm 2036: Chuyển mạnh từ gia công phần cứng sang Dịch vụ AI/Cloud, Tài chính số, Bán dẫn và Logistics thông minh."
        };
    }

    private static string FmtSigned(double v) => v >= 0 ? $"+{v:0.#}" : $"{v:0.#}";

    private static string TrimSentence(string text, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length <= maxLen) return text;
        return text[..(maxLen - 1)].TrimEnd() + "…";
    }
}
