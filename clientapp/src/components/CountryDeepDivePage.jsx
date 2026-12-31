import { useEffect, useMemo, useState } from 'react';
import { downloadMacroTableExport } from '../api';
import { useVinaPageExport } from '../vinacore-ui';
import { formatDisplayYear } from './TimelineScrubber';
import { SECTOR_COLORS } from './WindyFlowCanvas';
import SankeyConversionChart from './SankeyConversionChart';
import YearlyShiftPanel from './YearlyShiftPanel';
import ServiceSectorShiftPanel from './ServiceSectorShiftPanel';
import GeopoliticalLeadershipPanel from './GeopoliticalLeadershipPanel';
import AdminAtlasPanel from './AdminAtlasPanel';
import PaginationBar from './PaginationBar';
import ShockSimulatorPanel from './ShockSimulatorPanel';
import { CorridorsPanel, WatchlistPanel } from './WatchlistCorridorsPanel';
import YieldCurvePolicyPanel from './YieldCurvePolicyPanel';

const COUNTRY_TABS = [
  { id: 'overview', label: '1. Tổng quan & Chu kỳ Kinh tế' },
  { id: 'geopolitics', label: '2. Địa chính trị & Lãnh đạo (2026–2036)' },
  { id: 'yearly-shift', label: '3. Dịch chuyển Ngành & Dự báo 2026–2036' },
  { id: 'admin-atlas', label: '4. Bản đồ Xã/Phường & Dòng vốn' },
  { id: 'corridors', label: '5. Hành lang Thương mại & Watchlist' },
  { id: 'yield-shock', label: '6. Đường cong Lãi suất & Mô phỏng Cú sốc' }
];

const YEAR_CHOICES = [2020, 2024, 2025, 2026, 2027, 2028, 2030, 2033, 2036];

