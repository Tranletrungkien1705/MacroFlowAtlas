import { useMemo, useState } from 'react';

const DEFAULT_SERVICE_SUBSECTORS = [
  {
    code: 'AI_CLOUD_SAAS',
    nameVi: 'Dịch vụ AI, Cloud & Phần mềm SaaS',
    shortTag: 'Tăng mạnh nhất',
    index2026: 100,
    index2031: 218,
    index2036: 365,
    change2026To2031Pct: 118,
    change2026To2036Pct: 265,
    trendStatus: 'SURGING',
    plainReasonVi: 'Doanh nghiệp chuyển từ mua phần mềm rời rạc sang thuê trợ lý AI tác nhân, hạ tầng GPU Cloud và SaaS chuyên ngành.',
    vietnamImpactVi: 'Kỹ sư CNTT Việt Nam chuyển mạnh từ gia công thuần túy sang sản phẩm AI & vận hành Cloud biên lợi nhuận 38–52%.',
    actionableOpportunityVi: 'Gói tích hợp AI tự động hóa quy trình (AI Ops), bảo mật dữ liệu & SaaS B2B xuất khẩu sang Mỹ/Nhật/Singapore.',
    colorHex: '#06b6d4'
  },
  {
    code: 'DIGITAL_HEALTH_EDTECH',
    nameVi: 'Y tế số, Du lịch y tế & Giáo dục trực tuyến',
    shortTag: 'Bứt phá nhu cầu',
    index2026: 100,
    index2031: 169,
    index2036: 254,
    change2026To2031Pct: 69,
    change2026To2036Pct: 154,
    trendStatus: 'SURGING',
    plainReasonVi: 'Già hóa dân số, khám chữa bệnh từ xa AI và học tập cá nhân hóa suốt đời tăng gấp đôi tốc độ GDP.',
    vietnamImpactVi: 'Việt Nam nổi lên là điểm đến du lịch y tế – nha khoa – chăm sóc sức khỏe chi phí cạnh tranh kết hợp đào tạo số.',
    actionableOpportunityVi: 'Phòng khám kết nối Telemedicine, chăm sóc người cao tuổi và nền tảng đào tạo lại kỹ năng AI/STEM.',
    colorHex: '#f43f5e'
  },
  {
    code: 'FINTECH_DIGITAL_PAYMENTS',
    nameVi: 'Tài chính số, Thanh toán xuyên biên giới & FinTech',
    shortTag: 'Dòng tiền tức thời',
    index2026: 100,
    index2031: 166,
    index2036: 248,
    change2026To2031Pct: 66,
    change2026To2036Pct: 148,
    trendStatus: 'SURGING',
    plainReasonVi: 'Thanh toán QR/Nexus xuyên biên giới, Open Banking và tài trợ chuỗi cung ứng bằng AI cắt giảm 40% chi phí tài chính.',
    vietnamImpactVi: 'Kết nối thanh toán thương mại tức thời cho SME Việt Nam với Singapore, Thái Lan, Hàn Quốc và UAE.',
    actionableOpportunityVi: 'Giải pháp tài trợ hóa đơn số, quản trị dòng tiền đa tiền tệ và dịch vụ kế toán – thuế tự động.',
    colorHex: '#f59e0b'
  },
  {
    code: 'CROSSBORDER_ECOMMERCE_KOC',
    nameVi: 'Thương mại điện tử Xuyên biên giới & Livestream KOC',
    shortTag: 'Xuất khẩu D2C',
    index2026: 100,
    index2031: 158,
    index2036: 232,
    change2026To2031Pct: 58,
    change2026To2036Pct: 132,
    trendStatus: 'SURGING',
    plainReasonVi: 'Livestream AI đa ngôn ngữ và kho ngoại quan giúp nhà sản xuất bán thẳng tới người mua quốc tế, bỏ qua trung gian.',
    vietnamImpactVi: 'Hàng tiêu dùng, nông sản chế biến sâu và thủ công mỹ nghệ Việt Nam mở rộng nhanh sang Mỹ, EU và ASEAN.',
    actionableOpportunityVi: 'Chuẩn hóa thương hiệu D2C, vận hành livestream đa kênh và đóng gói chuẩn kho fulfillment quốc tế.',
    colorHex: '#a855f7'
  },
  {
    code: 'SMART_LOGISTICS_COLDCHAIN',
    nameVi: 'Logistics thông minh, Fulfillment & Chuỗi lạnh',
    shortTag: 'Xương sống mới',
    index2026: 100,
    index2031: 152,
    index2036: 218,
    change2026To2031Pct: 52,
    change2026To2036Pct: 118,
    trendStatus: 'SURGING',
    plainReasonVi: 'Kho robot tự động, container IoT và chuỗi lạnh bảo quản nông sản – dược phẩm giảm mạnh tổn thất sau thu hoạch.',
    vietnamImpactVi: 'Cảng nước sâu, đường sắt liên vận và kho lạnh miền Nam – Bắc là mắt xích cốt lõi của chuỗi cung ứng China+1.',
    actionableOpportunityVi: 'Kho lạnh tự động gần vùng nguyên liệu/KCN, dịch vụ 3PL/4PL tích hợp hải quan số & giao hàng xe điện.',
    colorHex: '#10b981'
  },
  {
    code: 'LEGACY_MANUAL_SERVICES',
    nameVi: 'Dịch vụ truyền thống (BPO nhập liệu, Môi giới giấy tờ, Call center thủ công)',
    shortTag: 'AI thay thế',
    index2026: 100,
    index2031: 78,
    index2036: 54,
    change2026To2031Pct: -22,
    change2026To2036Pct: -46,
    trendStatus: 'DECLINING',
    plainReasonVi: 'AI giọng nói đa ngôn ngữ, OCR chứng từ tự động và nền tảng giao dịch trực tiếp thay thế nhanh các tác vụ lặp lại.',
    vietnamImpactVi: 'Gần một nửa việc làm nhập liệu, trực tổng đài cơ bản và môi giới giấy tờ tại đô thị lớn phải tái đào tạo trước 2031.',
    actionableOpportunityVi: 'Chuyển đội ngũ sang giám sát quy trình AI (Human-in-the-loop), tư vấn chuyên sâu và chăm sóc khách hàng giá trị cao.',
    colorHex: '#f43f5e'
  }
];

