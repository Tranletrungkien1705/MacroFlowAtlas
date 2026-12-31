import { useEffect, useMemo, useState } from 'react';
import {
  downloadMacroTableExport,
  fetchRegionDetail,
  fetchSectorMetrics,
  fetchServiceAnalysis
} from '../api';
import { useVinaPageExport } from '../vinacore-ui';
import { formatDisplayYear } from './TimelineScrubber';
import { getVerdictStyle } from './ProductDock';
import { SECTOR_COLORS } from './WindyFlowCanvas';
import YearlyShiftPanel from './YearlyShiftPanel';
import ServiceSectorShiftPanel from './ServiceSectorShiftPanel';
import GeopoliticalLeadershipPanel from './GeopoliticalLeadershipPanel';
import AdminAtlasPanel from './AdminAtlasPanel';
import PaginationBar from './PaginationBar';
import ShockSimulatorPanel from './ShockSimulatorPanel';
import { CorridorsPanel, WatchlistPanel } from './WatchlistCorridorsPanel';
import YieldCurvePolicyPanel from './YieldCurvePolicyPanel';
import PulseSubscriptionsPage from './PulseSubscriptionsPage';
import CrossFilterBreadcrumb from './CrossFilterBreadcrumb';
import SaveViewPopover from './SaveViewPopover';
import ShareSnapshotModal from './ShareSnapshotModal';
import DrilldownDrawer from './DrilldownDrawer';
import NsoReleaseCalendarPanel from './NsoReleaseCalendarPanel';

export const WORKSPACE_CATALOG = [
  { id: 'yearly-shift', path: '/yearly-shift', group: 'Dự báo & Cấu trúc', icon: '📈', title: 'Dự báo Dịch chuyển 2026–2036', shortLabel: 'Dự báo 26–36' },
  { id: 'admin-atlas', path: '/admin-atlas', group: 'Dự báo & Cấu trúc', icon: '🗺️', title: 'Bản đồ Xã/Phường & Đích vốn', shortLabel: 'Xã/Phường & Vốn' },
  { id: 'geopolitics', path: '/workspace/geopolitics', group: 'Địa chính trị & Rủi ro', icon: '🏛️', title: 'Địa chính trị & Lãnh đạo 2036', shortLabel: 'Địa chính trị' },
  { id: 'simulator', path: '/simulator', group: 'Địa chính trị & Rủi ro', icon: '⚡', title: 'Mô phỏng Cú sốc Vĩ mô & CBAM', shortLabel: 'Mô phỏng Cú sốc' },
  { id: 'yield-policy', path: '/workspace/yield-policy', group: 'Dòng tiền & Lãi suất', icon: '🏦', title: 'Đường cong Lãi suất & NHTW', shortLabel: 'Lãi suất NHTW' },
  { id: 'corridors', path: '/workspace/corridors', group: 'Dòng tiền & Lãi suất', icon: '🌐', title: 'Hành lang Thương mại & Dòng vốn', shortLabel: 'Hành lang TM' },
  { id: 'watchlist', path: '/workspace/watchlist', group: 'Dòng tiền & Lãi suất', icon: '🔔', title: 'Watchlist & Cảnh báo Ngưỡng SLA', shortLabel: 'Watchlist SLA' },
  { id: 'pulses', path: '/workspace/pulses', group: 'Phân tích & Rủi ro', icon: '📬', title: 'BI Pulse Định kỳ & Cảnh báo Ngưỡng', shortLabel: 'BI Pulse' },
  { id: 'compare', path: '/compare', group: 'Phân tích Đa chiều', icon: '⚖️', title: 'So sánh Đa Quốc gia & Thời kỳ', shortLabel: 'So sánh QG' },
  { id: 'screener', path: '/screener', group: 'Phân tích Đa chiều', icon: '🔎', title: 'Screener Cơ hội Đầu tư Toàn cầu', shortLabel: 'Screener SP' },
  { id: 'realtime', path: '/workspace/realtime', group: 'Dữ liệu Trực tiếp', icon: '📡', title: 'Realtime FX, Crypto & Tin Thế giới', shortLabel: 'Realtime Live' },
  { id: 'products', path: '/workspace/products', group: 'Phân tích Đa chiều', icon: '📦', title: 'Danh mục 92 Sản phẩm & Chuỗi Giá trị', shortLabel: '92 Sản phẩm' },
  { id: 'services', path: '/workspace/services', group: 'Dự báo & Cấu trúc', icon: '🧭', title: 'Sức khỏe Dịch vụ & Cố vấn Đầu tư', shortLabel: 'Dịch vụ 26–36' },
  { id: 'transitions', path: '/workspace/transitions', group: 'Phân tích Đa chiều', icon: '🔄', title: 'Chuyển đổi & Thay thế Ngành Lịch sử', shortLabel: 'Chuyển đổi ngành' },
  { id: 'forecast', path: '/workspace/forecast', group: 'Dự báo & Cấu trúc', icon: '🎯', title: 'Dự báo Kịch bản P10 / P50 / P90', shortLabel: 'Dự báo 2036' },
  { id: 'knowledge', path: '/workspace/knowledge', group: 'Kho Tri thức', icon: '📚', title: 'Kho Tri thức Địa kinh tế Toàn văn', shortLabel: 'Kho Tri thức' },
  { id: 'scanner', path: '/workspace/scanner', group: 'Kho Tri thức', icon: '🤖', title: 'World Bank Auto-Scan & Luồng DB', shortLabel: 'Auto-Scan' }
];

const CHILD_EXPORT_PANELS = new Set([
  'yearly-shift',
  'admin-atlas',
  'geopolitics',
  'simulator',
  'yield-policy',
  'corridors',
  'watchlist',
  'pulses'
]);

function escapeCsvCell(val) {
  let s = String(val ?? '');
  if (typeof val !== 'number' && (/^[=+\-@\t\r]/.test(s) || /^[\t\r ]*[=+\-@]/.test(s))) {
    s = `'${s}`;
  }
  return `"${s.replace(/"/g, '""')}"`;
}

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

function WorkspaceExportBridge({ config, deps }) {
  useVinaPageExport(config, deps);
  return null;
}

/**
 * Không gian Phân tích Toàn trang (1440px) — host cho `/workspace/:panel`, `/yearly-shift`, `/admin-atlas`,
 * `/simulator`, `/compare`, `/screener`, `/geopolitics`, `/corridors`, `/watchlist`, `/yield-policy`...
 */
