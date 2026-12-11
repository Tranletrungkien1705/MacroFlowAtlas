import { SECTOR_COLORS } from './WindyFlowCanvas';

/**
 * Danh sách các mốc năm chuẩn hóa từ Cổ đại (-3000 TCN) đến Dự báo 10 năm (2036).
 */
export const TIMELINE_ANCHORS = [
  -3000, -1000, -500, 100, 1000, 1450, 1760, 1870, 1945,
  1986, 2000, 2008, 2015, 2020, 2021, 2022, 2023, 2024, 2025, 2026,
  2027, 2028, 2029, 2030, 2031, 2032, 2033, 2034, 2035, 2036
];

const ERA_JUMPS = [
  { label: '-3000 Cổ đại', year: -3000, isForecast: false },
  { label: '1000 Trung đại', year: 1000, isForecast: false },
  { label: '1760 CMCN', year: 1760, isForecast: false },
  { label: '1986 Đổi mới', year: 1986, isForecast: false },
  { label: '2026 Hiện tại', year: 2026, isForecast: false },
  { label: '2031 Dự báo', year: 2031, isForecast: true },
  { label: '2036 Dự báo', year: 2036, isForecast: true }
];

/**
 * Định dạng hiển thị năm hỗ trợ cả năm âm trước Công nguyên.
 * @param {number} year Năm số nguyên.
 * @returns {string} Chuỗi năm hiển thị tiếng Việt.
 */
export function formatDisplayYear(year) {
  if (year < 0) return `${Math.abs(year)} TCN`;
  if (year >= 2027) return `${year} (Dự báo)`;
  return `${year}`;
}

export function resolveEraTagForYear(year) {
  if (year < 500) return 'Cổ đại';
  if (year < 1750) return 'Trung đại';
  if (year < 1995) return 'Công nghiệp';
  if (year >= 2027) return 'Tương lai';
  return 'Hiện đại';
}

/**
 * Thanh trượt thời gian nổi phía dưới kiểu Windy/Bloomberg gồm:
 * - Các mốc thời kỳ lịch sử (-3000 TCN -> 2036) & kịch bản dự báo
 * - Thanh tua Play/Pause
 * - Dải sản phẩm chủ lực thống trị chính năm đang chọn (Live Year Product Highlight Strip)
 */
export default function TimelineScrubber({
  year,
  onYearChange,
  isPlaying,
  onTogglePlay,
  scenario,
  onScenarioChange,
  allProducts = [],
  onSelectProduct
}) {
  const currentIdx = Math.max(
    0,
    TIMELINE_ANCHORS.findIndex((y) => y === year)
  );
  const isForecast = year >= 2027;
  const eraKey = resolveEraTagForYear(year);

  const eraProducts = (allProducts || [])
    .filter((p) => (p.eraTag || '').toLowerCase().includes(eraKey.toLowerCase()))
    .slice(0, 6);
  const displayStrip = eraProducts.length > 0 ? eraProducts : (allProducts || []).slice(0, 6);

  return (
    <section className="timeline-bar glass-panel" data-testid="timeline-scrubber">
      <div className="timeline-top">
        <div className="era-pills">
          {ERA_JUMPS.map((era) => {
            const active =
              (era.year === -3000 && year < 500) ||
              (era.year === 1000 && year >= 500 && year < 1500) ||
              (era.year === 1760 && year >= 1500 && year < 1945) ||
              (era.year === 1986 && year >= 1945 && year < 2015) ||
              (era.year === 2026 && year >= 2015 && year <= 2026) ||
              (era.year === 2031 && year >= 2027 && year <= 2033) ||
              (era.year === 2036 && year >= 2034);

            return (
              <button
                key={era.year}
                type="button"
                data-testid={`era-btn-${era.year}`}
                className={`era-btn ${era.isForecast ? 'forecast' : ''} ${active ? 'active' : ''}`}
                onClick={() => onYearChange(era.year)}
              >
                {era.label}
              </button>
            );
          })}
        </div>

        <div className="timeline-slider-center">
          <button
            type="button"
            data-testid="timeline-play-btn"
            className="pill-btn primary"
            style={{ padding: '4px 10px', fontSize: 11, minWidth: 74 }}
            onClick={onTogglePlay}
          >
            {isPlaying ? '❚❚ Dừng' : '▶ Chạy'}
          </button>

          <input
            data-testid="timeline-range"
            type="range"
            min={0}
            max={TIMELINE_ANCHORS.length - 1}
            step={1}
            value={currentIdx}
            className="timeline-range"
            onChange={(e) => {
              const idx = Number(e.target.value);
              onYearChange(TIMELINE_ANCHORS[idx] ?? 2026);
            }}
          />

          <div
            data-testid="active-year-badge"
            className={`year-badge ${isForecast ? 'forecast' : ''}`}
          >
            {formatDisplayYear(year)}
          </div>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
          <select
            data-testid="scenario-select"
            className="atlas-select"
            style={{ width: 158, padding: '4px 8px', fontSize: 11 }}
            value={scenario}
            onChange={(e) => onScenarioChange(e.target.value)}
            title="Kịch bản dự báo 2027–2036"
          >
            <option value="baseline">Kịch bản: Cơ sở</option>
            <option value="optimistic">Kịch bản: Lạc quan</option>
            <option value="stress">Kịch bản: Rủi ro</option>
          </select>
        </div>
      </div>

      <div className="timeline-product-strip" data-testid="timeline-product-strip">
        <span className="strip-label">SP chủ lực {eraKey}:</span>
        <div className="strip-chips">
          {displayStrip.map((p) => {
            const c = SECTOR_COLORS[p.sectorCode] || '#38bdf8';
            return (
              <button
                key={p.code}
                type="button"
                className="strip-prod-chip"
                onClick={() => onSelectProduct && onSelectProduct(p)}
                title={`${p.nameVi} · Quy mô $${p.marketSizeUsdBn}B · CAGR +${p.cagr2026To2036Pct}%`}
              >
                <span className="sector-chip-dot" style={{ background: c }} />
                <span>{p.nameVi}</span>
                <span style={{ color: p.cagr2026To2036Pct >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700 }}>
                  {p.cagr2026To2036Pct >= 0 ? '+' : ''}{p.cagr2026To2036Pct}%
                </span>
              </button>
            );
          })}
        </div>
      </div>
    </section>
  );
}
