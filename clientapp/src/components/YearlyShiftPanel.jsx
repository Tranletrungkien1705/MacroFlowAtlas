import { useEffect, useMemo, useState } from 'react';
import { SECTOR_COLORS } from './WindyFlowCanvas';
import { downloadMacroTableExport } from '../api';
import { useVinaPageExport } from '../vinacore-ui';
import ServiceSectorShiftPanel from './ServiceSectorShiftPanel';

const SCENARIO_OPTIONS = [
  { id: 'baseline', label: 'Cơ sở' },
  { id: 'optimistic', label: 'Tích cực' },
  { id: 'stress', label: 'Căng thẳng' }
];

function escapeCsvCell(val) {
  let s = String(val ?? '');
  if (typeof val !== 'number' && (/^[=+\-@\t\r]/.test(s) || /^[\t\r ]*[=+\-@]/.test(s))) {
    s = `'${s}`;
  }
  return `"${s.replace(/"/g, '""')}"`;
}

function resolveLevelBadge(level) {
  switch (level) {
    case 4:
      return 'Cấp 4 · Xã/Phường';
    case 3:
      return 'Cấp 3 · Quận/Huyện';
    case 2:
      return 'Cấp 2 · Tỉnh/Bang';
    case 1:
      return 'Cấp 1 · Quốc gia';
    default:
      return 'Toàn cầu';
  }
}

function formatUsdBn(value) {
  const n = Number(value || 0);
  if (n >= 1000) return `$${n.toLocaleString('en-US', { maximumFractionDigits: 0 })}B`;
  if (n >= 100) return `$${n.toFixed(0)}B`;
  if (n >= 10) return `$${n.toFixed(1)}B`;
  return `$${n.toFixed(2)}B`;
}

function TrendIcon() {
  return (
    <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <polyline points="22 7 13.5 15.5 8.5 10.5 2 17" />
      <polyline points="16 7 22 7 22 13" />
    </svg>
  );
}

function DownloadIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
      <polyline points="7 10 12 15 17 10" />
      <line x1="12" y1="15" x2="12" y2="3" />
    </svg>
  );
}

function MapPinIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z" />
      <circle cx="12" cy="10" r="3" />
    </svg>
  );
}

function ArrowRightIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <line x1="5" y1="12" x2="19" y2="12" />
      <polyline points="12 5 19 12 12 19" />
    </svg>
  );
}

function BoltIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
    </svg>
  );
}

function AlertIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z" />
      <line x1="12" y1="9" x2="12" y2="13" />
      <line x1="12" y1="17" x2="12.01" y2="17" />
    </svg>
  );
}