function safeHttpsUrl(url) {
  if (!url || typeof url !== 'string') return null;
  const trimmed = url.trim();
  if (!/^https:\/\//i.test(trimmed)) return null;
  try {
    const parsed = new URL(trimmed);
    return parsed.protocol === 'https:' ? parsed.href : null;
  } catch {
    return null;
  }
}

function getStatusPillStyle(statusLabel) {
  switch (statusLabel) {
    case 'Đột phá':
      return { bg: 'rgba(16,185,129,0.18)', border: 'rgba(16,185,129,0.5)', color: '#34d399' };
    case 'Tăng trưởng':
      return { bg: 'rgba(56,189,248,0.18)', border: 'rgba(56,189,248,0.5)', color: '#38bdf8' };
    case 'Tái cấu trúc':
      return { bg: 'rgba(244,63,94,0.16)', border: 'rgba(244,63,94,0.45)', color: '#fda4af' };
    default:
      return { bg: 'rgba(245,158,11,0.16)', border: 'rgba(245,158,11,0.45)', color: '#fbbf24' };
  }
}

function OverviewExportBridge({ config, deps }) {
  useVinaPageExport(config, deps);
  return null;
}

/**
 * Không gian Phân tích Quốc gia Toàn trang (1440px) — route `/country/:code`.
 * Giải phóng toàn bộ bảng dữ liệu đa cột, biểu đồ Sankey, Địa chính trị, Dịch chuyển 2026–2036,
 * Bản đồ Xã/Phường, Hành lang Thương mại, Đường cong Lãi suất & Mô phỏng Cú sốc khỏi ngăn kéo 380px.
 */
export default function CountryDeepDivePage({
  selectedGeo,
  allNodes = [],
  year,
  onYearChange,
  scenario,
  onScenarioChange,
  activeSector,
  onSelectSector,
  sectors = [],
  subIndustries = [],
  allProducts = [],
  regionDetail,
  regionIndustries,
  regionLifecycle,
  analysis,
  forecast,
  adminSummary,
  activeAdminTarget,
  yearlyShiftData,
  yearlyShiftLoading = false,
  yearlyShiftError = '',
  initialTab = 'overview',
  onTabChange,
  onSelectGeo,
  onBackToMap,
  onNavigateWorkspace,
  onSelectProduct,
  onOpenMatrixModal,
  onFocusAdminTarget,
  onClearAdminTarget,
  onOpenYearlyShiftForTarget,
  onCorridorsChanged,
  onRecomputeForecast,
  busyAction,
  onExportReport,
  exportingType,
  hasPageExport
}) {
  const [activeTab, setActiveTab] = useState(
    COUNTRY_TABS.some((t) => t.id === initialTab) ? initialTab : 'overview'
  );
  const [subFilterQuery, setSubFilterQuery] = useState('');
  const [subSectorFilter, setSubSectorFilter] = useState('ALL');
  const [subPage, setSubPage] = useState(1);
  const [subPageSize, setSubPageSize] = useState(15);

  useEffect(() => {
    if (initialTab && COUNTRY_TABS.some((t) => t.id === initialTab)) {
      setActiveTab(initialTab);
    }
  }, [initialTab]);

  useEffect(() => {
    setSubPage(1);
  }, [subFilterQuery, subSectorFilter, selectedGeo?.code]);

  const handleTabSelect = (nextTab) => {
    setActiveTab(nextTab);
    onTabChange?.(nextTab);
  };

  const quickJumpCountries = useMemo(
    () =>
      [...allNodes]
        .filter((n) => n.level === -1 || n.level === 1)
        .sort((a, b) => {
          if (a.code === 'VN') return -1;
          if (b.code === 'VN') return 1;
          if (a.code === 'US') return -1;
          if (b.code === 'US') return 1;
          if (a.code === 'CN') return -1;
          if (b.code === 'CN') return 1;
          if (a.code === 'WORLD') return -1;
          if (b.code === 'WORLD') return 1;
          return (a.name || '').localeCompare(b.name || '', 'vi');
        }),
    [allNodes]
  );

  const countrySectors = regionIndustries?.sectors || [];
  const countrySubs = useMemo(
    () =>
      (regionIndustries?.subIndustries || []).filter((s) => {
        if (subSectorFilter !== 'ALL' && s.sectorCode !== subSectorFilter) return false;
        if (subFilterQuery.trim()) {
          const q = subFilterQuery.trim().toLowerCase();
          return (
            (s.name || '').toLowerCase().includes(q) ||
            (s.sectorName || '').toLowerCase().includes(q) ||
            (s.localMaturityNote || '').toLowerCase().includes(q)
          );
        }
        return true;
      }),
    [regionIndustries, subSectorFilter, subFilterQuery]
  );

  const pagedSubs = useMemo(() => {
    const maxPage = Math.max(1, Math.ceil(countrySubs.length / subPageSize));
    const safePage = Math.min(subPage, maxPage);
    return countrySubs.slice((safePage - 1) * subPageSize, safePage * subPageSize);
  }, [countrySubs, subPage, subPageSize]);

  const countryOutbound = regionIndustries?.outboundFlows || [];
  const countryInbound = regionIndustries?.inboundFlows || [];
  const countryTransitions = regionIndustries?.transitions || [];
  const regionTopProducts = regionDetail?.topProducts || [];

  const getNodeLabel = (code) => {
    const found = allNodes.find((n) => n.code?.toUpperCase() === code?.toUpperCase());
    return found?.name || code;
  };

  const geoCode = selectedGeo?.code || 'VN';
  const geoName = regionIndustries?.region?.name || regionLifecycle?.geoName || selectedGeo?.name || geoCode;
  const totalGdpBn = Number(regionIndustries?.totalGdpBillionUsd || 0);
  const avgGrowthPct = Number(regionIndustries?.avgGrowthRatePct ?? 0);
  const conversionPct = Number(regionLifecycle?.conversionSummary?.overallConversionRatePct || 0);
  const capitalShiftedBn = Number(regionLifecycle?.conversionSummary?.capitalShiftedUsdBn || 0);
  const laborShiftedPct = Number(regionLifecycle?.conversionSummary?.laborShiftedPct || 0);
  const serviceHealth = Number(analysis?.serviceHealthScore ?? 0);
  const serviceYoY = Number(analysis?.serviceYoYGrowthPct ?? 0);

  const overviewExportConfig = useMemo(() => {
    if (activeTab !== 'overview') return null;
    const rows = countrySectors.map((s) => [
      s.sectorCode,
      s.sectorName,
      `${Number(s.sharePct || 0).toFixed(1)}%`,
      `$${Number(s.gdpBillionUsd || 0).toFixed(1)}B`,
      `${s.growthRatePct >= 0 ? '+' : ''}${Number(s.growthRatePct || 0).toFixed(1)}%`
    ]);
    return {
      title: `Hồ sơ Quốc gia Toàn diện · ${geoName} (${year})`,
      onExportExcel: () =>
        downloadMacroTableExport('xlsx', {
          title: `Phân tích Quốc gia Toàn trang — ${geoName} (${geoCode})`,
          subtitle: `GDP $${totalGdpBn.toFixed(0)}B · Tỷ lệ chuyển đổi ${conversionPct.toFixed(1)}% · Năm ${year}`,
          fileName: `country-deepdive-${geoCode.toLowerCase()}-${year}.xlsx`,
          columns: ['Mã ngành', 'Tên nhóm ngành', 'Tỷ trọng (%)', 'Quy mô GDP ($B)', 'Tăng trưởng YoY'],
          rows
        }),
      onExportPdf: () =>
        downloadMacroTableExport('pdf', {
          title: `Phân tích Quốc gia — ${geoName} (${year})`,
          subtitle: `GDP $${totalGdpBn.toFixed(0)}B · Sức khỏe Dịch vụ ${serviceHealth.toFixed(1)}/100`,
          fileName: `country-deepdive-${geoCode.toLowerCase()}-${year}.pdf`,
          columns: ['Mã', 'Nhóm ngành', 'Tỷ trọng', 'GDP ($B)', 'YoY'],
          rows
        })
    };
  }, [activeTab, countrySectors, geoName, geoCode, year, totalGdpBn, conversionPct, serviceHealth]);

  return (
    <div className="mf-fullpage-shell" data-testid="country-deepdive-page">
      {activeTab === 'overview' && (
        <OverviewExportBridge config={overviewExportConfig} deps={[overviewExportConfig]} />
      )}

      {/* STICKY FULL-PAGE EXECUTIVE HEADER */}
      <header className="mf-fullpage-header" data-testid="fullpage-header">
        <div className="mf-fp-header-inner">
          <div className="mf-fp-header-left">
            <button
              type="button"
              className="pill-btn primary mf-back-map-btn"
              data-testid="fullpage-back-to-map-btn"
              onClick={onBackToMap}
            >
              ← Quay lại Bản đồ
            </button>

            <nav className="mf-fp-breadcrumb" aria-label="Breadcrumb" data-testid="fullpage-breadcrumb">
              <button type="button" className="mf-crumb-link" onClick={onBackToMap}>
                MacroFlowAtlas
              </button>
              <span className="mf-crumb-sep">/</span>
              <span className="mf-crumb-muted">Phân tích Quốc gia</span>
              <span className="mf-crumb-sep">/</span>
              <strong className="mf-crumb-current" data-testid="fullpage-country-title">
                {geoName} ({geoCode})
              </strong>
            </nav>
          </div>

          <div className="mf-fp-header-right">
            <select
              data-testid="fullpage-country-select"
              className="atlas-select mf-fp-select"
              value={quickJumpCountries.some((c) => c.code === geoCode) ? geoCode : ''}
              onChange={(e) => {
                if (e.target.value) onSelectGeo?.(e.target.value);
              }}
              aria-label="Chọn quốc gia phân tích"
            >
              {quickJumpCountries.length === 0 && <option value="">-- Đang tải quốc gia --</option>}
              {quickJumpCountries.map((c) => (
                <option key={`fp-geo-${c.code}`} value={c.code}>
                  {c.name} ({c.code})
                </option>
              ))}
            </select>

            <select
              data-testid="fullpage-year-select"
              className="atlas-select mf-fp-select-sm"
              value={YEAR_CHOICES.includes(year) ? year : 2026}
              onChange={(e) => onYearChange?.(Number(e.target.value))}
              aria-label="Chọn năm phân tích"
            >
              {YEAR_CHOICES.map((y) => (
                <option key={`fp-yr-${y}`} value={y}>
                  Năm {y}
                </option>
              ))}
            </select>

            <div className="mf-fp-quick-links">
              <button
                type="button"
                className="pill-btn"
                onClick={() => onNavigateWorkspace?.('yearly-shift')}
                title="Mở Không gian Dự báo 2026–2036"
              >
                Dự báo 26–36
              </button>
              <button
                type="button"
                className="pill-btn"
                onClick={() => onNavigateWorkspace?.('compare')}
                title="Mở So sánh Đa Quốc gia"
              >
                So sánh
              </button>
              <button
                type="button"
                className="pill-btn"
                onClick={() => onNavigateWorkspace?.('screener')}
                title="Mở Bộ lọc Screener Toàn cầu"
              >
                Screener
              </button>
              <button
                type="button"
                className="pill-btn"
                onClick={onOpenMatrixModal}
                title="Mở Ma trận 46 Quốc gia"
              >
                📊 46 QG
              </button>
            </div>

            {hasPageExport && (
              <div className="mf-fp-export-group">
                <button
                  type="button"
                  className="pill-btn"
                  disabled={!!exportingType}
                  onClick={() => onExportReport?.('xlsx')}
                >
                  {exportingType === 'xlsx' ? '...' : 'Excel'}
                </button>
                <button
                  type="button"
                  className="pill-btn"
                  disabled={!!exportingType}
                  onClick={() => onExportReport?.('pdf')}
                >
                  {exportingType === 'pdf' ? '...' : 'PDF'}
                </button>
              </div>
            )}
          </div>
        </div>
      </header>

      {/* MAIN 1440PX ANALYTICAL CONTAINER */}
      <main className="mf-fullpage-main">
        {/* HERO SUMMARY + 4 MACRO KPI CARDS */}
        <section className="mf-fp-hero" data-testid="fullpage-kpi-section">
          <div className="mf-fp-hero-top">
            <div>
              <div className="mf-fp-kicker">PHÂN TÍCH VĨ MÔ &amp; DÒNG VỐN CHUYÊN SÂU · MỐC {formatDisplayYear(year)}</div>
              <h1 className="mf-fp-title">
                {geoName} <span className="mf-fp-code-pill">{geoCode}</span>
              </h1>
              <p className="mf-fp-subtitle">
                {regionIndustries?.region?.summary ||
                  regionLifecycle?.conversionSummary?.dominantShiftHeadlineVi ||
                  selectedGeo?.summary ||
                  'Hồ sơ phân tích toàn diện cấu trúc ngành, dịch chuyển dòng vốn, địa chính trị và rủi ro vĩ mô 2026–2036.'}
              </p>
            </div>
            <div className="mf-fp-scenario-bar">
              {[
                { id: 'baseline', label: 'Kịch bản Cơ sở' },
                { id: 'optimistic', label: 'Tích cực' },
                { id: 'stress', label: 'Căng thẳng' }
              ].map((sc) => (
                <button
                  key={sc.id}
                  type="button"
                  className={`era-btn ${scenario === sc.id ? 'active' : ''}`}
                  onClick={() => onScenarioChange?.(sc.id)}
                >
                  {sc.label}
                </button>
              ))}
            </div>
          </div>

          <div className="mf-fp-kpi-grid-4" data-testid="country-kpi-grid-4">
            <div className="mf-fp-kpi-card accent-sky">
              <div className="mf-fp-kpi-lbl">Tổng GDP ({regionIndustries?.year || year})</div>
              <div className="mf-fp-kpi-val">
                ${totalGdpBn.toLocaleString('en-US', { maximumFractionDigits: 0 })}B
              </div>
              <div className="mf-fp-kpi-sub" style={{ color: avgGrowthPct >= 0 ? '#4ade80' : '#fda4af' }}>
                Tăng trưởng bình quân: {avgGrowthPct >= 0 ? '+' : ''}
                {avgGrowthPct.toFixed(1)}% YoY
              </div>
            </div>

            <div className="mf-fp-kpi-card accent-emerald">
              <div className="mf-fp-kpi-lbl">Chuyển đổi Cơ cấu &amp; Vốn dịch chuyển</div>
              <div className="mf-fp-kpi-val" style={{ color: '#34d399' }}>
                {conversionPct.toFixed(1)}%
              </div>
              <div className="mf-fp-kpi-sub">
                Vốn dịch chuyển: <strong style={{ color: '#fbbf24' }}>${capitalShiftedBn.toLocaleString('en-US', { maximumFractionDigits: 1 })}B</strong> · Nhân lực {laborShiftedPct.toFixed(1)}%
              </div>
            </div>

            <div className="mf-fp-kpi-card accent-purple">
              <div className="mf-fp-kpi-lbl">Sức khỏe Ngành Dịch vụ</div>
              <div className="mf-fp-kpi-val" style={{ color: '#c084fc' }}>
                {serviceHealth.toFixed(1)} <span style={{ fontSize: 14, color: '#94a3b8' }}>/ 100</span>
              </div>
              <div className="mf-fp-kpi-sub">
                YoY <strong style={{ color: serviceYoY >= 0 ? '#4ade80' : '#fda4af' }}>{serviceYoY >= 0 ? '+' : ''}{serviceYoY.toFixed(2)}%</strong> · Quy mô ${(analysis?.serviceGdpBillionUsd ?? 0).toFixed(1)}B
              </div>
            </div>

            <div className="mf-fp-kpi-card accent-amber">
              <div className="mf-fp-kpi-lbl">Quy mô Thị trường &amp; Chuỗi Giá trị</div>
              <div className="mf-fp-kpi-val" style={{ color: '#fbbf24' }}>
                {selectedGeo?.population
                  ? selectedGeo.population >= 1_000_000_000
                    ? `${(selectedGeo.population / 1_000_000_000).toFixed(2)}B`
                    : `${(selectedGeo.population / 1_000_000).toFixed(1)}M`
                  : '—'}
              </div>
              <div className="mf-fp-kpi-sub">
                Tiền tệ: <strong>{selectedGeo?.currencyCode || 'USD'}</strong> · {regionTopProducts.length} SP chủ lực · {countryOutbound.length + countryInbound.length} hành lang
              </div>
            </div>
          </div>
        </section>

        {/* 6 FULL-WIDTH ANALYTICAL TABS */}
        <nav className="mf-fp-tabs-bar" role="tablist" aria-label="6 phân hệ phân tích quốc gia" data-testid="country-deepdive-tabs">
          {COUNTRY_TABS.map((tab) => (
            <button
              key={tab.id}
              type="button"
              role="tab"
              aria-selected={activeTab === tab.id}
              data-testid={`country-tab-${tab.id}`}
              className={`mf-fp-tab-btn ${activeTab === tab.id ? 'active' : ''}`}
              onClick={() => handleTabSelect(tab.id)}
            >
              {tab.label}
            </button>
          ))}
        </nav>

        {selectedGeo?.code==='VN' && <a className="pill-btn" style={{display:'inline-flex',alignItems:'center',minHeight:44,gap:8}} href="/country/VN?tab=vhlss-source-review" data-testid="country-vhlss-source-review-link">Xem nguồn nghiên cứu dịch chuyển ngành · VHLSS 2012 ↗</a>}

        {/* TAB CONTENT HOST (FULL 1440PX WIDTH) */}
        <div className="mf-fullpage-canvas" data-testid={`country-panel-${activeTab}`}>
          {/* TAB 1: TỔNG QUAN & CHU KỲ KINH TẾ */}
          {activeTab === 'overview' && (
            <div className="mf-fp-stack">
              <div className="mf-fp-grid-2-wide">
                {/* Left: Sankey + 9 Sector Share Breakdown */}
                <div className="mf-fp-stack">
                  <div className="card-box">
                    <div className="card-title">
                      <span>Sankey Chuyển đổi Vốn &amp; Cơ cấu Ngành ({geoName})</span>
                      <span style={{ color: '#38bdf8' }}>{regionLifecycle?.sankeyLinks?.length || 0} luồng dịch chuyển</span>
                    </div>
                    <SankeyConversionChart
                      links={regionLifecycle?.sankeyLinks || []}
                      geoName={geoName}
                    />
                  </div>

                  <div className="card-box">
                    <div className="card-title">
                      <span>Cơ cấu {countrySectors.length || sectors.length || 9} Nhóm ngành Kinh tế (%)</span>
                      <span style={{ color: '#38bdf8' }}>Tổng GDP ${totalGdpBn.toLocaleString('en-US', { maximumFractionDigits: 0 })}B</span>
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                      {countrySectors.map((sec) => (
                        <div key={sec.sectorCode}>
                          <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12.5, marginBottom: 4 }}>
                            <span style={{ color: '#f1f5f9', fontWeight: 600, display: 'inline-flex', alignItems: 'center', gap: 7 }}>
                              <span className="sector-chip-dot" style={{ background: sec.colorHex }} />
                              {sec.sectorName}
                            </span>
                            <span style={{ display: 'inline-flex', gap: 10, alignItems: 'center' }}>
                              <strong style={{ color: '#f8fafc' }}>{sec.sharePct.toFixed(1)}%</strong>
                              <span style={{ color: '#94a3b8', fontSize: 11.5 }}>
                                ${sec.gdpBillionUsd.toLocaleString('en-US', { maximumFractionDigits: 0 })}B
                              </span>
                              <span
                                className="badge-tag"
                                style={{
                                  background: sec.growthRatePct >= 0 ? 'rgba(34,197,94,0.16)' : 'rgba(244,63,94,0.16)',
                                  color: sec.growthRatePct >= 0 ? '#4ade80' : '#fda4af'
                                }}
                              >
                                {sec.growthRatePct >= 0 ? '+' : ''}
                                {sec.growthRatePct.toFixed(1)}%
                              </span>
                            </span>
                          </div>
                          <div style={{ height: 7, background: 'rgba(148,163,184,0.14)', borderRadius: 99, overflow: 'hidden' }}>
                            <div style={{ width: `${Math.min(100, sec.sharePct * 2.1)}%`, height: '100%', background: sec.colorHex, borderRadius: 99 }} />
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>

                {/* Right: 4-Stage Lifecycle Matrix (2x2 Grid) */}
                <div className="mf-fp-grid-2">
                  <div className="card-box" style={{ borderColor: 'rgba(16,185,129,0.38)' }}>
                    <div className="card-title">
                      <span style={{ color: '#34d399' }}>🟢 ĐANG LÊN MẠNH · 2024–2026</span>
                      <span style={{ color: '#34d399' }}>{regionLifecycle?.rising?.length || 0} ngành</span>
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                      {(regionLifecycle?.rising || []).map((item, idx) => (
                        <div key={`fp-ris-${idx}`} className="lifecycle-item-card rising">
                          <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                            <strong style={{ color: '#f8fafc', fontSize: 12.5 }}>{item.name}</strong>
                            <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.2)', color: '#34d399', flexShrink: 0 }}>
                              +{Number(item.growthPct || 0).toFixed(1)}%
                            </span>
                          </div>
                          <div style={{ display: 'flex', gap: 12, fontSize: 11.5, color: '#cbd5e1', marginTop: 4, flexWrap: 'wrap' }}>
                            <span>Tỷ trọng: <strong style={{ color: '#38bdf8' }}>{item.sharePct}%</strong></span>
                            <span>Hút vốn: <strong style={{ color: '#34d399' }}>{item.inflowConversionPct}%</strong></span>
                            <span>Biên LN: <strong style={{ color: '#fbbf24' }}>{item.grossMarginPct}%</strong></span>
                          </div>
                          <p style={{ fontSize: 11.5, color: '#94a3b8', margin: '4px 0 0', lineHeight: 1.45 }}>{item.reasonVi}</p>
                        </div>
                      ))}
                    </div>
                  </div>

                  <div className="card-box" style={{ borderColor: 'rgba(168,85,247,0.38)' }}>
                    <div className="card-title">
                      <span style={{ color: '#d8b4fe' }}>🚀 SÓNG MỚI · 2027–2036</span>
                      <span style={{ color: '#d8b4fe' }}>{regionLifecycle?.emerging?.length || 0} ngành</span>
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                      {(regionLifecycle?.emerging || []).map((item, idx) => (
                        <div key={`fp-emg-${idx}`} className="lifecycle-item-card emerging">
                          <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                            <strong style={{ color: '#f8fafc', fontSize: 12.5 }}>{item.name}</strong>
                            <span className="badge-tag" style={{ background: 'rgba(168,85,247,0.24)', color: '#e9d5ff', flexShrink: 0 }}>
                              +{item.projectedCagrPct}% CAGR
                            </span>
                          </div>
                          <div style={{ display: 'flex', gap: 12, fontSize: 11.5, color: '#cbd5e1', marginTop: 4, flexWrap: 'wrap' }}>
                            <span>XS bứt phá: <strong style={{ color: '#d8b4fe' }}>{item.breakoutProbabilityPct}%</strong></span>
                            <span>Vốn: <strong style={{ color: '#fbbf24' }}>{item.capitalTier}</strong></span>
                          </div>
                          <p style={{ fontSize: 11.5, color: '#cbd5e1', margin: '4px 0 0', lineHeight: 1.45 }}>{item.actionableOpportunityVi}</p>
                        </div>
                      ))}
                    </div>
                  </div>

                  <div className="card-box" style={{ borderColor: 'rgba(56,189,248,0.34)' }}>
                    <div className="card-title">
                      <span style={{ color: '#7dd3fc' }}>🔵 BÃO HÒA CHU KỲ</span>
                      <span style={{ color: '#7dd3fc' }}>{regionLifecycle?.matured?.length || 0} ngành</span>
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                      {(regionLifecycle?.matured || []).map((item, idx) => (
                        <div key={`fp-mat-${idx}`} className="lifecycle-item-card matured">
                          <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                            <strong style={{ color: '#f8fafc', fontSize: 12.5 }}>{item.name}</strong>
                            <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.18)', color: '#7dd3fc', flexShrink: 0 }}>
                              Chuyển {item.outflowConversionPct}%
                            </span>
                          </div>
                          <div style={{ fontSize: 11.5, color: '#86efac', marginTop: 4 }}>
                            <strong>Nhường chỗ cho:</strong> {item.replacedBy}
                          </div>
                          <p style={{ fontSize: 11.5, color: '#94a3b8', margin: '3px 0 0', lineHeight: 1.45 }}>{item.reasonVi}</p>
                        </div>
                      ))}
                    </div>
                  </div>

                  <div className="card-box" style={{ borderColor: 'rgba(244,63,94,0.36)' }}>
                    <div className="card-title">
                      <span style={{ color: '#fda4af' }}>🔴 THU HẸP / BỊ THAY THẾ</span>
                      <span style={{ color: '#fda4af' }}>{regionLifecycle?.declining?.length || 0} ngành</span>
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                      {(regionLifecycle?.declining || []).map((item, idx) => (
                        <div key={`fp-dec-${idx}`} className="lifecycle-item-card declining">
                          <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                            <strong style={{ color: '#f8fafc', fontSize: 12.5 }}>{item.name}</strong>
                            <span className="badge-tag" style={{ background: 'rgba(244,63,94,0.2)', color: '#fda4af', flexShrink: 0 }}>
                              {Number(item.declineRatePct || 0).toFixed(1)}%
                            </span>
                          </div>
                          <div style={{ fontSize: 11.5, color: '#cbd5e1', marginTop: 4 }}>
                            Hấp thụ bởi <strong style={{ color: '#34d399' }}>{item.absorbedBy} ({item.absorptionRatePct}%)</strong>
                          </div>
                          <p style={{ fontSize: 11.5, color: '#94a3b8', margin: '3px 0 0', lineHeight: 1.45 }}>{item.reasonVi}</p>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>
              </div>

              {/* FULL-WIDTH MULTI-COLUMN TABLE: 45 SUB-INDUSTRIES */}
              <div className="card-box" data-testid="fullpage-subindustries-card">
                <div className="card-title" style={{ flexWrap: 'wrap' }}>
                  <span>Bảng Phân tích {regionIndustries?.subIndustries?.length || subIndustries.length || 45} Ngành con tại {geoName}</span>
                  <div style={{ display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
                    <input
                      className="atlas-input"
                      style={{ width: 220 }}
                      placeholder="Tìm ngành con, xu hướng..."
                      value={subFilterQuery}
                      onChange={(e) => setSubFilterQuery(e.target.value)}
                    />
                    <select
                      className="atlas-select"
                      style={{ width: 190 }}
                      value={subSectorFilter}
                      onChange={(e) => setSubSectorFilter(e.target.value)}
                    >
                      <option value="ALL">Tất cả {sectors.length || 9} nhóm ngành</option>
                      {sectors.map((s) => (
                        <option key={`fp-subsec-${s.code}`} value={s.code}>
                          {s.name}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                <div className="table-wrap">
                  <table className="data-table mf-fp-table" data-testid="fullpage-subindustries-table">
                    <thead>
                      <tr>
                        <th>Ngành con</th>
                        <th>Nhóm ngành</th>
                        <th>Tỷ trọng</th>
                        <th>Tăng trưởng YoY</th>
                        <th>Điểm ĐT</th>
                        <th>Trạng thái</th>
                        <th>Nhận định địa bàn</th>
                      </tr>
                    </thead>
                    <tbody>
                      {pagedSubs.map((sub) => {
                        const st = getStatusPillStyle(sub.statusLabel);
                        return (
                          <tr key={sub.code}>
                            <td style={{ fontWeight: 700, color: '#f8fafc' }}>
                              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7 }}>
                                <span className="sector-chip-dot" style={{ background: sub.colorHex }} />
                                {sub.name}
                              </span>
                            </td>
                            <td style={{ color: '#cbd5e1' }}>{sub.sectorName}</td>
                            <td style={{ color: '#38bdf8', fontWeight: 700 }}>{Number(sub.sharePct || 0).toFixed(1)}%</td>
                            <td style={{ color: sub.growthRatePct >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700 }}>
                              {sub.growthRatePct >= 0 ? '+' : ''}
                              {Number(sub.growthRatePct || 0).toFixed(1)}%
                            </td>
                            <td style={{ color: '#fbbf24', fontWeight: 700 }}>{sub.investmentScore}đ</td>
                            <td>
                              <span className="badge-tag" style={{ background: st.bg, border: `1px solid ${st.border}`, color: st.color }}>
                                {sub.statusLabel}
                              </span>
                            </td>
                            <td style={{ color: '#94a3b8', maxWidth: 380 }}>{sub.localMaturityNote}</td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>

                <PaginationBar
                  page={subPage}
                  pageSize={subPageSize}
                  totalCount={countrySubs.length}
                  onPageChange={setSubPage}
                  onPageSizeChange={setSubPageSize}
                  unit="ngành con"
                />
              </div>

              {/* BOTTOM 2-COLUMN: TOP PRODUCTS + TRADE CORRIDORS & TRANSITIONS */}
              <div className="mf-fp-grid-2">
                <div className="card-box">
                  <div className="card-title">
                    <span>Sản phẩm Chủ lực tại {geoName} ({regionTopProducts.length})</span>
                    <button type="button" className="region-chip-btn" onClick={() => onNavigateWorkspace?.('screener')}>
                      Mở Screener ↗
                    </button>
                  </div>
                  <div className="table-wrap">
                    <table className="data-table mf-fp-table">
                      <thead>
                        <tr>
                          <th>Sản phẩm</th>
                          <th>Ngành</th>
                          <th>Quy mô</th>
                          <th>Biên LN</th>
                          <th>CAGR 26–36</th>
                        </tr>
                      </thead>
                      <tbody>
                        {(regionTopProducts.length > 0 ? regionTopProducts : allProducts.slice(0, 8)).slice(0, 10).map((p) => (
                          <tr
                            key={`fp-prod-${p.code}`}
                            style={{ cursor: 'pointer' }}
                            onClick={() => onSelectProduct?.(p)}
                          >
                            <td style={{ fontWeight: 700, color: '#f8fafc' }}>{p.nameVi}</td>
                            <td style={{ color: '#94a3b8' }}>{p.sectorCode}</td>
                            <td style={{ color: '#e2e8f0' }}>${p.marketSizeUsdBn}B</td>
                            <td style={{ color: '#38bdf8' }}>{p.grossMarginPct}%</td>
                            <td style={{ color: '#4ade80', fontWeight: 700 }}>+{p.cagr2026To2036Pct}%</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>

                <div className="card-box">
                  <div className="card-title">
                    <span>Luồng Xuất / Nhập &amp; Dịch chuyển Trọng điểm</span>
                    <span style={{ color: '#fbbf24' }}>{countryOutbound.length} đi · {countryInbound.length} vào</span>
                  </div>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                    {[...countryOutbound.slice(0, 4), ...countryInbound.slice(0, 4)].map((f) => {
                      const isOut = f.sourceGeoCode?.toUpperCase() === geoCode.toUpperCase();
                      const partner = isOut ? f.targetGeoCode : f.sourceGeoCode;
                      return (
                        <button
                          key={`fp-flow-${f.id}`}
                          type="button"
                          className="region-prod-row"
                          onClick={() => partner && onSelectGeo?.(partner)}
                        >
                          <div style={{ textAlign: 'left' }}>
                            <div style={{ fontSize: 12.5, fontWeight: 700, color: '#f8fafc' }}>
                              {isOut ? '🟠' : '🟢'} {getNodeLabel(f.sourceGeoCode)} ➔ {getNodeLabel(f.targetGeoCode)}
                            </div>
                            <div style={{ fontSize: 11, color: '#94a3b8' }}>{f.directionLabel}</div>
                          </div>
                          <span style={{ fontSize: 12.5, fontWeight: 800, color: isOut ? '#f59e0b' : '#10b981', flexShrink: 0 }}>
                            ${Number(f.volumeBillionUsd || 0).toFixed(0)}B
                          </span>
                        </button>
                      );
                    })}
                    {countryTransitions.slice(0, 2).map((t) => (
                      <div key={`fp-tr-${t.id}`} style={{ padding: '8px 10px', borderRadius: 8, background: 'rgba(6,11,20,0.65)', border: '1px solid rgba(148,163,184,0.16)', fontSize: 11.5 }}>
                        <strong style={{ color: '#fda4af' }}>{t.fromIndustryName}</strong>
                        <span style={{ color: '#94a3b8' }}> ➔ </span>
                        <strong style={{ color: '#86efac' }}>{t.toIndustryName}</strong>
                        <span style={{ color: '#38bdf8', marginLeft: 8 }}>({formatDisplayYear(t.fromYear)}–{formatDisplayYear(t.toYear)})</span>
                        {safeHttpsUrl(t.evidenceUrl) && (
                          <a href={safeHttpsUrl(t.evidenceUrl)} target="_blank" rel="noopener noreferrer" style={{ marginLeft: 8, color: '#38bdf8', fontWeight: 700, textDecoration: 'none' }}>
                            Nguồn ↗
                          </a>
                        )}
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            </div>
          )}

          {/* TAB 2: ĐỊA CHÍNH TRỊ & LÃNH ĐẠO (2026–2036) */}
          {activeTab === 'geopolitics' && (
            <div className="mf-fp-wide-panel mf-fp-geopolitics">
              <GeopoliticalLeadershipPanel
                year={year}
                onYearChange={onYearChange}
                selectedGeoCode={geoCode}
                onSelectGeo={onSelectGeo}
              />
            </div>
          )}

          {/* TAB 3: DỊCH CHUYỂN NGÀNH & DỰ BÁO 2026–2036 */}
          {activeTab === 'yearly-shift' && (
            <div className="mf-fp-stack mf-fp-yearly">
              <YearlyShiftPanel
                data={yearlyShiftData}
                loading={yearlyShiftLoading}
                error={yearlyShiftError}
                scenario={scenario}
                onScenarioChange={onScenarioChange}
                timelineYear={year}
                onYearChange={onYearChange}
                serviceSubSectorShifts={analysis?.serviceSubSectorShifts}
                onSelectServiceSector={() => onSelectSector?.('SERVICES')}
                onFocusAdminTarget={onFocusAdminTarget}
                selectedGeo={selectedGeo}
                activeAdminTarget={activeAdminTarget}
                onClearAdminTarget={onClearAdminTarget}
              />

              {forecast?.points?.length > 0 && (
                <div className="card-box">
                  <div className="card-title">
                    <span>Bảng Dự báo Kịch bản P10 / P50 / P90 ({forecast.sectorName || activeSector})</span>
                    <button
                      type="button"
                      className="pill-btn primary"
                      disabled={busyAction === 'recompute'}
                      onClick={onRecomputeForecast}
                    >
                      {busyAction === 'recompute' ? 'Đang tính...' : '↻ Tính lại & Lưu DB'}
                    </button>
                  </div>
                  <div className="table-wrap">
                    <table className="data-table mf-fp-table">
                      <thead>
                        <tr>
                          <th>Năm</th>
                          <th>Loại</th>
                          <th>P10 (Thận trọng)</th>
                          <th>P50 (Cơ sở)</th>
                          <th>P90 (Đột phá)</th>
                          <th>Tăng trưởng YoY</th>
                          <th>Quy mô GDP ($B)</th>
                        </tr>
                      </thead>
                      <tbody>
                        {forecast.points.filter((p) => p.isForecast).map((p) => (
                          <tr key={`fc-${p.year}`}>
                            <td style={{ fontWeight: 800, color: '#d8b4fe' }}>{p.year}</td>
                            <td style={{ color: '#94a3b8' }}>Dự báo</td>
                            <td>{Number(p.p10 || 0).toFixed(1)}</td>
                            <td style={{ fontWeight: 700, color: '#f8fafc' }}>{Number(p.p50 || 0).toFixed(1)}</td>
                            <td style={{ color: '#38bdf8' }}>{Number(p.p90 || 0).toFixed(1)}</td>
                            <td style={{ color: p.growthRatePct >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700 }}>
                              {p.growthRatePct >= 0 ? '+' : ''}
                              {Number(p.growthRatePct || 0).toFixed(2)}%
                            </td>
                            <td style={{ color: '#fbbf24', fontWeight: 700 }}>${Number(p.gdpBillionUsd || 0).toFixed(1)}B</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
            </div>
          )}

          {/* TAB 4: BẢN ĐỒ XÃ/PHƯỜNG & DÒNG VỐN */}
          {activeTab === 'admin-atlas' && (
            <div className="mf-fp-wide-panel mf-fp-admin">
              <AdminAtlasPanel
                adminSummary={adminSummary}
                allNodes={allNodes}
                selectedGeo={selectedGeo}
                year={year}
                activeAdminTarget={activeAdminTarget}
                yearlyShiftData={yearlyShiftData}
                yearlyShiftLoading={yearlyShiftLoading}
                onSelectAdminLocation={(target) => onFocusAdminTarget?.(target, { switchToYearly: false })}
                onOpenYearlyShiftForTarget={(target) => {
                  onOpenYearlyShiftForTarget?.(target);
                  handleTabSelect('yearly-shift');
                }}
              />
            </div>
          )}

          {/* TAB 5: HÀNH LANG THƯƠNG MẠI & WATCHLIST */}
          {activeTab === 'corridors' && (
            <div className="mf-fp-grid-2-wide mf-fp-corridors">
              <CorridorsPanel sectors={sectors} year={year} onCorridorsChanged={onCorridorsChanged} />
              <WatchlistPanel />
            </div>
          )}

          {/* TAB 6: ĐƯỜNG CONG LÃI SUẤT & MÔ PHỎNG CÚ SỐC */}
          {activeTab === 'yield-shock' && (
            <div className="mf-fp-grid-2-wide mf-fp-yield-shock">
              <YieldCurvePolicyPanel onSelectGeo={onSelectGeo} />
              <ShockSimulatorPanel selectedGeoCode={geoCode} year={year} />
            </div>
          )}
        </div>
      </main>
    </div>
  );
}
