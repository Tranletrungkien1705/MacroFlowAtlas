import { useState } from 'react';
import { SECTOR_COLORS } from './WindyFlowCanvas';

const SECTOR_SHORT = {
  SERVICES: 'Dịch vụ',
  ECONOMY: 'Kinh tế',
  SCIENCE: 'Khoa học AI',
  INDUSTRY: 'Công nghiệp',
  ENERGY: 'Năng lượng',
  HEALTHCARE: 'Y tế',
  AGRICULTURE: 'Nông nghiệp',
  CONSTRUCTION: 'Xây dựng',
  TRANSPORT: 'Vận tải'
};

function SectorSvgIcon({ code }) {
  const props = { width: 13, height: 13, viewBox: '0 0 24 24', fill: 'none', stroke: 'currentColor', strokeWidth: 2, strokeLinecap: 'round', strokeLinejoin: 'round' };
  switch (code) {
    case 'SERVICES':
      return <svg {...props}><circle cx="12" cy="12" r="9" /><path d="M16.24 7.76l-2.12 6.36-6.36 2.12 2.12-6.36z" /></svg>;
    case 'ECONOMY':
      return <svg {...props}><polyline points="22 7 13.5 15.5 8.5 10.5 2 17" /><polyline points="16 7 22 7 22 13" /></svg>;
    case 'SCIENCE':
      return <svg {...props}><rect x="6" y="6" width="12" height="12" rx="2" /><path d="M9 1v3M15 1v3M9 20v3M15 20v3M1 9h3M1 15h3M20 9h3M20 15h3" /></svg>;
    case 'INDUSTRY':
      return <svg {...props}><path d="M2 20h20V8l-6 4V8l-6 4V4H2z" /></svg>;
    case 'ENERGY':
      return <svg {...props}><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" /></svg>;
    case 'HEALTHCARE':
      return <svg {...props}><path d="M22 12h-4l-3 9L9 3l-3 9H2" /></svg>;
    case 'AGRICULTURE':
      return <svg {...props}><path d="M7 20h10M10 20c5.5-2.5.8-6.4 3-10" /><path d="M9.5 9.4c1.1.8 1.8 2.2 2.3 3.7-2 .4-3.5.4-4.8-.3-1.2-.6-2.3-1.9-3-4.2 2.8-.5 4.4 0 5.5.8z" /><path d="M14.1 6a7 7 0 0 0-1.1 4c1.9-.1 3.3-.6 4.3-1.4 1-1 1.6-2.3 1.7-4.6-2.7.1-4 1-4.9 2z" /></svg>;
    case 'CONSTRUCTION':
      return <svg {...props}><path d="M3 21h18M5 21V7l8-4v18M19 21V11l-6-4" /></svg>;
    case 'TRANSPORT':
      return <svg {...props}><path d="M1 3h15v13H1z" /><path d="M16 8h4l3 3v5h-7V8z" /><circle cx="5.5" cy="18.5" r="2.5" /><circle cx="18.5" cy="18.5" r="2.5" /></svg>;
    default:
      return <svg {...props}><circle cx="12" cy="12" r="9" /><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18" /></svg>;
  }
}

/**
 * Thanh chuyển lớp Ngành kiểu Windy.com luôn nổi trên bản đồ (Right-Edge Floating Layer Switcher),
 * hiển thị các nhóm ngành với icon SVG, chấm màu, CAGR trung bình và menu mở rộng phân ngành con.
 */