function StackedStructureAreaSvg({ years, activeYear, onSelectYear }) {
  if (!years || years.length === 0) {
    return <div style={{ fontSize: 11, color: '#94a3b8' }}>Chưa có chuỗi cơ cấu 2026–2036.</div>;
  }

  const w = 360;
  const h = 156;
  const padL = 28;
  const padR = 10;
  const padT = 16;
  const padB = 22;
  const innerW = w - padL - padR;
  const innerH = h - padT - padB;

  const sectorMeta = (years[0]?.sectorShares || []).map((s) => ({
    code: s.sectorCode,
    name: s.sectorName,
    color: SECTOR_COLORS[s.sectorCode] || s.colorHex || '#38bdf8'
  }));

  const n = years.length;
  const xAt = (idx) => padL + (n === 1 ? innerW / 2 : (idx / (n - 1)) * innerW);
  const yAt = (pct) => padT + (1 - Math.max(0, Math.min(100, pct)) / 100) * innerH;

  // Compute cumulative percentage stacks per year
  const stackedByYear = years.map((yr) => {
    const shareMap = new Map();
    (yr.sectorShares || []).forEach((s) => shareMap.set(s.sectorCode, Number(s.sharePct || 0)));
    const total = sectorMeta.reduce((acc, m) => acc + (shareMap.get(m.code) || 0), 0) || 100;
    let cum = 0;
    const bands = {};
    sectorMeta.forEach((m) => {
      const val = ((shareMap.get(m.code) || 0) / total) * 100;
      bands[m.code] = { y0: cum, y1: cum + val };
      cum += val;
    });
    return bands;
  });

  const activeIdx = Math.max(
    0,
    years.findIndex((y) => y.year === activeYear)
  );
  const activeX = xAt(activeIdx);
  const colStep = n > 1 ? innerW / (n - 1) : innerW;

  return (
    <div>
      <svg
        viewBox={`0 0 ${w} ${h}`}
        data-testid="yearly-stacked-area-svg"
        style={{ width: '100%', height: 156, display: 'block', userSelect: 'none' }}
      >
        {[0, 25, 50, 75, 100].map((pct) => {
          const y = yAt(pct);
          return (
            <g key={pct}>
              <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="rgba(148,163,184,0.14)" strokeDasharray="2 3" />
              <text x={2} y={y + 3} fill="#64748b" fontSize="8">
                {pct}%
              </text>
            </g>
          );
        })}

        {sectorMeta.map((m) => {
          const topPts = years
            .map((_, i) => `${i === 0 ? 'M' : 'L'} ${xAt(i).toFixed(1)} ${yAt(stackedByYear[i][m.code].y1).toFixed(1)}`)
            .join(' ');
          const botPts = [...years]
            .reverse()
            .map((_, ri) => {
              const i = years.length - 1 - ri;
              return `L ${xAt(i).toFixed(1)} ${yAt(stackedByYear[i][m.code].y0).toFixed(1)}`;
            })
            .join(' ');
          return (
            <path
              key={m.code}
              d={`${topPts} ${botPts} Z`}
              fill={m.color}
              fillOpacity="0.8"
              stroke="rgba(6,11,20,0.65)"
              strokeWidth="0.6"
            />
          );
        })}

        {/* Active year marker */}
        <line
          x1={activeX}
          y1={padT - 2}
          x2={activeX}
          y2={h - padB}
          stroke="#f8fafc"
          strokeWidth="1.6"
          strokeDasharray="3 2"
        />
        <rect
          x={Math.min(w - padR - 32, Math.max(padL, activeX - 16))}
          y={1}
          width="32"
          height="13"
          rx="4"
          fill="#0f172a"
          stroke="#38bdf8"
          strokeWidth="1"
        />
        <text
          x={Math.min(w - padR - 16, Math.max(padL + 16, activeX))}
          y={10.5}
          textAnchor="middle"
          fill="#e0f2fe"
          fontSize="8.5"
          fontWeight="800"
        >
          {years[activeIdx]?.year}
        </text>

        {/* Year X-axis ticks */}
        {years.map((yr, idx) => {
          if (idx % 2 !== 0 && idx !== years.length - 1 && yr.year !== activeYear) return null;
          return (
            <text
              key={`lbl-${yr.year}`}
              x={xAt(idx)}
              y={h - 6}
              textAnchor="middle"
              fill={yr.year === activeYear ? '#38bdf8' : '#94a3b8'}
              fontSize="8.5"
              fontWeight={yr.year === activeYear ? '800' : '600'}
            >
              {String(yr.year).slice(2)}
            </text>
          );
        })}

        {/* Interactive hit columns */}
        {years.map((yr, idx) => {
          const cx = xAt(idx);
          const rx = Math.max(padL, cx - colStep / 2);
          const rw = idx === 0 || idx === n - 1 ? colStep / 2 + 6 : colStep;
          return (
            <rect
              key={`hit-${yr.year}`}
              x={idx === 0 ? padL : rx}
              y={padT}
              width={rw}
              height={innerH}
              fill="transparent"
              style={{ cursor: 'pointer' }}
              onMouseEnter={() => onSelectYear(yr.year)}
              onClick={() => onSelectYear(yr.year)}
            />
          );
        })}
      </svg>

      {/* Compact legend */}
      <div className="yearly-sector-legend">
        {sectorMeta.map((m) => (
          <span key={`lg-${m.code}`} className="yearly-legend-item">
            <span className="yearly-legend-dot" style={{ background: m.color }} />
            <span>{m.name}</span>
          </span>
        ))}
      </div>
    </div>
  );
}