export default function AnalyticsWorkspacePage({
  activePanel = 'yearly-shift',
  onSelectPanel,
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
  selectedProduct,
  onSelectProduct,
  analysis,
  forecast,
  investmentAdvice,
  transitions = [],
  dossierResponse,
  knowledgeFilters,
  onKnowledgeFiltersChange,
  realtimeSnapshot,
  signalRConnected = false,
  onRefreshRealtime,
  scannerLogs = [],
  scannerStatus,
  adminSummary,
  activeAdminTarget,
  yearlyShiftData,
  yearlyShiftLoading = false,
  yearlyShiftError = '',
  onSelectGeo,
  onOpenCountryDeepDive,
  onBackToMap,
  onOpenMatrixModal,
  onFocusAdminTarget,
  onClearAdminTarget,
  onOpenYearlyShiftForTarget,
  onCorridorsChanged,
  onSyncWorldBank,
  onRecomputeForecast,
  onReloadKnowledgePacks,
  busyAction,
  onExportReport,
  exportingType,
  hasPageExport
}) {
  const normalizedPanel = activePanel === 'shock-sim' ? 'simulator' : activePanel;
  const currentMeta = WORKSPACE_CATALOG.find((w) => w.id === normalizedPanel) || WORKSPACE_CATALOG[0];

  // Compare workspace state
  const [compareMode, setCompareMode] = useState('regions');
  const [leftGeo, setLeftGeo] = useState(selectedGeo?.code && selectedGeo.code !== 'WORLD' ? selectedGeo.code : 'VN');
  const [rightGeo, setRightGeo] = useState('US');
  const [leftYear, setLeftYear] = useState(2026);
  const [rightYear, setRightYear] = useState(2036);
  const [compareData, setCompareData] = useState(null);
  const [compareLoading, setCompareLoading] = useState(false);

  // Screener workspace state
  const [screenerQuery, setScreenerQuery] = useState('');
  const [screenerMinCagr, setScreenerMinCagr] = useState(8);
  const [screenerMinMargin, setScreenerMinMargin] = useState(15);
  const [screenerSector, setScreenerSector] = useState('ALL');
  const [screenerVerdict, setScreenerVerdict] = useState('ALL');
  const [screenerPage, setScreenerPage] = useState(1);
  const [screenerPageSize, setScreenerPageSize] = useState(20);

  // Saved Views, Cross-Filter Drilldown & Expiring Snapshot state
  const [crossFilters, setCrossFilters] = useState([]);
  const [drilldownQuery, setDrilldownQuery] = useState(null);
  const [shareModalOpen, setShareModalOpen] = useState(false);

  const handleChartDrilldown = (query, crossFilter) => {
    if (crossFilter) {
      setCrossFilters((prev) => [
        ...prev.filter((x) => !(x.dimension === crossFilter.dimension && x.value === crossFilter.value)),
        crossFilter
      ]);
    }
    if (query) setDrilldownQuery(query);
  };

  const countryNodes = useMemo(() => allNodes.filter((n) => n.level <= 2), [allNodes]);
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

  useEffect(() => {
    setScreenerPage(1);
  }, [screenerQuery, screenerMinCagr, screenerMinMargin, screenerSector, screenerVerdict, allProducts.length]);

  useEffect(() => {
    if (normalizedPanel !== 'compare') return;
    let cancelled = false;
    setCompareLoading(true);
    const gA = compareMode === 'regions' ? leftGeo : (selectedGeo?.code || 'VN');
    const gB = compareMode === 'regions' ? rightGeo : (selectedGeo?.code || 'VN');
    const yA = compareMode === 'regions' ? year : leftYear;
    const yB = compareMode === 'regions' ? year : rightYear;

    Promise.all([
      fetchServiceAnalysis(gA, yA).catch(() => null),
      fetchServiceAnalysis(gB, yB).catch(() => null),
      fetchSectorMetrics(gA, yA).catch(() => []),
      fetchSectorMetrics(gB, yB).catch(() => []),
      fetchRegionDetail(gA, yA).catch(() => null),
      fetchRegionDetail(gB, yB).catch(() => null)
    ]).then(([aSvc, bSvc, aMet, bMet, aDet, bDet]) => {
      if (cancelled) return;
      setCompareData({ aSvc, bSvc, aMet, bMet, aDet, bDet, gA, gB, yA, yB });
      setCompareLoading(false);
    });

    return () => {
      cancelled = true;
    };
  }, [normalizedPanel, compareMode, leftGeo, rightGeo, leftYear, rightYear, year, selectedGeo]);

  const screenerProducts = useMemo(
    () =>
      allProducts.filter((p) => {
        if (screenerSector !== 'ALL' && p.sectorCode !== screenerSector) return false;
        if (screenerVerdict !== 'ALL' && p.investmentVerdict !== screenerVerdict) return false;
        if (Number(p.cagr2026To2036Pct) < screenerMinCagr) return false;
        if (Number(p.grossMarginPct) < screenerMinMargin) return false;
        if (screenerQuery.trim()) {
          const q = screenerQuery.trim().toLowerCase();
          return (
            (p.nameVi || '').toLowerCase().includes(q) ||
            (p.nameEn || '').toLowerCase().includes(q) ||
            (p.hsCode || '').toLowerCase().includes(q) ||
            (p.actionableOpportunityVi || '').toLowerCase().includes(q)
          );
        }
        return true;
      }),
    [allProducts, screenerSector, screenerVerdict, screenerMinCagr, screenerMinMargin, screenerQuery]
  );

  const pagedScreenerProducts = useMemo(() => {
    const maxPage = Math.max(1, Math.ceil(screenerProducts.length / screenerPageSize));
    const safePage = Math.min(screenerPage, maxPage);
    return screenerProducts.slice((safePage - 1) * screenerPageSize, safePage * screenerPageSize);
  }, [screenerProducts, screenerPage, screenerPageSize]);

  const handleScreenerCsvExport = () => {
    const header = [
      'Ma', 'Ten_Tieng_Viet', 'Nganh', 'HS_Code', 'Quy_Mo_USD_Ty',
      'Bien_LN_Pct', 'CAGR_2036_Pct', 'Khuyen_Nghi', 'Co_Hoi_Kinh_Doanh_Dau_Tu'
    ].join(',');
    const rows = screenerProducts.map((p) =>
      [
        p.code, p.nameVi, p.sectorCode, p.hsCode, p.marketSizeUsdBn,
        p.grossMarginPct, p.cagr2026To2036Pct, p.investmentVerdict, p.actionableOpportunityVi
      ]
        .map(escapeCsvCell)
        .join(',')
    );
    const blob = new Blob(['\uFEFF' + [header, ...rows].join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `macroflow_screener_full_${year}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const usesChildExport = CHILD_EXPORT_PANELS.has(normalizedPanel);
  const workspaceExportConfig = useMemo(() => {
    if (usesChildExport) return null;
    if (normalizedPanel === 'screener') {
      const rows = screenerProducts.map((p) => [
        p.code, p.nameVi, p.sectorCode, p.hsCode || 'Dịch vụ',
        Number(p.marketSizeUsdBn || 0), Number(p.grossMarginPct || 0),
        Number(p.cagr2026To2036Pct || 0), p.investmentVerdict
      ]);
      return {
        title: `Screener Cơ hội Đầu tư Toàn cầu (${rows.length} SP)`,
        onExportExcel: () =>
          downloadMacroTableExport('xlsx', {
            title: 'Screener Cơ hội Đầu tư Toàn cầu 2026–2036',
            subtitle: `${rows.length} sản phẩm đạt chuẩn lọc`,
            fileName: `screener-toan-cau-${year}.xlsx`,
            columns: ['Mã SP', 'Tên sản phẩm', 'Ngành', 'HS Code', 'Quy mô ($B)', 'Biên LN (%)', 'CAGR (%)', 'Khuyến nghị'],
            rows
          }),
        onExportPdf: () =>
          downloadMacroTableExport('pdf', {
            title: 'Screener Cơ hội Đầu tư Toàn cầu',
            subtitle: `${rows.length} sản phẩm đạt chuẩn`,
            fileName: `screener-toan-cau-${year}.pdf`,
            columns: ['Mã', 'Sản phẩm', 'Ngành', 'Biên LN', 'CAGR', 'Khuyến nghị'],
            rows: rows.slice(0, 50).map((r) => [r[0], r[1], r[2], `${r[5]}%`, `+${r[6]}%`, r[7]])
          })
      };
    }
    if (normalizedPanel === 'compare' && compareData) {
      const labelA = `${compareData.gA} (${formatDisplayYear(compareData.yA)})`;
      const labelB = `${compareData.gB} (${formatDisplayYear(compareData.yB)})`;
      const rows = sectors.map((sec) => {
        const mA = (compareData.aMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
        const mB = (compareData.bMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
        return [sec.name, Math.round(mA), Math.round(mB), Math.round(mA - mB)];
      });
      return {
        title: `So sánh Vĩ mô ${labelA} vs ${labelB}`,
        onExportExcel: () =>
          downloadMacroTableExport('xlsx', {
            title: `Đối chiếu Chỉ số 9 Ngành: ${labelA} vs ${labelB}`,
            subtitle: `Chế độ: ${compareMode}`,
            fileName: `compare-${compareData.gA}-${compareData.gB}.xlsx`,
            columns: ['Nhóm ngành', labelA, labelB, 'Delta (A - B)'],
            rows
          }),
        onExportPdf: () =>
          downloadMacroTableExport('pdf', {
            title: `So sánh Cơ cấu Ngành: ${labelA} vs ${labelB}`,
            subtitle: `Sức khỏe Dịch vụ: ${(compareData.aSvc?.serviceHealthScore ?? 0).toFixed(1)} vs ${(compareData.bSvc?.serviceHealthScore ?? 0).toFixed(1)}`,
            fileName: `compare-${compareData.gA}-${compareData.gB}.pdf`,
            columns: ['Nhóm ngành', labelA, labelB, 'Delta'],
            rows
          })
      };
    }
    return null;
  }, [usesChildExport, normalizedPanel, screenerProducts, compareData, sectors, compareMode, year]);

  const activeProduct = selectedProduct || allProducts[0] || null;
  const activeProdVerdict = activeProduct ? getVerdictStyle(activeProduct.investmentVerdict) : null;
  const geoCode = selectedGeo?.code || 'VN';

  return (
    <div className="mf-fullpage-shell" data-testid="analytics-workspace-page">
      {!usesChildExport && (
        <WorkspaceExportBridge config={workspaceExportConfig} deps={[workspaceExportConfig]} />
      )}

      {/* STICKY FULL-PAGE HEADER */}
      <header className="mf-fullpage-header" data-testid="workspace-header">
        <div className="mf-fp-header-inner">
          <div className="mf-fp-header-left">
            <button
              type="button"
              className="pill-btn primary mf-back-map-btn"
              data-testid="workspace-back-to-map-btn"
              onClick={onBackToMap}
            >
              ← Quay lại Bản đồ
            </button>

            <nav className="mf-fp-breadcrumb" aria-label="Breadcrumb">
              <button type="button" className="mf-crumb-link" onClick={onBackToMap}>
                MacroFlowAtlas
              </button>
              <span className="mf-crumb-sep">/</span>
              <span className="mf-crumb-muted">Không gian Phân tích</span>
              <span className="mf-crumb-sep">/</span>
              <strong className="mf-crumb-current" data-testid="workspace-active-title">
                {currentMeta.icon} {currentMeta.title}
              </strong>
            </nav>
          </div>

          <div className="mf-fp-header-right">
            <select
              data-testid="workspace-geo-select"
              className="atlas-select mf-fp-select"
              value={quickJumpCountries.some((c) => c.code === geoCode) ? geoCode : ''}
              onChange={(e) => {
                if (e.target.value) onSelectGeo?.(e.target.value);
              }}
              aria-label="Chọn quốc gia"
            >
              {quickJumpCountries.length === 0 && <option value="">-- Đang tải quốc gia --</option>}
              {quickJumpCountries.map((c) => (
                <option key={`ws-geo-${c.code}`} value={c.code}>
                  {c.name} ({c.code})
                </option>
              ))}
            </select>

            <button
              type="button"
              data-testid="workspace-open-country-btn"
              className="pill-btn"
              onClick={() => onOpenCountryDeepDive?.(geoCode === 'WORLD' ? 'VN' : geoCode)}
              title="Mở Hồ sơ Phân tích Quốc gia Toàn trang"
            >
              🌍 Hồ sơ {geoCode === 'WORLD' ? 'VN' : geoCode} ↗
            </button>

            <button
              type="button"
              className="pill-btn"
              onClick={onOpenMatrixModal}
            >
              📊 46 QG
            </button>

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

      {/* BODY: FULL-WIDTH 100% CONTENT (Navigation via VinaSkyTopbar) */}
      <div className="mf-ws-layout">
        <main className="mf-ws-main">
          <div className="mf-ws-page-head">
            <div>
              <div className="mf-fp-kicker">
                {currentMeta.group.toUpperCase()} · ĐỊA BÀN: {selectedGeo?.name || 'Toàn cầu'} ({geoCode}) · MỐC {formatDisplayYear(year)}
              </div>
              <h1 className="mf-fp-title" style={{ fontSize: 22 }}>
                {currentMeta.icon} {currentMeta.title}
              </h1>
            </div>
            <div className="mf-fp-scenario-bar" style={{ flexWrap: 'wrap', gap: 6 }}>
              {[
                { id: 'baseline', label: 'Cơ sở' },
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
              <SaveViewPopover
                appCode="macroflowatlas"
                screenKey={`workspace:${normalizedPanel}`}
                currentState={{ panel: normalizedPanel, geoCode, year, scenario, activeSector, crossFilters }}
                onApplyView={(saved) => {
                  if (saved?.geoCode) onSelectGeo?.(saved.geoCode);
                  if (saved?.year) onYearChange?.(Number(saved.year));
                  if (saved?.scenario) onScenarioChange?.(saved.scenario);
                  if (saved?.activeSector) onSelectSector?.(saved.activeSector);
                  if (Array.isArray(saved?.crossFilters)) setCrossFilters(saved.crossFilters);
                }}
              />
              <button
                type="button"
                data-testid="workspace-drilldown-btn"
                className="pill-btn"
                style={{ fontSize: 11.5, padding: '5px 10px' }}
                onClick={() =>
                  setDrilldownQuery({
                    metric: activeSector && activeSector !== 'ALL' ? 'gdp' : 'flow_volume',
                    dimension: activeSector && activeSector !== 'ALL' ? 'sector' : 'geo',
                    value: activeSector && activeSector !== 'ALL' ? activeSector : geoCode,
                    year,
                    geoCode,
                    scenario
                  })
                }
              >
                🔍 Phân rã Drilldown
              </button>
              <button
                type="button"
                data-testid="workspace-share-snapshot-btn"
                className="pill-btn"
                style={{ fontSize: 11.5, padding: '5px 10px' }}
                onClick={() => setShareModalOpen(true)}
              >
                🔗 Chia sẻ Snapshot
              </button>
            </div>
          </div>

          {crossFilters.length > 0 && (
            <div style={{ marginBottom: 12 }}>
              <CrossFilterBreadcrumb
                crossFilters={crossFilters}
                onRemoveFilter={(cf) => setCrossFilters((prev) => prev.filter((x) => !(x.dimension === cf.dimension && x.value === cf.value)))}
                onClearAll={() => setCrossFilters([])}
                onDrillFilter={(cf) =>
                  setDrilldownQuery({
                    metric: cf.dimension === 'sector' ? 'gdp' : 'flow_volume',
                    dimension: cf.dimension,
                    value: cf.value,
                    year,
                    geoCode,
                    scenario
                  })
                }
              />
            </div>
          )}

          <div className="mf-fullpage-canvas" data-testid={`workspace-panel-${normalizedPanel}`}>
            {/* YEARLY SHIFT 2026–2036 */}
            {normalizedPanel === 'yearly-shift' && (
              <div className="mf-fp-wide-panel mf-fp-yearly">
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
                  onChartDrilldown={handleChartDrilldown}
                />
              </div>
            )}

            {/* ADMIN ATLAS */}
            {normalizedPanel === 'admin-atlas' && (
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
                    onSelectPanel?.('yearly-shift');
                  }}
                />
              </div>
            )}

            {/* GEOPOLITICS */}
            {normalizedPanel === 'geopolitics' && (
              <div className="mf-fp-wide-panel mf-fp-geopolitics">
                <GeopoliticalLeadershipPanel
                  year={year}
                  onYearChange={onYearChange}
                  selectedGeoCode={geoCode}
                  onSelectGeo={onSelectGeo}
                />
              </div>
            )}

            {/* SHOCK SIMULATOR */}
            {normalizedPanel === 'simulator' && (
              <div className="mf-fp-wide-panel mf-fp-simulator">
                <ShockSimulatorPanel selectedGeoCode={geoCode} year={year} />
              </div>
            )}

            {/* YIELD CURVE & CENTRAL BANKS */}
            {normalizedPanel === 'yield-policy' && (
              <div className="mf-fp-wide-panel mf-fp-yield">
                <YieldCurvePolicyPanel
                  onSelectGeo={(code) => onOpenCountryDeepDive?.(code)}
                  onChartDrilldown={handleChartDrilldown}
                />
              </div>
            )}

            {/* CORRIDORS */}
            {normalizedPanel === 'corridors' && (
              <div className="mf-fp-wide-panel mf-fp-corridors">
                <CorridorsPanel
                  sectors={sectors}
                  year={year}
                  onCorridorsChanged={onCorridorsChanged}
                  onDrilldown={handleChartDrilldown}
                />
              </div>
            )}

            {/* WATCHLIST */}
            {normalizedPanel === 'watchlist' && (
              <div className="mf-fp-wide-panel mf-fp-watchlist">
                <WatchlistPanel />
              </div>
            )}

            {/* BI PULSE SUBSCRIPTIONS & SCHEDULED DIGESTS */}
            {normalizedPanel === 'pulses' && (
              <div className="mf-fp-wide-panel mf-fp-pulses">
                <PulseSubscriptionsPage selectedGeoCode={geoCode} />
              </div>
            )}

            {/* COMPARE MULTI-COUNTRY / ERAS (FULL-WIDTH 1440PX) */}
            {normalizedPanel === 'compare' && (
              <div className="mf-fp-stack" data-testid="fullpage-compare-panel">
                <div className="card-box">
                  <div className="card-title">
                    <span>Cấu hình Đối chiếu Đa Quốc gia &amp; Thời kỳ</span>
                    <div style={{ display: 'flex', gap: 6 }}>
                      <button
                        type="button"
                        className={`era-btn ${compareMode === 'regions' ? 'active' : ''}`}
                        onClick={() => setCompareMode('regions')}
                      >
                        2 Quốc gia
                      </button>
                      <button
                        type="button"
                        className={`era-btn ${compareMode === 'years' ? 'active' : ''}`}
                        onClick={() => setCompareMode('years')}
                      >
                        2 Thời kỳ
                      </button>
                    </div>
                  </div>

                  {compareMode === 'regions' ? (
                    <div className="mf-fp-grid-2">
                      <div>
                        <label style={{ fontSize: 11.5, color: '#38bdf8', fontWeight: 700, display: 'block', marginBottom: 4 }}>
                          Nền kinh tế A
                        </label>
                        <select className="atlas-select" value={leftGeo} onChange={(e) => setLeftGeo(e.target.value)}>
                          {countryNodes.length === 0 && <option value="">-- Đang tải --</option>}
                          {countryNodes.map((n) => (
                            <option key={`fpa-${n.code}`} value={n.code}>{n.name} ({n.code})</option>
                          ))}
                        </select>
                      </div>
                      <div>
                        <label style={{ fontSize: 11.5, color: '#f59e0b', fontWeight: 700, display: 'block', marginBottom: 4 }}>
                          Nền kinh tế B
                        </label>
                        <select className="atlas-select" value={rightGeo} onChange={(e) => setRightGeo(e.target.value)}>
                          {countryNodes.length === 0 && <option value="">-- Đang tải --</option>}
                          {countryNodes.map((n) => (
                            <option key={`fpb-${n.code}`} value={n.code}>{n.name} ({n.code})</option>
                          ))}
                        </select>
                      </div>
                    </div>
                  ) : (
                    <div className="mf-fp-grid-2">
                      <div>
                        <label style={{ fontSize: 11.5, color: '#38bdf8', fontWeight: 700, display: 'block', marginBottom: 4 }}>
                          Năm A ({geoCode})
                        </label>
                        <select className="atlas-select" value={leftYear} onChange={(e) => setLeftYear(Number(e.target.value))}>
                          {[-3000, 1760, 1986, 2015, 2020, 2026].map((y) => (
                            <option key={`fpya-${y}`} value={y}>{formatDisplayYear(y)}</option>
                          ))}
                        </select>
                      </div>
                      <div>
                        <label style={{ fontSize: 11.5, color: '#f59e0b', fontWeight: 700, display: 'block', marginBottom: 4 }}>
                          Năm B ({geoCode})
                        </label>
                        <select className="atlas-select" value={rightYear} onChange={(e) => setRightYear(Number(e.target.value))}>
                          {[2026, 2030, 2033, 2036].map((y) => (
                            <option key={`fpyb-${y}`} value={y}>{formatDisplayYear(y)}</option>
                          ))}
                        </select>
                      </div>
                    </div>
                  )}
                </div>

                {compareLoading && (
                  <div className="card-box" style={{ color: '#94a3b8' }}>Đang tính toán đối chiếu đa chiều...</div>
                )}

                {!compareLoading && compareData && (
                  <div className="mf-fp-grid-2-wide">
                    <div className="card-box">
                      <div className="card-title">
                        <span>Bảng Đối chiếu 9 Nhóm ngành (Index 0–1000)</span>
                        <span>
                          <strong style={{ color: '#38bdf8' }}>{compareData.gA}</strong> vs <strong style={{ color: '#f59e0b' }}>{compareData.gB}</strong>
                        </span>
                      </div>
                      <div className="table-wrap">
                        <table className="data-table mf-fp-table">
                          <thead>
                            <tr>
                              <th>Nhóm ngành</th>
                              <th>{compareData.gA} ({formatDisplayYear(compareData.yA)})</th>
                              <th>{compareData.gB} ({formatDisplayYear(compareData.yB)})</th>
                              <th>Chênh lệch (Delta)</th>
                            </tr>
                          </thead>
                          <tbody>
                            {sectors.map((sec) => {
                              const mA = (compareData.aMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
                              const mB = (compareData.bMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
                              const d = Math.round(mA - mB);
                              return (
                                <tr key={`cmp-row-${sec.code}`}>
                                  <td style={{ fontWeight: 700, color: '#f8fafc' }}>{sec.name}</td>
                                  <td style={{ color: '#38bdf8', fontWeight: 700 }}>{Math.round(mA)}</td>
                                  <td style={{ color: '#f59e0b', fontWeight: 700 }}>{Math.round(mB)}</td>
                                  <td style={{ color: d >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700 }}>
                                    {d >= 0 ? '+' : ''}{d}
                                  </td>
                                </tr>
                              );
                            })}
                          </tbody>
                        </table>
                      </div>
                    </div>

                    <div className="mf-fp-stack">
                      <div className="card-box">
                        <div className="card-title"><span>Chênh lệch Sức khỏe Dịch vụ &amp; Vĩ mô</span></div>
                        <div className="table-wrap">
                          <table className="data-table mf-fp-table">
                            <thead>
                              <tr>
                                <th>Chỉ tiêu</th>
                                <th>{compareData.gA}</th>
                                <th>{compareData.gB}</th>
                                <th>Delta</th>
                              </tr>
                            </thead>
                            <tbody>
                              {[
                                { label: 'Sức khỏe Dịch vụ', a: compareData.aSvc?.serviceHealthScore ?? 0, b: compareData.bSvc?.serviceHealthScore ?? 0, unit: 'đ' },
                                { label: 'Tăng trưởng YoY', a: compareData.aSvc?.serviceYoYGrowthPct ?? 0, b: compareData.bSvc?.serviceYoYGrowthPct ?? 0, unit: '%' },
                                { label: 'GDP Dịch vụ', a: compareData.aSvc?.serviceGdpBillionUsd ?? 0, b: compareData.bSvc?.serviceGdpBillionUsd ?? 0, unit: 'B' }
                              ].map((row) => {
                                const delta = row.a - row.b;
                                return (
                                  <tr key={row.label}>
                                    <td style={{ fontWeight: 600 }}>{row.label}</td>
                                    <td style={{ color: '#38bdf8', fontWeight: 700 }}>{row.a.toFixed(1)}{row.unit}</td>
                                    <td style={{ color: '#f59e0b', fontWeight: 700 }}>{row.b.toFixed(1)}{row.unit}</td>
                                    <td style={{ color: delta >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700 }}>
                                      {delta >= 0 ? '+' : ''}{delta.toFixed(1)}
                                    </td>
                                  </tr>
                                );
                              })}
                            </tbody>
                          </table>
                        </div>
                      </div>

                      <div className="card-box">
                        <div className="card-title"><span>Sản phẩm Chủ lực So sánh</span></div>
                        <div className="mf-fp-grid-2">
                          <div>
                            <div style={{ fontSize: 12, fontWeight: 700, color: '#38bdf8', marginBottom: 6 }}>
                              {compareData.gA} ({formatDisplayYear(compareData.yA)})
                            </div>
                            {(compareData.aDet?.topProducts || []).slice(0, 6).map((p) => (
                              <div key={`fppa-${p.code}`} className="compare-prod-chip" onClick={() => onSelectProduct?.(p)}>
                                <span>{p.nameVi}</span>
                                <strong style={{ color: '#4ade80' }}>+{p.cagr2026To2036Pct}%</strong>
                              </div>
                            ))}
                          </div>
                          <div>
                            <div style={{ fontSize: 12, fontWeight: 700, color: '#f59e0b', marginBottom: 6 }}>
                              {compareData.gB} ({formatDisplayYear(compareData.yB)})
                            </div>
                            {(compareData.bDet?.topProducts || []).slice(0, 6).map((p) => (
                              <div key={`fppb-${p.code}`} className="compare-prod-chip" onClick={() => onSelectProduct?.(p)}>
                                <span>{p.nameVi}</span>
                                <strong style={{ color: '#4ade80' }}>+{p.cagr2026To2036Pct}%</strong>
                              </div>
                            ))}
                          </div>
                        </div>
                      </div>
                    </div>
                  </div>
                )}
              </div>
            )}

            {/* GLOBAL SCREENER (FULL-WIDTH 9-COLUMN TABLE) */}
            {normalizedPanel === 'screener' && (
              <div className="mf-fp-stack" data-testid="fullpage-screener-panel">
                <div className="card-box">
                  <div className="card-title">
                    <span>Bộ lọc Cơ hội Đầu tư Toàn cầu (92 Sản phẩm &amp; 45 Ngành con)</span>
                    <button type="button" className="pill-btn primary" onClick={handleScreenerCsvExport}>
                      ⬇ Xuất CSV ({screenerProducts.length} SP)
                    </button>
                  </div>

                  <div className="mf-fp-screener-filters">
                    <input
                      className="atlas-input"
                      placeholder="Tìm tên sản phẩm, mã HS, cơ hội..."
                      value={screenerQuery}
                      onChange={(e) => setScreenerQuery(e.target.value)}
                    />
                    <select className="atlas-select" value={screenerSector} onChange={(e) => setScreenerSector(e.target.value)}>
                      <option value="ALL">Tất cả {sectors.length || 9} ngành</option>
                      {sectors.map((s) => (
                        <option key={`sc-${s.code}`} value={s.code}>{s.name}</option>
                      ))}
                    </select>
                    <select className="atlas-select" value={screenerVerdict} onChange={(e) => setScreenerVerdict(e.target.value)}>
                      <option value="ALL">Tất cả khuyến nghị</option>
                      <option value="ĐẦU TƯ MẠNH">ĐẦU TƯ MẠNH</option>
                      <option value="TÍCH LŨY">TÍCH LŨY</option>
                      <option value="THEO DÕI TOÀN CẦU">THEO DÕI TOÀN CẦU</option>
                    </select>
                    <div>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: '#cbd5e1' }}>
                        <span>CAGR tối thiểu</span>
                        <strong style={{ color: '#4ade80' }}>{screenerMinCagr}%+</strong>
                      </div>
                      <input type="range" min={0} max={35} step={1} value={screenerMinCagr} onChange={(e) => setScreenerMinCagr(Number(e.target.value))} style={{ width: '100%', accentColor: '#4ade80' }} />
                    </div>
                    <div>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: '#cbd5e1' }}>
                        <span>Biên LN tối thiểu</span>
                        <strong style={{ color: '#38bdf8' }}>{screenerMinMargin}%+</strong>
                      </div>
                      <input type="range" min={0} max={70} step={2} value={screenerMinMargin} onChange={(e) => setScreenerMinMargin(Number(e.target.value))} style={{ width: '100%', accentColor: '#38bdf8' }} />
                    </div>
                  </div>
                </div>

                <div className="card-box">
                  <div className="card-title">
                    <span>Danh sách Sản phẩm Đạt chuẩn ({screenerProducts.length} / {allProducts.length})</span>
                  </div>
                  <div className="table-wrap">
                    <table className="data-table mf-fp-table" data-testid="fullpage-screener-table">
                      <thead>
                        <tr>
                          <th>Mã</th>
                          <th>Sản phẩm</th>
                          <th>Ngành</th>
                          <th>HS Code</th>
                          <th>Quy mô ($B)</th>
                          <th>Biên LN</th>
                          <th>CAGR 26–36</th>
                          <th>Khuyến nghị</th>
                          <th>Cơ hội Kinh doanh / Đầu tư</th>
                        </tr>
                      </thead>
                      <tbody>
                        {pagedScreenerProducts.map((p) => {
                          const vStyle = getVerdictStyle(p.investmentVerdict);
                          return (
                            <tr key={`fp-sc-${p.code}`} style={{ cursor: 'pointer' }} onClick={() => onSelectProduct?.(p)}>
                              <td style={{ color: '#94a3b8', fontFamily: 'monospace' }}>{p.code}</td>
                              <td style={{ fontWeight: 700, color: '#f8fafc' }}>{p.nameVi}</td>
                              <td>
                                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                                  <span className="sector-chip-dot" style={{ background: SECTOR_COLORS[p.sectorCode] || '#38bdf8' }} />
                                  {p.sectorCode}
                                </span>
                              </td>
                              <td style={{ color: '#94a3b8' }}>{p.hsCode || 'Dịch vụ'}</td>
                              <td style={{ color: '#f8fafc', fontWeight: 600 }}>${p.marketSizeUsdBn}B</td>
                              <td style={{ color: '#38bdf8', fontWeight: 700 }}>{p.grossMarginPct}%</td>
                              <td style={{ color: '#4ade80', fontWeight: 700 }}>+{p.cagr2026To2036Pct}%</td>
                              <td>
                                <span className="verdict-pill" style={{ background: vStyle.bg, borderColor: vStyle.border, color: vStyle.color }}>
                                  {p.investmentVerdict}
                                </span>
                              </td>
                              <td style={{ color: '#cbd5e1', maxWidth: 360 }}>{p.actionableOpportunityVi}</td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                  <PaginationBar
                    page={screenerPage}
                    pageSize={screenerPageSize}
                    totalCount={screenerProducts.length}
                    onPageChange={setScreenerPage}
                    onPageSizeChange={setScreenerPageSize}
                    unit="sản phẩm"
                  />
                </div>
              </div>
            )}

            {/* REALTIME LIVE */}
            {normalizedPanel === 'realtime' && (
              <div className="mf-fp-stack">
                <div className="card-box" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 12 }}>
                  <div>
                    <strong style={{ color: '#f8fafc', fontSize: 14 }}>
                      SignalR Live Telemetry — {signalRConnected ? '● Đang kết nối trực tiếp' : '◌ Polling 60s'}
                    </strong>
                    <div style={{ fontSize: 12, color: '#94a3b8', marginTop: 3 }}>
                      Nguồn FX: {realtimeSnapshot?.fxSource || 'ECB / Frankfurter'} · Cập nhật: {realtimeSnapshot?.updatedAtUtc ? new Date(realtimeSnapshot.updatedAtUtc).toLocaleTimeString('vi-VN') : '—'}
                    </div>
                  </div>
                  <button type="button" className="pill-btn primary" disabled={busyAction === 'realtime'} onClick={onRefreshRealtime}>
                    {busyAction === 'realtime' ? 'Đang làm mới...' : '⟳ Làm mới Live ngay'}
                  </button>
                </div>

                <div className="mf-fp-grid-2-wide">
                  <div className="card-box">
                    <div className="card-title"><span>Tỷ giá Hối đoái Trực tiếp (1 USD =)</span></div>
                    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', gap: 8 }}>
                      {(realtimeSnapshot?.fxRates || []).map((fx) => (
                        <div key={fx.currency} className="kpi-mini-box" style={{ padding: '10px 12px' }}>
                          <div style={{ fontSize: 12.5, fontWeight: 800, color: '#f8fafc' }}>{fx.currency}</div>
                          <div style={{ fontSize: 11, color: '#94a3b8' }}>{fx.label}</div>
                          <div style={{ fontSize: 16, fontWeight: 800, color: '#38bdf8', marginTop: 4 }}>
                            {Number(fx.ratePerUsd || 0).toLocaleString('en-US', { maximumFractionDigits: 4 })}
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>

                  <div className="card-box">
                    <div className="card-title"><span>Tin Kinh tế Thế giới Trực tiếp ({(realtimeSnapshot?.news || []).length})</span></div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                      {(realtimeSnapshot?.news || []).map((n, idx) => {
                        const safeUrl = safeHttpsUrl(n.link);
                        return (
                          <div key={idx} style={{ padding: '10px 12px', borderRadius: 9, background: 'rgba(6,11,20,0.65)', border: '1px solid rgba(148,163,184,0.16)' }}>
                            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: '#94a3b8', marginBottom: 4 }}>
                              <strong style={{ color: '#38bdf8' }}>{n.source}</strong>
                              <span>{n.publishedAt}</span>
                            </div>
                            {safeUrl ? (
                              <a href={safeUrl} target="_blank" rel="noopener noreferrer" style={{ fontSize: 13, fontWeight: 700, color: '#f8fafc', textDecoration: 'none' }}>
                                {n.title} ↗
                              </a>
                            ) : (
                              <div style={{ fontSize: 13, fontWeight: 700, color: '#f8fafc' }}>{n.title}</div>
                            )}
                            {n.summary && <div style={{ fontSize: 12, color: '#cbd5e1', marginTop: 4 }}>{n.summary}</div>}
                          </div>
                        );
                      })}
                    </div>
                  </div>
                </div>
              </div>
            )}

            {/* PRODUCTS */}
            {normalizedPanel === 'products' && (
              <div className="mf-fp-grid-2-wide">
                <div className="card-box">
                  <div className="card-title"><span>Danh mục Sản phẩm Chiến lược ({allProducts.length})</span></div>
                  <div className="table-wrap" style={{ maxHeight: 560, overflowY: 'auto' }}>
                    <table className="data-table mf-fp-table">
                      <thead>
                        <tr>
                          <th>Sản phẩm</th>
                          <th>Ngành</th>
                          <th>Quy mô</th>
                          <th>CAGR</th>
                        </tr>
                      </thead>
                      <tbody>
                        {allProducts.map((p) => (
                          <tr
                            key={`wsp-${p.code}`}
                            className={activeProduct?.code === p.code ? 'active-row' : ''}
                            style={{ cursor: 'pointer' }}
                            onClick={() => onSelectProduct?.(p)}
                          >
                            <td style={{ fontWeight: 700, color: '#f8fafc' }}>{p.nameVi}</td>
                            <td style={{ color: '#94a3b8' }}>{p.sectorCode}</td>
                            <td>${p.marketSizeUsdBn}B</td>
                            <td style={{ color: '#4ade80', fontWeight: 700 }}>+{p.cagr2026To2036Pct}%</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>

                {activeProduct && (
                  <div className="card-box">
                    <div className="card-title">
                      <span>Chi tiết Chuỗi Giá trị &amp; Cơ hội</span>
                      <span className="verdict-pill" style={{ background: activeProdVerdict.bg, borderColor: activeProdVerdict.border, color: activeProdVerdict.color }}>
                        {activeProduct.investmentVerdict}
                      </span>
                    </div>
                    <h2 style={{ margin: '0 0 4px', fontSize: 18, color: '#f8fafc' }}>{activeProduct.nameVi}</h2>
                    <div style={{ fontSize: 12.5, color: '#94a3b8', marginBottom: 12 }}>
                      {activeProduct.nameEn} · HS {activeProduct.hsCode} · {activeProduct.eraTag}
                    </div>
                    <div className="kpi-grid-3" style={{ marginBottom: 12 }}>
                      <div className="kpi-mini-box" style={{ padding: 10 }}>
                        <div className="kpi-mini-lbl">Quy mô TT</div>
                        <div className="kpi-mini-val" style={{ fontSize: 16 }}>${activeProduct.marketSizeUsdBn}B</div>
                      </div>
                      <div className="kpi-mini-box" style={{ padding: 10 }}>
                        <div className="kpi-mini-lbl">Biên LN gộp</div>
                        <div className="kpi-mini-val" style={{ fontSize: 16, color: '#38bdf8' }}>{activeProduct.grossMarginPct}%</div>
                      </div>
                      <div className="kpi-mini-box" style={{ padding: 10 }}>
                        <div className="kpi-mini-lbl">CAGR 2036</div>
                        <div className="kpi-mini-val" style={{ fontSize: 16, color: '#4ade80' }}>+{activeProduct.cagr2026To2036Pct}%</div>
                      </div>
                    </div>
                    <p style={{ fontSize: 13, color: '#e2e8f0', lineHeight: 1.55 }}>{activeProduct.summaryVi}</p>
                    <div className="chain-box" style={{ fontSize: 12.5, padding: 12 }}>
                      <div><strong style={{ color: '#fda4af' }}>Thay thế SP cũ:</strong> {activeProduct.replacesProduct}</div>
                      <div style={{ marginTop: 6 }}><strong style={{ color: '#c084fc' }}>Thế hệ kế tiếp:</strong> {activeProduct.nextGenReplacement}</div>
                      <div style={{ marginTop: 6 }}><strong style={{ color: '#fbbf24' }}>Chuỗi giá trị:</strong> {activeProduct.valueChainSummary}</div>
                    </div>
                    <div className="opportunity-callout" style={{ padding: 12 }}>
                      <div style={{ fontSize: 11.5, fontWeight: 800, color: '#4ade80', marginBottom: 4 }}>💡 CƠ HỘI KINH DOANH / ĐẦU TƯ</div>
                      <div style={{ fontSize: 13, color: '#ecfdf5', lineHeight: 1.55 }}>{activeProduct.actionableOpportunityVi}</div>
                    </div>
                  </div>
                )}
              </div>
            )}

            {/* SERVICES */}
            {normalizedPanel === 'services' && (
              <div className="mf-fp-grid-2-wide">
                <ServiceSectorShiftPanel
                  shifts={analysis?.serviceSubSectorShifts}
                  year={year}
                  scenario={scenario}
                  geoName={selectedGeo?.name || 'Việt Nam'}
                  highlighted
                  onYearChange={onYearChange}
                  onSelectServiceSector={() => onSelectSector?.('SERVICES')}
                />
                <div className="card-box">
                  <div className="card-title"><span>Cố vấn Đầu tư &amp; Khuyến nghị Ưu tiên</span></div>
                  <p style={{ fontSize: 12.5, color: '#cbd5e1', lineHeight: 1.5 }}>{investmentAdvice?.policyFocusSummary}</p>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                    {(investmentAdvice?.topInvest || []).map((item) => (
                      <div key={item.subIndustryCode} style={{ padding: 10, borderRadius: 9, background: 'rgba(34,197,94,0.1)', border: '1px solid rgba(34,197,94,0.28)' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#f8fafc', fontSize: 13 }}>
                          <span>{item.subIndustryName}</span>
                          <span style={{ color: '#4ade80' }}>{item.investmentScore}đ</span>
                        </div>
                        <div style={{ color: '#cbd5e1', fontSize: 12, marginTop: 4 }}>{item.rationale}</div>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            )}

            {/* TRANSITIONS */}
            {normalizedPanel === 'transitions' && (
              <div className="card-box">
                <div className="card-title"><span>Bảng Chuyển đổi &amp; Thay thế Ngành ({transitions.length})</span></div>
                <div className="table-wrap">
                  <table className="data-table mf-fp-table">
                    <thead>
                      <tr>
                        <th>Địa bàn</th>
                        <th>Giai đoạn</th>
                        <th>Loại hình</th>
                        <th>Ngành cũ</th>
                        <th>Ngành mới</th>
                        <th>Vốn chuyển</th>
                        <th>Cơ chế chuyển đổi</th>
                      </tr>
                    </thead>
                    <tbody>
                      {transitions.map((t) => (
                        <tr key={t.id}>
                          <td style={{ fontWeight: 700, color: '#38bdf8' }}>{t.geoCode}</td>
                          <td style={{ whiteSpace: 'nowrap' }}>{formatDisplayYear(t.fromYear)} → {formatDisplayYear(t.toYear)}</td>
                          <td style={{ color: '#fbbf24' }}>{t.substitutionType}</td>
                          <td style={{ color: '#fda4af', fontWeight: 600 }}>{t.fromIndustryName}</td>
                          <td style={{ color: '#86efac', fontWeight: 600 }}>{t.toIndustryName}</td>
                          <td style={{ color: '#4ade80', fontWeight: 700 }}>{t.capitalShiftPct}%</td>
                          <td style={{ color: '#cbd5e1', maxWidth: 420 }}>{t.mechanism}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            )}

            {/* FORECAST */}
            {normalizedPanel === 'forecast' && (
              <div className="card-box">
                <div className="card-title">
                  <span>Bảng Dự báo P10 / P50 / P90 (2027–2036) · {forecast?.sectorName || activeSector}</span>
                  <button type="button" className="pill-btn primary" disabled={busyAction === 'recompute'} onClick={onRecomputeForecast}>
                    {busyAction === 'recompute' ? 'Đang tính...' : '↻ Tính lại & Lưu DB'}
                  </button>
                </div>
                <div className="table-wrap">
                  <table className="data-table mf-fp-table">
                    <thead>
                      <tr>
                        <th>Năm</th>
                        <th>P10</th>
                        <th>P50 (Cơ sở)</th>
                        <th>P90</th>
                        <th>Tăng trưởng YoY</th>
                        <th>Quy mô GDP ($B)</th>
                      </tr>
                    </thead>
                    <tbody>
                      {(forecast?.points || []).filter((p) => p.isForecast).map((p) => (
                        <tr key={p.year}>
                          <td style={{ fontWeight: 800, color: '#d8b4fe' }}>{p.year}</td>
                          <td>{Number(p.p10 || 0).toFixed(1)}</td>
                          <td style={{ fontWeight: 700, color: '#f8fafc' }}>{Number(p.p50 || 0).toFixed(1)}</td>
                          <td style={{ color: '#38bdf8' }}>{Number(p.p90 || 0).toFixed(1)}</td>
                          <td style={{ color: p.growthRatePct >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700 }}>
                            {p.growthRatePct >= 0 ? '+' : ''}{Number(p.growthRatePct || 0).toFixed(2)}%
                          </td>
                          <td style={{ color: '#fbbf24', fontWeight: 700 }}>${Number(p.gdpBillionUsd || 0).toFixed(1)}B</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            )}

            {/* KNOWLEDGE */}
            {normalizedPanel === 'knowledge' && (
              <div className="mf-fp-stack">
                <div className="card-box" style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'center' }}>
                  <select
                    className="atlas-select"
                    style={{ width: 240 }}
                    value={knowledgeFilters?.pillar || 'ALL'}
                    onChange={(e) => onKnowledgeFiltersChange?.({ ...knowledgeFilters, pillar: e.target.value })}
                  >
                    <option value="ALL">— Tất cả trụ cột tri thức —</option>
                    {(dossierResponse?.availablePillars || []).map((p) => (
                      <option key={p} value={p}>{p}</option>
                    ))}
                  </select>
                  <input
                    className="atlas-input"
                    style={{ flex: 1, minWidth: 240 }}
                    placeholder="Tìm ngữ nghĩa toàn văn hồ sơ địa kinh tế..."
                    value={knowledgeFilters?.query || ''}
                    onChange={(e) => onKnowledgeFiltersChange?.({ ...knowledgeFilters, query: e.target.value })}
                  />
                  <button type="button" className="pill-btn" disabled={busyAction === 'reloadPacks'} onClick={onReloadKnowledgePacks}>
                    {busyAction === 'reloadPacks' ? 'Đang nạp...' : '↻ Nạp lại KnowledgeBase'}
                  </button>
                </div>
                <div className="mf-fp-grid-2">
                  {(dossierResponse?.dossiers || []).map((doc) => (
                    <div key={doc.id} className="card-box">
                      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 6 }}>
                        <span className="badge-tag" style={{ background: 'rgba(168,85,247,0.2)', color: '#e9d5ff' }}>{doc.domainPillar}</span>
                        <span style={{ color: '#94a3b8', fontSize: 11 }}>{doc.geoCode} · {doc.yearRange}</span>
                      </div>
                      <h3 style={{ margin: '0 0 6px', fontSize: 14, color: '#f8fafc' }}>{doc.title}</h3>
                      <p style={{ fontSize: 12.5, color: '#cbd5e1', lineHeight: 1.5, margin: '0 0 8px' }}>{doc.fullNarrative}</p>
                      <div style={{ fontSize: 12, color: '#86efac' }}><strong>Cơ hội mới:</strong> {doc.emergingOpportunities}</div>
                    </div>
                  ))}
                </div>
              </div>
            )}

            {/* SCANNER */}
            {normalizedPanel === 'scanner' && (
              <div className="mf-fp-stack">
                <NsoReleaseCalendarPanel />
                <div className="card-box" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 12 }}>
                  <div>
                    <strong style={{ fontSize: 14, color: '#f8fafc' }}>World Bank Open Data Auto-Scanner</strong>
                    <div style={{ fontSize: 12, color: '#94a3b8', marginTop: 3 }}>
                      Tổng lượt quét: <strong>{scannerStatus?.totalScans ?? 0}</strong> · Cập nhật gần nhất: <strong>{scannerStatus?.lastRecordsUpdated ?? 0}</strong> bản ghi
                    </div>
                  </div>
                  <button type="button" className="pill-btn primary" disabled={busyAction === 'sync'} onClick={onSyncWorldBank}>
                    {busyAction === 'sync' ? 'Đang quét...' : '⟳ Quét & Đồng bộ World Bank ngay'}
                  </button>
                </div>
                <div className="card-box">
                  <div className="card-title"><span>Nhật ký Quét ({scannerLogs.length})</span></div>
                  <div className="table-wrap">
                    <table className="data-table mf-fp-table">
                      <thead>
                        <tr>
                          <th>ID</th>
                          <th>Nguồn</th>
                          <th>Trạng thái</th>
                          <th>Bản ghi</th>
                          <th>Thông điệp</th>
                        </tr>
                      </thead>
                      <tbody>
                        {scannerLogs.map((log) => (
                          <tr key={log.id}>
                            <td>#{log.id}</td>
                            <td style={{ fontWeight: 700 }}>{log.sourceName}</td>
                            <td style={{ color: log.status === 'Success' ? '#4ade80' : '#fbbf24', fontWeight: 700 }}>{log.status}</td>
                            <td>{log.recordsUpdated ?? 0}</td>
                            <td style={{ color: '#cbd5e1' }}>{log.message}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              </div>
            )}
          </div>
        </main>
      </div>

      <DrilldownDrawer
        isOpen={Boolean(drilldownQuery)}
        query={drilldownQuery}
        onClose={() => setDrilldownQuery(null)}
        onDrillToDimension={(nextQ) => setDrilldownQuery(nextQ)}
        onApplyCrossFilter={(cf) =>
          setCrossFilters((prev) => [...prev.filter((x) => !(x.dimension === cf.dimension && x.value === cf.value)), cf])
        }
      />

      <ShareSnapshotModal
        isOpen={shareModalOpen}
        onClose={() => setShareModalOpen(false)}
        defaultTitle={`${currentMeta.title} · ${geoCode} (${formatDisplayYear(year)})`}
        screenKey={`workspace:${normalizedPanel}`}
        filters={{ panel: normalizedPanel, geoCode, year, scenario, activeSector, crossFilters }}
        payload={{
          geoName: selectedGeo?.name || geoCode,
          year,
          scenario,
          activeSector,
          crossFilters,
          productsCount: allProducts.length
        }}
      />
    </div>
  );
}