export default function SectorRail({
  sectors = [],
  subIndustries = [],
  activeSector,
  activeSubIndustry,
  onSelectSector,
  onSelectSubIndustry,
  sectorBreakdown = [],
  rightOffsetPx = 394
}) {
  const [subsExpanded, setSubsExpanded] = useState(false);

  const cagrMap = new Map(
    (sectorBreakdown || []).map((b) => [b.sectorCode, b.avgCagrPct])
  );

  const filteredSubs =
    activeSector === 'ALL'
      ? subIndustries
      : subIndustries.filter((s) => s.sectorCode === activeSector);

  return (
    <aside
      className="windy-sector-rail glass-panel"
      data-testid="windy-sector-rail"
      style={{ right: `${rightOffsetPx}px` }}
    >
      <div className="windy-rail-head">
        <span>Lớp Luồng</span>
        <span className="windy-rail-sub">{sectors.length || 9} Ngành</span>
      </div>

      <button
        type="button"
        data-testid="windy-sector-ALL"
        className={`windy-rail-pill ${activeSector === 'ALL' ? 'active' : ''}`}
        style={{ '--sec-color': '#38bdf8' }}
        onClick={() => {
          onSelectSector('ALL');
          onSelectSubIndustry('ALL');
        }}
      >
        <span className="windy-rail-ico" style={{ color: '#38bdf8' }}>
          <SectorSvgIcon code="ALL" />
        </span>
        <span className="windy-rail-label">Tất cả</span>
        <span className="windy-rail-cagr">Live</span>
      </button>

      {sectors.map((sec) => {
        const color = sec.colorHex || SECTOR_COLORS[sec.code] || '#38bdf8';
        const avgCagr = cagrMap.get(sec.code);
        const isActive = activeSector === sec.code;
        return (
          <button
            key={sec.code}
            type="button"
            data-testid={`windy-sector-${sec.code}`}
            className={`windy-rail-pill ${isActive ? 'active' : ''}`}
            style={{ '--sec-color': color }}
            title={`${sec.name}${avgCagr !== undefined ? ` · CAGR TB +${avgCagr}%` : ''}`}
            onClick={() => {
              onSelectSector(sec.code);
              onSelectSubIndustry('ALL');
            }}
          >
            <span className="windy-rail-ico" style={{ color }}>
              <SectorSvgIcon code={sec.code} />
            </span>
            <span className="windy-rail-label">{SECTOR_SHORT[sec.code] || sec.name}</span>
            <span
              className="windy-rail-cagr"
              style={{ color: avgCagr !== undefined && avgCagr >= 15 ? '#4ade80' : '#94a3b8' }}
            >
              {avgCagr !== undefined ? `+${avgCagr.toFixed(0)}%` : '•'}
            </span>
          </button>
        );
      })}

      <button
        type="button"
        data-testid="toggle-subindustries-btn"
        className={`windy-sub-toggle ${subsExpanded ? 'active' : ''}`}
        onClick={() => setSubsExpanded((v) => !v)}
      >
        <span>{subsExpanded ? '▾' : '▸'} {filteredSubs.length || subIndustries.length || 45} Ngành con</span>
      </button>

      {subsExpanded && (
        <div className="windy-sub-popover glass-panel" data-testid="windy-sub-popover">
          <div style={{ fontSize: 10.5, fontWeight: 700, color: '#cbd5e1', marginBottom: 6, display: 'flex', justifyContent: 'space-between' }}>
            <span>{filteredSubs.length || subIndustries.length || 45} Phân ngành cụ thể</span>
            <button
              type="button"
              style={{ background: 'none', border: 'none', color: '#94a3b8', cursor: 'pointer', fontSize: 11 }}
              onClick={() => setSubsExpanded(false)}
            >
              ✕
            </button>
          </div>
          <div className="windy-sub-list">
            <button
              type="button"
              className={`windy-sub-item ${activeSubIndustry === 'ALL' ? 'active' : ''}`}
              onClick={() => onSelectSubIndustry('ALL')}
            >
              — Tất cả phân ngành ({filteredSubs.length}) —
            </button>
            {filteredSubs.map((sub) => (
              <button
                key={sub.code}
                type="button"
                className={`windy-sub-item ${activeSubIndustry === sub.code ? 'active' : ''}`}
                onClick={() => {
                  onSelectSector(sub.sectorCode);
                  onSelectSubIndustry(sub.code);
                }}
              >
                <span>{sub.name}</span>
                <span style={{ color: '#4ade80', fontSize: 10 }}>+{sub.avgMarginPct}%</span>
              </button>
            ))}
          </div>
        </div>
      )}

      <div className="windy-thermal-scale" title="Cường độ nhiệt dòng vốn & tăng trưởng">
        <div className="thermal-bar" />
        <div className="thermal-labels">
          <span>Ổn định</span>
          <span>Nóng</span>
        </div>
      </div>
    </aside>
  );
}