/**
 * Tab Dự báo Chuyển dịch Cơ cấu Từng năm (2026–2036) cho Quốc gia, Tỉnh/Bang, Quận/Huyện hoặc Xã/Phường.
 */
export default function YearlyShiftPanel({
  data,
  loading = false,
  error = '',
  scenario = 'baseline',
  onScenarioChange,
  timelineYear = 2026,
  onYearChange,
  serviceSubSectorShifts = null,
  onSelectServiceSector,
  onFocusAdminTarget,
  selectedGeo,
  activeAdminTarget,
  onClearAdminTarget,
  onChartDrilldown
}) {
  const [activeYear, setActiveYear] = useState(() =>
    timelineYear >= 2026 && timelineYear <= 2036 ? timelineYear : 2027
  );

  useEffect(() => {
    if (timelineYear >= 2026 && timelineYear <= 2036) {
      setActiveYear(timelineYear);
    }
  }, [timelineYear]);

  const years = useMemo(() => {
    const list = [...(data?.years || [])];
    list.sort((a, b) => a.year - b.year);
    return list;
  }, [data]);

  const activeYearItem = useMemo(() => {
    if (years.length === 0) return null;
    return years.find((y) => y.year === activeYear) || years.find((y) => y.year === 2027) || years[0];
  }, [years, activeYear]);

  const sectorCount = activeYearItem?.sectorShares?.length || years[0]?.sectorShares?.length || 9;

  useVinaPageExport({
    title: `Dự báo Chuyển dịch Cơ cấu 2026–2036 (${data?.geoName || selectedGeo?.name || 'Toàn cầu'})`,
    onExportExcel: () => downloadMacroTableExport('xlsx', {
      title: `Dự báo Chuyển dịch Cơ cấu 2026–2036 — ${data?.geoName || selectedGeo?.name || 'Toàn cầu'}`,
      subtitle: `Địa bàn: ${data?.adminPath || selectedGeo?.code || 'WORLD'} · Kịch bản: ${data?.scenario || scenario}`,
      fileName: `chuyen-dich-co-cau-${(data?.geoCode || selectedGeo?.code || 'world').toLowerCase()}.xlsx`,
      columns: ['Năm', 'Quy mô ($B)', 'Vốn vào ($B)', 'Ngành tăng mạnh', 'Delta (%)', 'Ngành thu hẹp', 'Dịch chuyển NL (%)', 'Động lực bứt phá'],
      rows: years.map((y) => [
        y.year,
        Number(y.totalGdpOrScaleUsdBn || 0),
        Number(y.capitalInflowUsdBn || 0),
        y.topRisingSectorName || '—',
        Number(y.topRisingDeltaPct || 0),
        y.topDecliningSectorName || '—',
        Number(y.workforceShiftPct || 0),
        y.yearCatalyst || ''
      ])
    }),
    onExportPdf: () => downloadMacroTableExport('pdf', {
      title: `Chuyển dịch Cơ cấu 2026–2036 (${data?.geoName || selectedGeo?.name || 'Toàn cầu'})`,
      subtitle: `Kịch bản: ${data?.scenario || scenario} · ${years.length} năm dự báo`,
      fileName: `chuyen-dich-co-cau-${(data?.geoCode || selectedGeo?.code || 'world').toLowerCase()}.pdf`,
      columns: ['Năm', 'Quy mô ($B)', 'Vốn vào ($B)', 'Ngành tăng mạnh', 'Ngành thu hẹp', 'NL chuyển (%)'],
      rows: years.map((y) => [
        String(y.year),
        `$${Number(y.totalGdpOrScaleUsdBn || 0).toFixed(1)}B`,
        `$${Number(y.capitalInflowUsdBn || 0).toFixed(1)}B`,
        `${y.topRisingSectorName || '—'} (+${Number(y.topRisingDeltaPct || 0).toFixed(1)}%)`,
        y.topDecliningSectorName || '—',
        `${Number(y.workforceShiftPct || 0).toFixed(1)}%`
      ])
    })
  }, [data, years, scenario, selectedGeo?.code, selectedGeo?.name]);

  const handleExportCsv = () => {
    if (!data || years.length === 0) return;
    const headers = [
      'Năm',
      'Địa bàn',
      'Đường dẫn hành chính',
      'Kịch bản',
      'Quy mô $B',
      'Vốn & Dòng tiền $B',
      'Tốc độ luồng tiền (/100)',
      'Ngành tăng mạnh nhất',
      'Delta tăng (%)',
      'Tăng trưởng YoY (%)',
      'Ngành thu hẹp',
      'Delta thu hẹp (%)',
      'Dịch chuyển nhân lực (%)',
      'Tự động hóa AI (%)',
      'Tổ chức thu hẹp',
      'Tổ chức mở rộng',
      'Điểm đến đích danh',
      'Động lực bứt phá',
      'Rủi ro cần né'
    ];
    const rows = years.map((y) => [
      y.year,
      data.geoName,
      data.adminPath,
      data.scenario,
      Number(y.totalGdpOrScaleUsdBn || 0).toFixed(2),
      Number(y.capitalInflowUsdBn || 0).toFixed(2),
      Number(y.moneyFlowVelocityScore || 0).toFixed(1),
      y.topRisingSectorName,
      Number(y.topRisingDeltaPct || 0).toFixed(2),
      Number(y.topRisingGrowthPct || 0).toFixed(2),
      y.topDecliningSectorName,
      Number(y.topDecliningDeltaPct || 0).toFixed(2),
      Number(y.workforceShiftPct || 0).toFixed(1),
      Number(y.aiAutomationPct || 0).toFixed(1),
      y.orgRestructuringFrom,
      y.orgRestructuringTo,
      (y.namedWardDestinations || []).map((w) => `${w.adminPath} ($${w.capitalUsdBn}B)`).join(' | '),
      y.yearCatalyst,
      y.yearRisk
    ]);
    const csv = '\uFEFF' + [headers, ...rows].map((r) => r.map(escapeCsvCell).join(',')).join('\n');
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `yearly_shift_${data.geoCode || 'WORLD'}_${data.scenario || 'baseline'}_2026_2036.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  if (loading && !data) {
    return (
      <div className="card-box" data-testid="yearly-shift-loading">
        <div className="card-title">
          <span>Dự báo Cơ cấu Từng năm (2026–2036)</span>
        </div>
        <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
          Đang tổng hợp mô hình chuyển dịch {sectorCount} nhóm ngành &amp; đích vốn xã/phường...
        </div>
      </div>
    );
  }

  if (error && !data) {
    return (
      <div className="card-box" data-testid="yearly-shift-error" style={{ borderColor: 'rgba(244,63,94,0.45)' }}>
        <div className="card-title">
          <span style={{ color: '#fda4af' }}>Không tải được Dự báo 2026–2036</span>
        </div>
        <div style={{ fontSize: 11, color: '#fecdd3' }}>{error}</div>
      </div>
    );
  }

  const resolvedPath = data?.adminPath || activeAdminTarget?.adminPath || selectedGeo?.name || 'Toàn cầu';
  const resolvedLevel = data?.level ?? activeAdminTarget?.level ?? selectedGeo?.level ?? 0;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }} data-testid="yearly-shift-panel">
      {/* HEADER BANNER */}
      <div className="card-box yearly-hero-card" data-testid="yearly-shift-header">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 8, marginBottom: 6 }}>
          <div style={{ minWidth: 0 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 5, flexWrap: 'wrap', marginBottom: 3 }}>
              <span className="badge-tag yearly-level-badge" data-testid="yearly-level-badge">
                {resolveLevelBadge(resolvedLevel)}
              </span>
              {data?.localClusterTag && (
                <span className="badge-tag" style={{ background: 'rgba(245,158,11,0.16)', color: '#fbbf24', border: '1px solid rgba(245,158,11,0.4)' }}>
                  {data.localClusterTag}
                </span>
              )}
            </div>
            <div
              data-testid="yearly-admin-path"
              style={{ fontSize: 12.5, fontWeight: 800, color: '#f8fafc', lineHeight: 1.35 }}
            >
              {resolvedPath}
            </div>
          </div>
          {activeAdminTarget && onClearAdminTarget && (
            <button
              type="button"
              className="region-chip-btn"
              onClick={onClearAdminTarget}
              title="Quay lại cấp Quốc gia/Bản đồ"
            >
              Về QG
            </button>
          )}
        </div>

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
          <div className="yearly-scenario-group" role="group" aria-label="Kịch bản dự báo">
            {SCENARIO_OPTIONS.map((sc) => (
              <button
                key={sc.id}
                type="button"
                data-testid={`yearly-scenario-${sc.id}`}
                className={`yearly-scenario-pill ${scenario === sc.id ? 'active' : ''}`}
                onClick={() => onScenarioChange && onScenarioChange(sc.id)}
              >
                {sc.label}
              </button>
            ))}
          </div>
          <button
            type="button"
            data-testid="yearly-shift-export-csv"
            className="pill-btn"
            style={{ padding: '4px 8px', fontSize: 10.5 }}
            onClick={handleExportCsv}
          >
            <DownloadIcon />
            <span>Xuất CSV (2026–2036)</span>
          </button>
        </div>

        {data?.scenarioDescription && (
          <div style={{ fontSize: 10.5, color: '#cbd5e1', marginTop: 6, lineHeight: 1.4 }}>
            {data.scenarioDescription}
          </div>
        )}
      </div>

      {/* BIẾN ĐỘNG NHÓM NGÀNH DỊCH VỤ 2026 -> 2036 (6 PHÂN NHÓM DỄ HIỂU) */}
      <ServiceSectorShiftPanel
        shifts={serviceSubSectorShifts}
        year={timelineYear}
        scenario={scenario}
        geoName={data?.geoName || selectedGeo?.name || 'Việt Nam'}
        highlighted={timelineYear >= 2027}
        onYearChange={(y) => {
          setActiveYear(y);
          if (onYearChange) onYearChange(y);
        }}
        onSelectServiceSector={onSelectServiceSector}
      />

      {/* INTERACTIVE 100% STACKED STRUCTURAL AREA SVG */}
      <div className="card-box">
        <div className="card-title">
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            <TrendIcon />
            <span>Dịch chuyển Cơ cấu {sectorCount} Ngành (2026 ➔ 2036)</span>
          </span>
          <span style={{ color: '#38bdf8' }}>Năm {activeYearItem?.year || activeYear}</span>
        </div>

        <StackedStructureAreaSvg
          years={years}
          activeYear={activeYearItem?.year || activeYear}
          onSelectYear={setActiveYear}
        />

        {/* 11-YEAR CLICKABLE PILL STRIP */}
        <div className="yearly-pill-strip" data-testid="yearly-pill-strip">
          {years.map((yr) => (
            <button
              key={yr.year}
              type="button"
              data-testid={`yearly-pill-${yr.year}`}
              className={`yearly-year-pill ${activeYearItem?.year === yr.year ? 'active' : ''}`}
              onClick={() => setActiveYear(yr.year)}
            >
              {yr.year}
            </button>
          ))}
        </div>
      </div>

      {/* SELECTED YEAR DEEP-DIVE CARD */}
      {activeYearItem && (
        <>
          <div className="card-box" data-testid="yearly-deep-dive-card">
            <div className="card-title">
              <span>Bức tranh Năm {activeYearItem.year}</span>
              <span style={{ color: '#34d399' }}>
                {activeYearItem.topRisingSectorName} ({activeYearItem.topRisingDeltaPct >= 0 ? '+' : ''}
                {Number(activeYearItem.topRisingDeltaPct || 0).toFixed(1)}%)
              </span>
            </div>

            <div className="yearly-kpi-grid">
              <div className="kpi-mini-box">
                <div className="kpi-mini-lbl">Quy mô / GDP</div>
                <div className="kpi-mini-val" style={{ color: '#f8fafc', fontSize: 12.5 }}>
                  {formatUsdBn(activeYearItem.totalGdpOrScaleUsdBn)}
                </div>
              </div>
              <div className="kpi-mini-box">
                <div className="kpi-mini-lbl">Vốn &amp; Dòng tiền</div>
                <div className="kpi-mini-val" style={{ color: '#fbbf24', fontSize: 12.5 }}>
                  {formatUsdBn(activeYearItem.capitalInflowUsdBn)}
                </div>
              </div>
              <div className="kpi-mini-box">
                <div className="kpi-mini-lbl">Tốc độ luồng tiền</div>
                <div className="kpi-mini-val" style={{ color: '#38bdf8', fontSize: 12.5 }}>
                  {Number(activeYearItem.moneyFlowVelocityScore || 0).toFixed(0)}/100
                </div>
              </div>
              <div className="kpi-mini-box">
                <div className="kpi-mini-lbl">Nhân lực chuyển dịch</div>
                <div className="kpi-mini-val" style={{ color: '#34d399', fontSize: 12.5 }}>
                  {Number(activeYearItem.workforceShiftPct || 0).toFixed(1)}%
                </div>
              </div>
              <div className="kpi-mini-box">
                <div className="kpi-mini-lbl">Tự động hóa / AI</div>
                <div className="kpi-mini-val" style={{ color: '#c084fc', fontSize: 12.5 }}>
                  {Number(activeYearItem.aiAutomationPct || 0).toFixed(1)}%
                </div>
              </div>
            </div>

            {/* SECTOR SHARE BREAKDOWN + YOY DELTA */}
            <div style={{ marginTop: 10 }}>
              <div style={{ fontSize: 10.5, fontWeight: 700, color: '#cbd5e1', marginBottom: 6 }}>
                Cơ cấu {sectorCount} nhóm ngành &amp; Biến động so với năm trước (Δ%)
              </div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                {[...(activeYearItem.sectorShares || [])]
                  .sort((a, b) => (b.sharePct || 0) - (a.sharePct || 0))
                  .map((s) => {
                    const color = SECTOR_COLORS[s.sectorCode] || s.colorHex || '#38bdf8';
                    const delta = Number(s.deltaVsPrevYearPct || 0);
                    const yoy = Number(s.yoyGrowthPct ?? s.yoYGrowthPct ?? 0);
                    const isTopRise = s.sectorCode === activeYearItem.topRisingSectorCode;
                    const isTopDrop = s.sectorCode === activeYearItem.topDecliningSectorCode;
                    return (
                      <div
                        key={s.sectorCode}
                        className="yearly-sector-row"
                        style={onChartDrilldown ? { cursor: 'pointer' } : undefined}
                        onClick={() =>
                          onChartDrilldown?.(
                            {
                              metric: 'gdp',
                              dimension: 'sector',
                              value: s.sectorCode,
                              year: activeYearItem.year,
                              geoCode: data?.geoCode || selectedGeo?.code || 'VN',
                              scenario
                            },
                            {
                              dimension: 'sector',
                              value: s.sectorCode,
                              label: `${s.sectorName} (${activeYearItem.year})`,
                              sourceChart: 'yearly-shift-chart'
                            }
                          )
                        }
                        title={onChartDrilldown ? `Nhấn để phân rã Drilldown ngành ${s.sectorName}` : undefined}
                      >
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5 }}>
                          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5, color: '#f1f5f9', fontWeight: 600 }}>
                            <span className="yearly-legend-dot" style={{ background: color }} />
                            <span>{s.sectorName}</span>
                            {isTopRise && (
                              <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.2)', color: '#34d399' }}>
                                Tăng mạnh
                              </span>
                            )}
                            {isTopDrop && (
                              <span className="badge-tag" style={{ background: 'rgba(244,63,94,0.18)', color: '#fda4af' }}>
                                Thu hẹp
                              </span>
                            )}
                          </span>
                          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontVariantNumeric: 'tabular-nums' }}>
                            <strong style={{ color: '#f8fafc' }}>{Number(s.sharePct || 0).toFixed(1)}%</strong>
                            <span style={{ color: '#94a3b8', fontSize: 9.5 }}>
                              YoY {yoy >= 0 ? '+' : ''}
                              {yoy.toFixed(1)}%
                            </span>
                            <span
                              className="badge-tag"
                              style={{
                                background: delta >= 0 ? 'rgba(16,185,129,0.18)' : 'rgba(244,63,94,0.18)',
                                color: delta >= 0 ? '#4ade80' : '#fda4af',
                                minWidth: 42,
                                textAlign: 'center'
                              }}
                            >
                              {delta >= 0 ? '+' : ''}
                              {delta.toFixed(1)}%
                            </span>
                          </span>
                        </div>
                        <div className="yearly-bar-track">
                          <div
                            className="yearly-bar-fill"
                            style={{ width: `${Math.min(100, Math.max(2, s.sharePct || 0))}%`, background: color }}
                          />
                        </div>
                      </div>
                    );
                  })}
              </div>
            </div>
          </div>

          {/* ORG RESTRUCTURING & MONEY FLOW SUMMARY */}
          <div className="card-box" data-testid="yearly-org-shift-card">
            <div className="card-title">
              <span>Dịch chuyển Cơ cấu Tổ chức &amp; Doanh nghiệp ({activeYearItem.year})</span>
            </div>
            <div className="yearly-org-flow">
              <div className="yearly-org-box from">
                <div className="yearly-org-lbl">Mô hình tổ chức thu hẹp</div>
                <div className="yearly-org-val">{activeYearItem.orgRestructuringFrom}</div>
              </div>
              <div className="yearly-org-arrow" aria-hidden="true">
                <ArrowRightIcon />
              </div>
              <div className="yearly-org-box to">
                <div className="yearly-org-lbl">Mô hình tổ chức mở rộng</div>
                <div className="yearly-org-val">{activeYearItem.orgRestructuringTo}</div>
              </div>
            </div>
            {activeYearItem.moneyFlowSummary && (
              <div style={{ fontSize: 10.5, color: '#cbd5e1', lineHeight: 1.45, marginTop: 8 }}>
                <strong style={{ color: '#38bdf8' }}>Cơ chế luồng tiền:</strong> {activeYearItem.moneyFlowSummary}
              </div>
            )}
          </div>

          {/* NAMED WARD DESTINATIONS */}
          <div className="card-box" data-testid="yearly-named-wards-card">
            <div className="card-title">
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                <MapPinIcon />
                <span>Vốn đầu tư chỉ đích danh Xã/Phường/KCN ({activeYearItem.year})</span>
              </span>
              <span style={{ color: '#fbbf24' }}>{(activeYearItem.namedWardDestinations || []).length} điểm</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              {(activeYearItem.namedWardDestinations || []).map((dest, idx) => (
                <button
                  key={`${dest.adminCode}-${idx}`}
                  type="button"
                  data-testid={`yearly-ward-card-${idx}`}
                  className="yearly-ward-card"
                  onClick={() =>
                    onFocusAdminTarget &&
                    onFocusAdminTarget({
                      code: dest.adminCode,
                      name: dest.wardName || dest.districtName || dest.provinceName,
                      adminPath: dest.adminPath,
                      lat: dest.lat,
                      lng: dest.lng,
                      level: 4,
                      zoneTag: dest.focusSector,
                      countryCode: data?.countryCode || ''
                    })
                  }
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 8 }}>
                    <span style={{ fontSize: 11, fontWeight: 700, color: '#f8fafc', textAlign: 'left', lineHeight: 1.35 }}>
                      {dest.adminPath}
                    </span>
                    <span style={{ fontSize: 11.5, fontWeight: 800, color: '#fbbf24', flexShrink: 0 }}>
                      {formatUsdBn(dest.capitalUsdBn)}
                    </span>
                  </div>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 6, marginTop: 4, flexWrap: 'wrap' }}>
                    <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.16)', color: '#7dd3fc' }}>
                      {dest.focusSector}
                    </span>
                    <span style={{ fontSize: 10, color: '#94a3b8', textAlign: 'left' }}>{dest.anchorDriver}</span>
                  </div>
                </button>
              ))}
            </div>
          </div>

          {/* CATALYST & RISK */}
          <div className="yearly-catalyst-grid">
            <div className="card-box" style={{ borderColor: 'rgba(16,185,129,0.35)' }}>
              <div className="card-title" style={{ color: '#34d399', marginBottom: 4 }}>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                  <BoltIcon />
                  <span>Động lực bứt phá</span>
                </span>
              </div>
              <div style={{ fontSize: 10.5, color: '#d1fae5', lineHeight: 1.45 }}>{activeYearItem.yearCatalyst}</div>
            </div>

            <div className="card-box" style={{ borderColor: 'rgba(244,63,94,0.35)' }}>
              <div className="card-title" style={{ color: '#fda4af', marginBottom: 4 }}>
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                  <AlertIcon />
                  <span>Rủi ro cần né</span>
                </span>
              </div>
              <div style={{ fontSize: 10.5, color: '#ffe4e6', lineHeight: 1.45 }}>{activeYearItem.yearRisk}</div>
            </div>
          </div>
        </>
      )}

      {/* FULL 11-YEAR SUMMARY MATRIX TABLE */}
      <div className="card-box" data-testid="yearly-matrix-table-card">
        <div className="card-title">
          <span>Bảng tổng hợp Từng năm (2026 ➔ 2036)</span>
          <span style={{ color: '#94a3b8' }}>Nhấn dòng để chọn năm</span>
        </div>
        <div className="yearly-matrix-scroll">
          <table className="data-table yearly-matrix-table">
            <thead>
              <tr>
                <th>Năm</th>
                <th>Ngành tăng mạnh</th>
                <th>Ngành thu hẹp</th>
                <th>Vốn</th>
                <th>NS %</th>
                <th>Đích danh</th>
              </tr>
            </thead>
            <tbody>
              {years.map((row) => {
                const isSelected = activeYearItem?.year === row.year;
                const leadDest = row.namedWardDestinations?.[0];
                return (
                  <tr
                    key={`row-${row.year}`}
                    data-testid={`yearly-matrix-row-${row.year}`}
                    className={isSelected ? 'active-row' : ''}
                    onClick={() => setActiveYear(row.year)}
                    style={{ cursor: 'pointer' }}
                  >
                    <td style={{ fontWeight: 800, color: isSelected ? '#38bdf8' : '#f8fafc' }}>{row.year}</td>
                    <td style={{ color: '#4ade80' }}>
                      {row.topRisingSectorName} ({row.topRisingDeltaPct >= 0 ? '+' : ''}
                      {Number(row.topRisingDeltaPct || 0).toFixed(1)}%)
                    </td>
                    <td style={{ color: '#fda4af' }}>
                      {row.topDecliningSectorName} ({Number(row.topDecliningDeltaPct || 0).toFixed(1)}%)
                    </td>
                    <td style={{ fontWeight: 700, color: '#fbbf24' }}>{formatUsdBn(row.capitalInflowUsdBn)}</td>
                    <td style={{ color: '#cbd5e1' }}>{Number(row.workforceShiftPct || 0).toFixed(1)}%</td>
                    <td style={{ color: '#7dd3fc' }}>{leadDest?.wardName || leadDest?.provinceName || '—'}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
