/**
 * Danh sách các mốc năm chuẩn hóa từ Cổ đại (-3000 TCN) đến Dự báo 10 năm (2036).
 */
export const TIMELINE_ANCHORS = [
  -3000, -1000, -500, 100, 1000, 1450, 1760, 1870, 1945,
  1986, 2000, 2008, 2015, 2020, 2021, 2022, 2023, 2024, 2025, 2026,
  2027, 2028, 2029, 2030, 2031, 2032, 2033, 2034, 2035, 2036
];

const ERA_JUMPS = [
  { label: 'Cổ đại (-3000)', year: -3000, isForecast: false },
  { label: 'Trung đại (1000)', year: 1000, isForecast: false },
  { label: 'Cận đại (1760)', year: 1760, isForecast: false },
  { label: 'Đổi mới (1986)', year: 1986, isForecast: false },
  { label: 'Hiện tại (2026)', year: 2026, isForecast: false },
  { label: 'Dự báo (2036)', year: 2036, isForecast: true }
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

/**
 * Thanh trượt thời gian nổi phía dưới kiểu Windy.com cho phép tua nhanh từ -3000 TCN tới 2036,
 * chuyển thời kỳ lịch sử, phát tự động và chọn kịch bản dự báo 10 năm.
 *
 * @param {{
 *   year: number,
 *   onYearChange: (yr: number) => void,
 *   isPlaying: boolean,
 *   onTogglePlay: () => void,
 *   scenario: string,
 *   onScenarioChange: (sc: string) => void
 * }} props
 */
export default function TimelineScrubber({
  year,
  onYearChange,
  isPlaying,
  onTogglePlay,
  scenario,
  onScenarioChange
}) {
  const currentIdx = Math.max(
    0,
    TIMELINE_ANCHORS.findIndex((y) => y === year)
  );
  const isForecast = year >= 2027;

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
              (era.year === 2036 && year >= 2027);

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

        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <span style={{ fontSize: 11, color: '#94a3b8' }}>Kịch bản 2027–2036:</span>
          <select
            data-testid="scenario-select"
            className="atlas-select"
            style={{ width: 175, padding: '4px 8px', fontSize: 11.5 }}
            value={scenario}
            onChange={(e) => onScenarioChange(e.target.value)}
          >
            <option value="baseline">Cơ sở (Baseline)</option>
            <option value="optimistic">Tăng trưởng cao (Optimistic)</option>
            <option value="stress">Rủi ro địa chính trị (Stress)</option>
          </select>
        </div>
      </div>

      <div className="timeline-slider-row">
        <button
          type="button"
          data-testid="timeline-play-btn"
          className="pill-btn primary"
          style={{ minWidth: 82 }}
          onClick={onTogglePlay}
        >
          {isPlaying ? '❚❚ Dừng' : '▶ Chạy'}
        </button>

        <span style={{ fontSize: 11, color: '#94a3b8', whiteSpace: 'nowrap' }}>-3000 TCN</span>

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

        <span style={{ fontSize: 11, color: '#d8b4fe', whiteSpace: 'nowrap' }}>2036</span>

        <div
          data-testid="active-year-badge"
          className={`year-badge ${isForecast ? 'forecast' : ''}`}
        >
          {formatDisplayYear(year)}
        </div>
      </div>
    </section>
  );
}