/**
 * Bảng trực quan dễ hiểu: "Biến động Nhóm Ngành Dịch vụ & Cấu trúc (2026 ➔ 2036)"
 * - Phân rã 6 phân nhóm Dịch vụ bằng tiếng Việt dễ hiểu
 * - Biểu đồ cột ngang so sánh trực tiếp 2026 vs 2031/2036 + pill % tăng/giảm (▲ +265% / ▼ -46%)
 * - Tác động tới Việt Nam & Cơ hội hành động + nút chuyển nhanh So sánh 2026 / Xem 2031 / Xem 2036
 */
export default function ServiceSectorShiftPanel({
  shifts = null,
  year = 2026,
  scenario = 'baseline',
  geoName = 'Việt Nam',
  highlighted = false,
  onYearChange,
  onSelectServiceSector
}) {
  const [expandedCode, setExpandedCode] = useState('AI_CLOUD_SAAS');
  const compareTargetYear = year === 2031 ? 2031 : 2036;

  const items = useMemo(() => {
    const raw = Array.isArray(shifts) && shifts.length >= 6 ? shifts : DEFAULT_SERVICE_SUBSECTORS;
    const scenarioFactor = scenario === 'optimistic' ? 1.12 : scenario === 'stress' ? 0.86 : 1.0;

    return raw.map((item) => {
      const baseChange = compareTargetYear === 2031
        ? Number(item.change2026To2031Pct ?? 0)
        : Number(item.change2026To2036Pct ?? 0);

      // Giữ đúng số chuẩn khi ở kịch bản cơ sở (baseline), điều chỉnh nhẹ theo kịch bản Lạc quan / Rủi ro
      const adjustedChange = scenario === 'baseline'
        ? Math.round(baseChange)
        : Math.round(
            baseChange >= 0
              ? baseChange * scenarioFactor
              : baseChange * (scenario === 'stress' ? 1.12 : 0.92)
          );

      const idx2026 = Number(item.index2026 || 100);
      const idxTarget = Math.max(20, Math.round(idx2026 * (1 + adjustedChange / 100)));
      return {
        ...item,
        idx2026,
        idxTarget,
        displayChangePct: adjustedChange,
        isDeclining: adjustedChange < 0 || item.trendStatus === 'DECLINING'
      };
    });
  }, [shifts, scenario, compareTargetYear]);

  const maxIndexScale = useMemo(
    () => Math.max(365, ...items.map((x) => Math.max(x.idx2026, x.idxTarget))),
    [items]
  );

  const selectedItem = items.find((x) => x.code === expandedCode) || items[0];

  return (
    <div
      className={`card-box service-shift-card ${highlighted ? 'highlighted' : ''}`}
      data-testid="service-sector-shift-panel"
    >
      <div className="service-shift-header">
        <div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap', marginBottom: 3 }}>
            <span className="service-shift-kicker">
              ✨ NHÓM NGÀNH DỊCH VỤ · 2026 ➔ 2036
            </span>
            {highlighted && (
              <span className="badge-tag" style={{ background: 'rgba(0,245,212,0.18)', color: '#5eead4', border: '1px solid rgba(0,245,212,0.45)' }}>
                {year >= 2027 ? `Đang xem ${year}` : 'Đang lọc Dịch vụ'}
              </span>
            )}
          </div>
          <h3 className="service-shift-title">
            Biến động Nhóm Ngành Dịch vụ &amp; Cấu trúc (2026 ➔ {compareTargetYear})
          </h3>
          <p className="service-shift-subtitle">
            Cấu trúc Dịch vụ tách lớp mạnh: <strong>5 phân nhóm số hóa &amp; AI tăng +118% đến +265%</strong>, trong khi <strong>Dịch vụ thủ công lặp lại giảm -46%</strong> do AI tự động thay thế.
          </p>
        </div>
      </div>

      {/* Quick Year Switcher right on the panel */}
      <div className="service-shift-quick-bar" data-testid="service-shift-year-buttons">
        <button
          type="button"
          data-testid="service-shift-btn-2026"
          className={`service-year-btn ${year === 2026 ? 'active' : ''}`}
          onClick={() => onYearChange && onYearChange(2026)}
        >
          So sánh 2026
        </button>
        <button
          type="button"
          data-testid="service-shift-btn-2031"
          className={`service-year-btn ${year === 2031 ? 'active' : ''}`}
          onClick={() => onYearChange && onYearChange(2031)}
        >
          Xem 2031
        </button>
        <button
          type="button"
          data-testid="service-shift-btn-2036"
          className={`service-year-btn ${year === 2036 ? 'active forecast' : ''}`}
          onClick={() => onYearChange && onYearChange(2036)}
        >
          Xem 2036
        </button>
        {onSelectServiceSector && (
          <button
            type="button"
            data-testid="service-shift-filter-map-btn"
            className="service-year-btn map-focus"
            onClick={onSelectServiceSector}
            title="Lọc bản đồ chỉ hiện các tuyến Ngành Dịch vụ"
          >
            🗺️ Lọc bản đồ Dịch vụ
          </button>
        )}
      </div>

      {/* Legend for Side-by-side Bar Chart */}
      <div className="service-bar-legend">
        <span><i className="legend-swatch base" /> Mốc 2026 (= 100 điểm)</span>
        <span><i className="legend-swatch surge" /> Dự báo {compareTargetYear} (Tăng tốc)</span>
        <span><i className="legend-swatch decline" /> Dự báo {compareTargetYear} (Thu hẹp)</span>
      </div>

      {/* 6 Sub-sectors Side-by-side 2026 vs 2036 Comparison Bar Chart */}
      <div className="service-subsector-list" data-testid="service-subsector-bars">
        {items.map((item) => {
          const isOpen = selectedItem?.code === item.code;
          const pct2026W = Math.max(8, (item.idx2026 / maxIndexScale) * 100);
          const pctTargetW = Math.max(6, (item.idxTarget / maxIndexScale) * 100);
          return (
            <button
              key={item.code}
              type="button"
              data-testid={`service-subsector-row-${item.code}`}
              className={`service-subsector-row ${isOpen ? 'selected' : ''} ${item.isDeclining ? 'declining' : ''}`}
              onClick={() => setExpandedCode(item.code)}
            >
              <div className="service-sub-top">
                <div className="service-sub-name-wrap">
                  <span className="service-sub-dot" style={{ background: item.colorHex }} />
                  <span className="service-sub-name">{item.nameVi}</span>
                </div>
                <span
                  data-testid={`service-subsector-pill-${item.code}`}
                  className={`service-delta-pill ${item.isDeclining ? 'down' : 'up'}`}
                >
                  {item.isDeclining ? `▼ ${item.displayChangePct}%` : `▲ +${item.displayChangePct}%`}
                </span>
              </div>

              <div className="service-dual-bars" aria-label={`So sánh 2026 và ${compareTargetYear} của ${item.nameVi}`}>
                <div className="service-dual-bar-line">
                  <span className="bar-yr-lbl">2026</span>
                  <div className="bar-track">
                    <div className="bar-fill base" style={{ width: `${pct2026W}%` }} />
                  </div>
                  <span className="bar-num">{item.idx2026}</span>
                </div>
                <div className="service-dual-bar-line">
                  <span className="bar-yr-lbl target">{compareTargetYear}</span>
                  <div className="bar-track">
                    <div
                      className={`bar-fill ${item.isDeclining ? 'decline' : 'surge'}`}
                      style={{
                        width: `${pctTargetW}%`,
                        background: item.isDeclining
                          ? 'linear-gradient(90deg, #e11d48, #fb7185)'
                          : `linear-gradient(90deg, ${item.colorHex}, #34d399)`
                      }}
                    />
                  </div>
                  <span className={`bar-num ${item.isDeclining ? 'down' : 'up'}`}>
                    {item.idxTarget}
                  </span>
                </div>
              </div>

              {isOpen && (
                <div className="service-sub-detail">
                  <div><strong>Vì sao thay đổi:</strong> {item.plainReasonVi}</div>
                  <div><strong>Tác động tới {geoName || 'Việt Nam'}:</strong> {item.vietnamImpactVi}</div>
                  <div className="service-sub-action"><strong>Cơ hội hành động:</strong> {item.actionableOpportunityVi}</div>
                </div>
              )}
            </button>
          );
        })}
      </div>

      {/* Vietnam Actionable Summary Callout */}
      <div className="service-vn-impact-box" data-testid="service-vn-impact-box">
        <div className="service-vn-impact-title">
          🇻🇳 Tác động tới Việt Nam &amp; Cơ hội hành động (2026 ➔ 2036)
        </div>
        <ul className="service-vn-impact-list">
          <li>
            <strong>Chuyển dịch từ gia công sang AI &amp; SaaS (+265%):</strong> Nâng cấp dịch vụ CNTT sang triển khai AI tác nhân, an ninh mạng và Cloud cho thị trường Mỹ – Nhật – Singapore.
          </li>
          <li>
            <strong>Bùng nổ FinTech (+148%), TMĐT xuyên biên giới (+132%) &amp; Chuỗi lạnh (+118%):</strong> Tận dụng thanh toán tức thời ASEAN và kho lạnh tự động để bán hàng D2C thẳng ra quốc tế.
          </li>
          <li>
            <strong>Tái đào tạo nhóm Dịch vụ truyền thống (-46%):</strong> Chủ động chuyển nhân lực BPO nhập liệu, tổng đài thủ công sang vận hành AI Ops, y tế số (+154%) và tư vấn ESG.
          </li>
        </ul>
      </div>
    </div>
  );
}
