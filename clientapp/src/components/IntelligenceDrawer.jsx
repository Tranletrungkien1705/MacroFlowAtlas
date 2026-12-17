import { useEffect, useMemo, useState } from 'react';
import {
  downloadMacroTableExport,
  fetchRegionDetail,
  fetchSectorMetrics,
  fetchServiceAnalysis
} from '../api';
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui';
import { formatDisplayYear, resolveEraTagForYear } from './TimelineScrubber';
import { buildEconomicProductSvg, getVerdictStyle, splitMediaUrls } from './ProductDock';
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

const TRANSITION_REGIONS = [
  { code: 'WORLD', label: 'Toàn cầu (Lịch sử)' },
  { code: 'RU', label: 'Liên bang Nga' },
  { code: 'VN', label: 'Việt Nam' },
  { code: 'US', label: 'Hoa Kỳ' },
  { code: 'CN', label: 'Trung Quốc' },
  { code: 'DE', label: 'Đức' },
  { code: 'GB', label: 'Anh' },
  { code: 'JP', label: 'Nhật Bản' },
  { code: 'IN', label: 'Ấn Độ' },
  { code: 'SA', label: 'Ả Rập Xê Út' },
  { code: 'AE', label: 'UAE' },
  { code: 'BR', label: 'Brazil' },
  { code: 'TR', label: 'Thổ Nhĩ Kỳ' },
  { code: 'SG', label: 'Singapore' },
  { code: 'REG-SEA', label: 'ASEAN' }
];

const TIME_PRESETS = [
  { label: 'Cổ đại → Hiện tại', from: -3000, to: 2026 },
  { label: '1986–2026', from: 1986, to: 2026 },
  { label: '2015–2026', from: 2015, to: 2026 },
  { label: '2026–2036', from: 2026, to: 2036 }
];

const DRAWER_TABS = [
  { id: 'lifecycle', label: 'Chu kỳ & Chuyển đổi' },
  { id: 'geopolitics', label: '🏛️ Địa chính trị & Lãnh đạo' },
  { id: 'yield-policy', label: '📈 Lãi suất NHTW' },
  { id: 'shock-sim', label: '⚡ Sốc Vĩ mô' },
  { id: 'watchlist', label: '🔔 Watchlist' },
  { id: 'corridors', label: '🌐 Hành lang' },
  { id: 'yearly-shift', label: 'Dự báo 26–36' },
  { id: 'admin-atlas', label: 'Xã/Phường & Vốn' },
  { id: 'country', label: 'Chi tiết QG' },
  { id: 'realtime', label: 'Realtime Live' },
  { id: 'products', label: 'Sản phẩm' },
  { id: 'services', label: 'Dịch vụ 26–36' },
  { id: 'compare', label: 'So sánh' },
  { id: 'screener', label: 'Screener' },
  { id: 'transitions', label: 'Chuyển đổi' },
  { id: 'forecast', label: 'Dự báo 2036' },
  { id: 'knowledge', label: 'Tri thức' },
  { id: 'history', label: 'Lịch sử' },
  { id: 'scanner', label: 'Auto-Scan' }
];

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

function ForecastSvgChart({ points }) {
  if (!points || points.length === 0) {
    return <div style={{ fontSize: 12, color: '#94a3b8' }}>Chưa có dữ liệu chuỗi thời gian.</div>;
  }

  const w = 340;
  const h = 152;
  const padL = 32;
  const padR = 10;
  const padT = 14;
  const padB = 22;

  const allVals = points.flatMap((p) => [p.p10 ?? p.indexValue, p.p90 ?? p.indexValue]);
  const minVal = Math.max(0, Math.min(...allVals) * 0.9);
  const maxVal = Math.max(...allVals) * 1.05 || 100;

  const xAt = (idx) => padL + (idx / Math.max(1, points.length - 1)) * (w - padL - padR);
  const yAt = (val) => padT + (1 - (val - minVal) / Math.max(1, maxVal - minVal)) * (h - padT - padB);

  const histPoints = points.map((p, idx) => ({ ...p, idx })).filter((p) => !p.isForecast);
  const fcPoints = points.map((p, idx) => ({ ...p, idx })).filter((p) => p.isForecast);

  const histPath = histPoints
    .map((p, i) => `${i === 0 ? 'M' : 'L'} ${xAt(p.idx).toFixed(1)} ${yAt(p.p50).toFixed(1)}`)
    .join(' ');

  const bridgeStart = histPoints.length > 0 ? [histPoints[histPoints.length - 1], ...fcPoints] : fcPoints;
  const fcPath = bridgeStart
    .map((p, i) => `${i === 0 ? 'M' : 'L'} ${xAt(p.idx).toFixed(1)} ${yAt(p.p50).toFixed(1)}`)
    .join(' ');

  const upperPath = bridgeStart.map((p, i) => `${i === 0 ? 'M' : 'L'} ${xAt(p.idx).toFixed(1)} ${yAt(p.p90).toFixed(1)}`).join(' ');
  const lowerPath = [...bridgeStart].reverse().map((p) => `L ${xAt(p.idx).toFixed(1)} ${yAt(p.p10).toFixed(1)}`).join(' ');
  const bandPolygon = bridgeStart.length > 1 ? `${upperPath} ${lowerPath} Z` : '';
  const splitIdx = histPoints.length > 0 ? histPoints[histPoints.length - 1].idx : 0;

  return (
    <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: 152, display: 'block' }}>
      {[0, 0.5, 1].map((r) => {
        const val = minVal + (maxVal - minVal) * r;
        const y = yAt(val);
        return (
          <g key={r}>
            <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="rgba(148,163,184,0.16)" strokeDasharray="3 3" />
            <text x={2} y={y + 4} fill="#64748b" fontSize="9">{Math.round(val)}</text>
          </g>
        );
      })}
      {histPoints.length > 0 && fcPoints.length > 0 && (
        <line x1={xAt(splitIdx)} y1={padT} x2={xAt(splitIdx)} y2={h - padB} stroke="rgba(168,85,247,0.45)" strokeDasharray="4 3" />
      )}
      {bandPolygon && <path d={bandPolygon} fill="rgba(168,85,247,0.22)" />}
      {histPath && <path d={histPath} fill="none" stroke="#38bdf8" strokeWidth="2.3" />}
      {fcPath && <path d={fcPath} fill="none" stroke="#c084fc" strokeWidth="2.3" strokeDasharray="5 4" />}
      <text x={padL} y={h - 6} fill="#94a3b8" fontSize="9">{points[0]?.year}</text>
      {histPoints.length > 0 && (
        <text x={xAt(splitIdx) - 12} y={h - 6} fill="#38bdf8" fontSize="9" fontWeight="700">{histPoints[histPoints.length - 1]?.year}</text>
      )}
      <text x={w - padR - 24} y={h - 6} fill="#d8b4fe" fontSize="9" fontWeight="700">{points[points.length - 1]?.year}</text>
    </svg>
  );
}

function TransitionSankeySvg({ transitions }) {
  const top = (transitions || []).slice(0, 4);
  if (top.length === 0) return null;

  const h = top.length * 44 + 14;
  return (
    <svg viewBox={`0 0 344 ${h}`} style={{ width: '100%', height: h, display: 'block' }}>
      {top.map((t, idx) => {
        const y = 24 + idx * 44;
        const ribbonW = Math.max(4, Math.min(13, (t.capitalShiftPct || 60) / 7));
        return (
          <g key={t.id}>
            <rect x="2" y={y - 13} width="118" height="26" rx="5" fill="rgba(244,63,94,0.16)" stroke="rgba(244,63,94,0.45)" />
            <text x="7" y={y + 3} fill="#fda4af" fontSize="8.5" fontWeight="600">
              {t.fromIndustryName.length > 18 ? `${t.fromIndustryName.slice(0, 18)}…` : t.fromIndustryName}
            </text>

            <path
              d={`M 120 ${y} C 152 ${y}, 178 ${y}, 212 ${y}`}
              fill="none"
              stroke="rgba(56,189,248,0.44)"
              strokeWidth={ribbonW}
            />
            <text x="166" y={y - 6} textAnchor="middle" fill="#38bdf8" fontSize="8.5" fontWeight="700">
              {t.capitalShiftPct}% vốn
            </text>

            <rect x="214" y={y - 13} width="128" height="26" rx="5" fill="rgba(34,197,94,0.16)" stroke="rgba(34,197,94,0.45)" />
            <text x="219" y={y + 3} fill="#86efac" fontSize="8.5" fontWeight="600">
              {t.toIndustryName.length > 20 ? `${t.toIndustryName.slice(0, 20)}…` : t.toIndustryName}
            </text>
          </g>
        );
      })}
    </svg>
  );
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

function escapeCsvCell(val) {
  let s = String(val ?? '');
  if (typeof val !== 'number' && /^[=+\-@\t\r]/.test(s)) {
    s = `'${s}`;
  } else if (typeof val !== 'number' && /^[\t\r ]*[=+\-@]/.test(s)) {
    s = `'${s}`;
  }
  return `"${s.replace(/"/g, '""')}"`;
}

const CHILD_PANEL_TABS = new Set([
  'geopolitics',
  'yield-policy',
  'shock-sim',
  'watchlist',
  'corridors',
  'yearly-shift',
  'admin-atlas'
]);

function DrawerInlineExportBridge({ config, deps }) {
  useVinaPageExport(config, deps);
  return null;
}

/**
 * Ngăn kéo Phân tích Vĩ mô bên phải (380px, mở mặc định trên desktop >=1280px) với 9 tab thương mại:
 * Sản phẩm | Khu vực | So sánh | Screener | Chuyển đổi | Dự báo 2036 | Tri thức | Lịch sử | Auto-Scan.
 */
export default function IntelligenceDrawer({
  isOpen,
  onToggleOpen,
  activeTab,
  onTabChange,
  selectedGeo,
  year,
  onYearChange,
  activeSector,
  onSelectSector,
  activeSubIndustry,
  scenario,
  analysis,
  forecast,
  investmentAdvice,
  transitions,
  transitionFilters,
  onTransitionFiltersChange,
  dossierResponse,
  knowledgeFilters,
  onKnowledgeFiltersChange,
  events,
  flows,
  allNodes,
  sectors,
  subIndustries,
  allProducts = [],
  selectedProduct,
  onSelectProduct,
  regionDetail,
  regionIndustries,
  regionLifecycle,
  onOpenMatrixModal,
  realtimeSnapshot,
  signalRConnected = false,
  onRefreshRealtime,
  onSelectGeo,
  scannerLogs,
  scannerStatus,
  busyAction,
  onSyncWorldBank,
  onRecomputeForecast,
  onAddFlowEdge,
  onReloadKnowledgePacks,
  onAnalyzeFullText,
  adminSummary,
  activeAdminTarget,
  yearlyShiftData,
  yearlyShiftLoading = false,
  yearlyShiftError = '',
  onScenarioChange,
  onFocusAdminTarget,
  onClearAdminTarget,
  onOpenYearlyShiftForTarget,
  onCorridorsChanged,
  onOpenProductDock,
  onExportReport,
  onOpenFullPage,
  onOpenCountryDeepDive
}) {
  const [subFilterQuery, setSubFilterQuery] = useState('');
  const [subSectorFilter, setSubSectorFilter] = useState('ALL');
  const [countrySubPage, setCountrySubPage] = useState(1);
  const [countrySubSize, setCountrySubSize] = useState(15);
  const [flowForm, setFlowForm] = useState({
    sourceGeoCode: 'VN-HN',
    targetGeoCode: 'VN-HN-CG-DV',
    sectorCode: 'SERVICES',
    subIndustryCode: 'AI_AUTOMATION',
    flowIntensity: 92,
    volumeBillionUsd: 18.5,
    growthRatePct: 11.2,
    directionLabel: 'Hà Nội -> P. Dịch Vọng (Luồng Tùy chỉnh)',
    narrative: 'Luồng dịch chuyển vốn và dịch vụ số được lưu trực tiếp vào DB server.'
  });

  const [docForm, setDocForm] = useState({
    title: '',
    domainPillar: 'Công nghệ & AI',
    evidenceSource: 'Báo cáo Chuyên đề',
    evidenceUrl: 'https://www.worldbank.org/en/country/vietnam',
    geoCode: 'VN',
    year: 2026,
    content: ''
  });

  // State cho Tab So sánh (Compare)
  const [compareMode, setCompareMode] = useState('regions'); // 'regions' | 'years'
  const [leftGeo, setLeftGeo] = useState('VN');
  const [rightGeo, setRightGeo] = useState('US');
  const [leftYear, setLeftYear] = useState(2026);
  const [rightYear, setRightYear] = useState(2036);
  const [compareData, setCompareData] = useState(null);
  const [compareLoading, setCompareLoading] = useState(false);

  // State cho Tab Screener
  const [screenerMinCagr, setScreenerMinCagr] = useState(12);
  const [screenerMinMargin, setScreenerMinMargin] = useState(20);
  const [screenerSector, setScreenerSector] = useState('ALL');
  const [screenerVerdict, setScreenerVerdict] = useState('ALL');
  const [screenerPage, setScreenerPage] = useState(1);
  const [screenerPageSize, setScreenerPageSize] = useState(15);

  useEffect(() => {
    setScreenerPage(1);
  }, [screenerMinCagr, screenerMinMargin, screenerSector, screenerVerdict, allProducts.length]);

  useEffect(() => {
    setCountrySubPage(1);
  }, [subFilterQuery, subSectorFilter, selectedGeo?.code]);

  useEffect(() => {
    if (activeTab !== 'compare') return;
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
  }, [activeTab, compareMode, leftGeo, rightGeo, leftYear, rightYear, year, selectedGeo]);

  const handleForecastCsvExport = () => {
    if (!forecast?.points?.length) return;
    const header = 'Year,IsForecast,IndexValue,P10,P50,P90,GrowthRatePct,GdpBillionUsd\n';
    const rows = forecast.points
      .map((p) => `${p.year},${p.isForecast},${p.indexValue},${p.p10},${p.p50},${p.p90},${p.growthRatePct},${p.gdpBillionUsd}`)
      .join('\n');
    const blob = new Blob(['\uFEFF' + header + rows], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `macroflow_${forecast.geoCode}_${forecast.sectorCode}_${forecast.scenario}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const handleScreenerCsvExport = (filteredProds, filteredSubs) => {
    const header = [
      'Loai',
      'Ma',
      'Ten_Tieng_Viet',
      'Nganh',
      'HS_Code',
      'Quy_Mo_USD_Ty',
      'Bien_LN_Pct',
      'CAGR_2036_Pct',
      'Khuyen_Nghi',
      'Thay_The_San_Pham_Cu',
      'The_He_Tiep_Theo',
      'Co_Hoi_Kinh_Doanh_Dau_Tu',
      'Bang_Chung_URL'
    ].join(',');

    const prodRows = filteredProds.map((p) =>
      [
        'SanPham',
        p.code,
        p.nameVi,
        p.sectorCode,
        p.hsCode,
        p.marketSizeUsdBn,
        p.grossMarginPct,
        p.cagr2026To2036Pct,
        p.investmentVerdict,
        p.replacesProduct,
        p.nextGenReplacement,
        p.actionableOpportunityVi,
        p.evidenceUrl
      ]
        .map(escapeCsvCell)
        .join(',')
    );

    const subRows = filteredSubs.map((s) =>
      [
        'PhanNganh',
        s.code,
        s.name,
        s.sectorCode,
        '',
        '',
        s.avgMarginPct,
        '',
        s.maturityStage,
        '',
        '',
        s.description,
        ''
      ]
        .map(escapeCsvCell)
        .join(',')
    );

    const csvText = '\uFEFF' + [header, ...prodRows, ...subRows].join('\n');
    const blob = new Blob([csvText], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `macroflow_screener_${selectedGeo?.code || 'GLOBAL'}_${year}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const handleSubmitFlow = async (e) => {
    e.preventDefault();
    await onAddFlowEdge({
      ...flowForm,
      year,
      flowIntensity: Number(flowForm.flowIntensity),
      volumeBillionUsd: Number(flowForm.volumeBillionUsd),
      growthRatePct: Number(flowForm.growthRatePct)
    });
  };

  const handleSubmitFullText = async (e) => {
    e.preventDefault();
    if (!docForm.content.trim()) return;
    await onAnalyzeFullText({
      ...docForm,
      year: Number(docForm.year)
    });
    setDocForm((prev) => ({ ...prev, title: '', content: '' }));
  };

  const toggleGeoCheckbox = (code) => {
    const current = transitionFilters.geoCodes || [];
    const next = current.includes(code)
      ? current.filter((c) => c !== code)
      : [...current, code];
    onTransitionFiltersChange({ ...transitionFilters, geoCodes: next });
  };

  const health = analysis?.serviceHealthScore ?? 0;
  const gaugeAngle = Math.min(100, Math.max(0, health));

  const visibleSubIndustries =
    activeSubIndustry !== 'ALL'
      ? subIndustries.filter((s) => s.code === activeSubIndustry)
      : activeSector !== 'ALL'
      ? subIndustries.filter((s) => s.sectorCode === activeSector)
      : subIndustries.slice(0, 8);

  const regionTopProducts = regionDetail?.topProducts || [];
  const activeProduct = selectedProduct || regionTopProducts[0] || allProducts[0] || null;
  const activeProdVerdict = activeProduct ? getVerdictStyle(activeProduct.investmentVerdict) : null;

  const eraKey = resolveEraTagForYear(year);
  const eraProducts = allProducts.filter((p) => (p.eraTag || '').toLowerCase().includes(eraKey.toLowerCase()));

  const screenerProducts = allProducts.filter((p) => {
    if (screenerSector !== 'ALL' && p.sectorCode !== screenerSector) return false;
    if (screenerVerdict !== 'ALL' && p.investmentVerdict !== screenerVerdict) return false;
    if (Number(p.cagr2026To2036Pct) < screenerMinCagr) return false;
    if (Number(p.grossMarginPct) < screenerMinMargin) return false;
    return true;
  });

  const screenerSubs = subIndustries.filter((s) => {
    if (screenerSector !== 'ALL' && s.sectorCode !== screenerSector) return false;
    if (Number(s.avgMarginPct) < screenerMinMargin) return false;
    return true;
  });

  const countryNodes = allNodes.filter((n) => n.level <= 2);
  const quickJumpCountries = [...allNodes]
    .filter((n) => n.level === -1 || n.level === 1)
    .sort((a, b) => {
      if (a.code === 'WORLD') return -1;
      if (b.code === 'WORLD') return 1;
      if (a.code === 'RU') return -1;
      if (b.code === 'RU') return 1;
      if (a.code === 'VN') return -1;
      if (b.code === 'VN') return 1;
      return (a.name || '').localeCompare(b.name || '', 'vi');
    });

  const countrySectors = regionIndustries?.sectors || [];
  const countrySubs = (regionIndustries?.subIndustries || []).filter((s) => {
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
  });
  const countryTransitions = regionIndustries?.transitions || [];
  const countryOutbound = regionIndustries?.outboundFlows || [];
  const countryInbound = regionIndustries?.inboundFlows || [];

  const pagedCountrySubs = countrySubs.slice(
    (Math.min(countrySubPage, Math.max(1, Math.ceil(countrySubs.length / countrySubSize))) - 1) * countrySubSize,
    Math.min(countrySubPage, Math.max(1, Math.ceil(countrySubs.length / countrySubSize))) * countrySubSize
  );
  const pagedScreenerProducts = screenerProducts.slice(
    (Math.min(screenerPage, Math.max(1, Math.ceil(screenerProducts.length / screenerPageSize))) - 1) * screenerPageSize,
    Math.min(screenerPage, Math.max(1, Math.ceil(screenerProducts.length / screenerPageSize))) * screenerPageSize
  );

  const getNodeLabel = (code) => {
    const found = allNodes.find((n) => n.code?.toUpperCase() === code?.toUpperCase());
    return found?.name || code;
  };

  const usesChildPanelExport = CHILD_PANEL_TABS.has(activeTab);

  const inlineExportConfig = useMemo(() => {
    if (usesChildPanelExport) return null;
    const geoCode = (selectedGeo?.code || 'WORLD').toLowerCase();
    const geoLabel = selectedGeo?.name || 'Toàn cầu';

    switch (activeTab) {
      case 'lifecycle': {
        const rows = [
          ...(regionLifecycle?.rising || []).map((x) => ['Đang lên mạnh', x.name, `${x.sharePct}%`, `+${Number(x.growthPct || 0).toFixed(1)}%`, x.reasonVi || '']),
          ...(regionLifecycle?.emerging || []).map((x) => ['Sóng mới 2027–2036', x.name, `${x.breakoutProbabilityPct}%`, `+${x.projectedCagrPct}% CAGR`, x.actionableOpportunityVi || '']),
          ...(regionLifecycle?.matured || []).map((x) => ['Đã bão hòa', x.name, `${x.sharePct}%`, `${x.growthPct}%`, x.replacedBy || '']),
          ...(regionLifecycle?.declining || []).map((x) => ['Thu hẹp / Thay thế', x.name, `${x.sharePct}%`, `${x.declineRatePct}%`, x.absorbedBy || ''])
        ];
        return {
          title: `Chu kỳ Ngành & Chuyển đổi · ${regionLifecycle?.geoName || geoLabel} (${year})`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Chu kỳ Ngành 4 Giai đoạn · ${regionLifecycle?.geoName || geoLabel} (${year})`,
            subtitle: `Tỷ lệ chuyển đổi: ${Number(regionLifecycle?.conversionSummary?.overallConversionRatePct || 0).toFixed(1)}%`,
            fileName: `chu-ky-nganh-${geoCode}-${year}.xlsx`,
            columns: ['Giai đoạn', 'Ngành / Phân ngành', 'Tỷ trọng / XS', 'Tốc độ / CAGR', 'Nhận định & Chuyển dịch'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `Chu kỳ Ngành · ${regionLifecycle?.geoName || geoLabel} (${year})`,
            subtitle: `Tỷ lệ chuyển đổi cơ cấu: ${Number(regionLifecycle?.conversionSummary?.overallConversionRatePct || 0).toFixed(1)}%`,
            fileName: `chu-ky-nganh-${geoCode}-${year}.pdf`,
            columns: ['Giai đoạn', 'Ngành', 'Tỷ trọng', 'Tăng trưởng', 'Nhận định'],
            rows
          })
        };
      }

      case 'country': {
        const secRows = countrySectors.map((s) => [
          'Nhóm ngành',
          s.sectorCode,
          s.sectorName,
          `${Number(s.sharePct || 0).toFixed(1)}%`,
          `$${Number(s.gdpBillionUsd || 0).toFixed(1)}B`,
          `${s.growthRatePct >= 0 ? '+' : ''}${Number(s.growthRatePct || 0).toFixed(1)}%`
        ]);
        const subRows = countrySubs.slice(0, 60).map((s) => [
          'Ngành con',
          s.code,
          s.name,
          `${Number(s.sharePct || 0).toFixed(1)}%`,
          s.statusLabel,
          `${s.growthRatePct >= 0 ? '+' : ''}${Number(s.growthRatePct || 0).toFixed(1)}%`
        ]);
        return {
          title: `Hồ sơ Vĩ mô & Ngành · ${geoLabel} (${year})`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Hồ sơ Cơ cấu Kinh tế ${geoLabel} (${selectedGeo?.code})`,
            subtitle: `${countrySectors.length} nhóm ngành · ${countrySubs.length} ngành con · Năm ${year}`,
            fileName: `ho-so-quoc-gia-${geoCode}-${year}.xlsx`,
            columns: ['Cấp', 'Mã', 'Tên ngành', 'Tỷ trọng (%)', 'Quy mô / Trạng thái', 'Tăng trưởng'],
            rows: [...secRows, ...subRows]
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `Cơ cấu Ngành Kinh tế ${geoLabel} (${year})`,
            subtitle: `${countrySectors.length} nhóm ngành & ${subRows.length} ngành con tiêu biểu`,
            fileName: `ho-so-quoc-gia-${geoCode}-${year}.pdf`,
            columns: ['Cấp', 'Mã', 'Ngành', 'Tỷ trọng', 'Quy mô / Trạng thái', 'Tăng trưởng'],
            rows: [...secRows, ...subRows.slice(0, 25)]
          })
        };
      }

      case 'realtime': {
        const fxRows = (realtimeSnapshot?.fxRates || []).map((f) => ['Tỷ giá FX', f.currency, f.label, Number(f.ratePerUsd || 0), 'Per 1 USD']);
        const cryptoRows = (realtimeSnapshot?.cryptoWatch || []).map((c) => ['Crypto Watch', c.symbol, c.name, `$${Number(c.priceUsd || 0).toLocaleString('en-US')}`, `${Number(c.change24hPct || 0).toFixed(2)}% (24h)`]);
        const newsRows = (realtimeSnapshot?.news || []).map((n) => ['Tin thế giới', n.source, n.title, n.publishedAt || '', n.summary || '']);
        return {
          title: 'Dữ liệu Thời gian thực FX, Web3 & Tin Kinh tế',
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: 'Realtime Telemetry: Tỷ giá FX, Crypto Watch & Tin Thế giới',
            subtitle: `Nguồn: ${realtimeSnapshot?.fxSource || 'Live'} · Cập nhật ${realtimeSnapshot?.updatedAtUtc || ''}`,
            fileName: 'macroflow-realtime-telemetry.xlsx',
            columns: ['Nhóm', 'Mã / Nguồn', 'Tên / Tiêu đề', 'Giá trị / Thời gian', 'Biến động / Tóm tắt'],
            rows: [...fxRows, ...cryptoRows, ...newsRows]
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: 'Realtime Telemetry: Tỷ giá FX & Tin Kinh tế Live',
            subtitle: `Nguồn FX: ${realtimeSnapshot?.fxSource || 'ECB / Live'}`,
            fileName: 'macroflow-realtime-telemetry.pdf',
            columns: ['Nhóm', 'Mã / Nguồn', 'Mô tả', 'Giá trị / Thời gian', 'Ghi chú'],
            rows: [...fxRows, ...cryptoRows, ...newsRows.slice(0, 12)]
          })
        };
      }

      case 'products': {
        const list = regionTopProducts.length > 0 ? regionTopProducts : allProducts.slice(0, 40);
        const rows = list.map((p) => [
          p.code,
          p.nameVi,
          p.sectorCode,
          p.hsCode || 'Dịch vụ',
          Number(p.marketSizeUsdBn || 0),
          Number(p.grossMarginPct || 0),
          Number(p.cagr2026To2036Pct || 0),
          p.investmentVerdict
        ]);
        return {
          title: `Sản phẩm Chủ lực · ${geoLabel} (${list.length} SP)`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Sản phẩm & Chuỗi Giá trị Chủ lực — ${geoLabel}`,
            subtitle: `Tổng ${rows.length} sản phẩm chiến lược`,
            fileName: `san-pham-chu-luc-${geoCode}.xlsx`,
            columns: ['Mã SP', 'Tên sản phẩm', 'Ngành', 'HS Code', 'Quy mô ($B)', 'Biên LN (%)', 'CAGR 26-36 (%)', 'Khuyến nghị'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `Sản phẩm Chiến lược — ${geoLabel}`,
            subtitle: `${rows.length} sản phẩm chủ lực`,
            fileName: `san-pham-chu-luc-${geoCode}.pdf`,
            columns: ['Mã', 'Tên sản phẩm', 'Ngành', 'Quy mô ($B)', 'Biên LN (%)', 'CAGR (%)', 'Khuyến nghị'],
            rows: rows.map((r) => [r[0], r[1], r[2], `$${r[4]}B`, `${r[5]}%`, `+${r[6]}%`, r[7]])
          })
        };
      }

      case 'services': {
        const driverRows = (analysis?.crossSectorElasticity || []).map((x) => [
          'Tác động liên ngành',
          x.sectorCode,
          x.sectorName,
          Number(x.contributionScore || 0),
          `${x.growthRatePct >= 0 ? '+' : ''}${Number(x.growthRatePct || 0).toFixed(1)}%`
        ]);
        const advRows = (investmentAdvice?.topInvest || []).map((x) => [
          'Khuyến nghị đầu tư',
          x.subIndustryCode,
          x.subIndustryName,
          Number(x.investmentScore || 0),
          x.rationale || ''
        ]);
        return {
          title: `Khu vực Dịch vụ & Cố vấn Đầu tư · ${geoLabel}`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Phân tích Ngành Dịch vụ (${health.toFixed(1)}/100) & Khuyến nghị — ${geoLabel}`,
            subtitle: `Năm ${year} · Kịch bản ${scenario}`,
            fileName: `suc-khoe-dich-vu-${geoCode}-${year}.xlsx`,
            columns: ['Phân hệ', 'Mã', 'Ngành / Phân ngành', 'Điểm đánh giá', 'Tăng trưởng / Luận điểm'],
            rows: [...driverRows, ...advRows]
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `Sức khỏe Dịch vụ (${health.toFixed(1)}đ) & Đầu tư — ${geoLabel}`,
            subtitle: `Năm ${year} · ${analysis?.executiveNarrative || ''}`.slice(0, 140),
            fileName: `suc-khoe-dich-vu-${geoCode}-${year}.pdf`,
            columns: ['Loại', 'Mã', 'Tên', 'Điểm', 'Tác động / Luận điểm'],
            rows: [...driverRows, ...advRows]
          })
        };
      }

      case 'compare': {
        const labelA = compareData ? `${compareData.gA} (${formatDisplayYear(compareData.yA)})` : leftGeo;
        const labelB = compareData ? `${compareData.gB} (${formatDisplayYear(compareData.yB)})` : rightGeo;
        const rows = sectors.map((sec) => {
          const mA = (compareData?.aMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
          const mB = (compareData?.bMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
          return [sec.name, Math.round(mA), Math.round(mB), Math.round(mA - mB)];
        });
        return {
          title: `So sánh Vĩ mô ${labelA} vs ${labelB}`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Đối chiếu Chỉ số 9 Ngành: ${labelA} vs ${labelB}`,
            subtitle: `Chế độ so sánh: ${compareMode}`,
            fileName: `so-sanh-${geoCode}-${compareMode}.xlsx`,
            columns: ['Nhóm ngành', labelA, labelB, 'Chênh lệch (A - B)'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `So sánh Cơ cấu Ngành: ${labelA} vs ${labelB}`,
            subtitle: `Sức khỏe DV: ${(compareData?.aSvc?.serviceHealthScore ?? 0).toFixed(1)} vs ${(compareData?.bSvc?.serviceHealthScore ?? 0).toFixed(1)}`,
            fileName: `so-sanh-${geoCode}-${compareMode}.pdf`,
            columns: ['Nhóm ngành', labelA, labelB, 'Delta'],
            rows
          })
        };
      }

      case 'screener': {
        const rows = screenerProducts.map((p) => [
          p.code,
          p.nameVi,
          p.sectorCode,
          p.hsCode || 'Dịch vụ',
          Number(p.marketSizeUsdBn || 0),
          Number(p.grossMarginPct || 0),
          Number(p.cagr2026To2036Pct || 0),
          p.investmentVerdict
        ]);
        return {
          title: `Screener Cơ hội Đầu tư (${screenerProducts.length} SP)`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: 'Screener Cơ hội Đầu tư Chiến lược',
            subtitle: `CAGR >= ${screenerMinCagr}% · Biên LN >= ${screenerMinMargin}% · Ngành: ${screenerSector}`,
            fileName: `screener-dau-tu-${geoCode}-${year}.xlsx`,
            columns: ['Mã SP', 'Tên sản phẩm', 'Ngành', 'HS Code', 'Quy mô ($B)', 'Biên LN (%)', 'CAGR (%)', 'Khuyến nghị'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: 'Screener Cơ hội Đầu tư (2026–2036)',
            subtitle: `${screenerProducts.length} sản phẩm đạt chuẩn lọc`,
            fileName: `screener-dau-tu-${geoCode}-${year}.pdf`,
            columns: ['Mã', 'Sản phẩm', 'Ngành', 'Biên LN', 'CAGR', 'Khuyến nghị'],
            rows: rows.slice(0, 50).map((r) => [r[0], r[1], r[2], `${r[5]}%`, `+${r[6]}%`, r[7]])
          })
        };
      }

      case 'transitions': {
        const rows = transitions.map((t) => [
          t.geoCode,
          `${formatDisplayYear(t.fromYear)} -> ${formatDisplayYear(t.toYear)}`,
          t.substitutionType,
          t.fromIndustryName,
          t.toIndustryName,
          `${t.capitalShiftPct}%`,
          t.mechanism
        ]);
        return {
          title: `Chuyển đổi & Thay thế Ngành (${transitions.length} dịch chuyển)`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: 'Bản đồ Chuyển đổi & Thay thế Ngành Kinh tế',
            subtitle: `Giai đoạn ${transitionFilters.fromYear} -> ${transitionFilters.toYear}`,
            fileName: 'dich-chuyen-thay-the-nganh.xlsx',
            columns: ['Địa bàn', 'Giai đoạn', 'Loại', 'Ngành cũ', 'Ngành mới', 'Vốn chuyển', 'Cơ chế chuyển đổi'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: 'Dịch chuyển & Thay thế Ngành Kinh tế',
            subtitle: `${transitions.length} dịch chuyển cơ cấu trọng yếu`,
            fileName: 'dich-chuyen-thay-the-nganh.pdf',
            columns: ['Vùng', 'Giai đoạn', 'Ngành cũ', 'Ngành mới', 'Vốn'],
            rows: rows.slice(0, 45).map((r) => [r[0], r[1], r[3], r[4], r[5]])
          })
        };
      }

      case 'forecast': {
        const pts = forecast?.points || [];
        const rows = pts.map((p) => [
          p.year,
          p.isForecast ? 'Dự báo' : 'Hiện trạng',
          Number(p.p10 || 0).toFixed(1),
          Number(p.p50 || 0).toFixed(1),
          Number(p.p90 || 0).toFixed(1),
          `${p.growthRatePct >= 0 ? '+' : ''}${Number(p.growthRatePct || 0).toFixed(2)}%`,
          Number(p.gdpBillionUsd || 0).toFixed(1)
        ]);
        return {
          title: `Dự báo 10 Năm (${forecast?.sectorName || activeSector})`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Dự báo P10/P50/P90 (2027–2036) — ${geoLabel}`,
            subtitle: `Ngành: ${forecast?.sectorName || activeSector} · Kịch bản: ${scenario}`,
            fileName: `du-bao-10-nam-${geoCode}-${scenario}.xlsx`,
            columns: ['Năm', 'Loại', 'P10 Thấp', 'P50 Cơ sở', 'P90 Cao', 'Tăng trưởng YoY', 'Quy mô GDP ($B)'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `Dự báo Dòng vốn 10 Năm — ${geoLabel}`,
            subtitle: `Ngành: ${forecast?.sectorName || activeSector} · Kịch bản ${scenario.toUpperCase()}`,
            fileName: `du-bao-10-nam-${geoCode}-${scenario}.pdf`,
            columns: ['Năm', 'Loại', 'P10', 'P50', 'P90', 'YoY', 'GDP ($B)'],
            rows
          })
        };
      }

      case 'knowledge': {
        const list = dossierResponse?.dossiers || [];
        const rows = list.map((d) => [d.domainPillar, d.geoCode, d.yearRange, d.title, d.emergingOpportunities, d.evidenceSource]);
        return {
          title: `Kho Tri thức Địa kinh tế (${list.length} hồ sơ)`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: 'Kho Tri thức Toàn văn Địa kinh tế Toàn cầu',
            subtitle: `Trụ cột: ${knowledgeFilters.pillar} · ${list.length} hồ sơ`,
            fileName: 'kho-tri-thuc-dia-kinh-te.xlsx',
            columns: ['Trụ cột', 'Vùng', 'Giai đoạn', 'Tiêu đề hồ sơ', 'Cơ hội mới nổi', 'Nguồn chứng cứ'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: 'Kho Tri thức Địa kinh tế Toàn cầu',
            subtitle: `${list.length} hồ sơ nghiên cứu toàn văn`,
            fileName: 'kho-tri-thuc-dia-kinh-te.pdf',
            columns: ['Trụ cột', 'Vùng', 'Giai đoạn', 'Tiêu đề', 'Cơ hội mới'],
            rows: rows.slice(0, 40).map((r) => [r[0], r[1], r[2], r[3], r[4]])
          })
        };
      }

      case 'history': {
        const rows = (events || []).map((ev) => [formatDisplayYear(ev.year), ev.era, ev.sectorCode, ev.title, ev.impactOnServices]);
        return {
          title: `Cột mốc Lịch sử Kinh tế (${formatDisplayYear(year)})`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: `Cột mốc Lịch sử Kinh tế quanh ${formatDisplayYear(year)}`,
            subtitle: `Địa bàn: ${geoLabel} · Thời kỳ ${eraKey}`,
            fileName: `lich-su-kinh-te-${year}.xlsx`,
            columns: ['Năm', 'Thời kỳ', 'Ngành', 'Sự kiện lịch sử', 'Tác động lên Dịch vụ & Vốn'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: `Cột mốc Lịch sử quanh ${formatDisplayYear(year)}`,
            subtitle: `Địa bàn: ${geoLabel} · ${rows.length} sự kiện`,
            fileName: `lich-su-kinh-te-${year}.pdf`,
            columns: ['Năm', 'Thời kỳ', 'Ngành', 'Sự kiện', 'Tác động'],
            rows
          })
        };
      }

      case 'scanner': {
        const rows = (scannerLogs || []).map((l) => [l.id, l.sourceName, l.status, l.recordsUpdated ?? 0, l.message]);
        return {
          title: `World Bank Auto-Scan (${rows.length} nhật ký)`,
          onExportExcel: () => downloadMacroTableExport('xlsx', {
            title: 'Nhật ký Quét Dữ liệu World Bank & Knowledge Packs',
            subtitle: `Tổng lượt quét: ${scannerStatus?.totalScans ?? rows.length}`,
            fileName: 'worldbank-scanner-logs.xlsx',
            columns: ['ID', 'Nguồn quét', 'Trạng thái', 'Bản ghi cập nhật', 'Chi tiết'],
            rows
          }),
          onExportPdf: () => downloadMacroTableExport('pdf', {
            title: 'Nhật ký Auto-Scan World Bank',
            subtitle: `Tổng lượt quét: ${scannerStatus?.totalScans ?? rows.length}`,
            fileName: 'worldbank-scanner-logs.pdf',
            columns: ['ID', 'Nguồn', 'Trạng thái', 'Cập nhật', 'Thông điệp'],
            rows
          })
        };
      }

      default:
        return null;
    }
  }, [
    usesChildPanelExport,
    activeTab,
    selectedGeo,
    year,
    scenario,
    activeSector,
    regionLifecycle,
    countrySectors,
    countrySubs,
    realtimeSnapshot,
    regionTopProducts,
    allProducts,
    analysis,
    investmentAdvice,
    health,
    compareMode,
    compareData,
    leftGeo,
    rightGeo,
    sectors,
    screenerProducts,
    screenerMinCagr,
    screenerMinMargin,
    screenerSector,
    transitions,
    transitionFilters.fromYear,
    transitionFilters.toYear,
    forecast,
    dossierResponse,
    knowledgeFilters.pillar,
    events,
    eraKey,
    scannerLogs,
    scannerStatus
  ]);

  return (
    <>
      {!usesChildPanelExport && (
        <DrawerInlineExportBridge config={inlineExportConfig} deps={[inlineExportConfig]} />
      )}
      {!isOpen && (
        <button
          type="button"
          data-testid="drawer-open-btn"
          className="pill-btn primary drawer-toggle-pill"
          onClick={onToggleOpen}
        >
          📊 Phân tích Vĩ mô
        </button>
      )}

      <aside
        className={`intel-drawer glass-panel ${isOpen ? '' : 'collapsed'}`}
        data-testid="intel-drawer"
      >
        <div className="dock-header" style={{ flexWrap: 'wrap', gap: 6 }}>
          <div style={{ minWidth: 0, flex: 1 }}>
            <div style={{ fontSize: 13.5, fontWeight: 800, color: '#f8fafc', display: 'flex', alignItems: 'center', gap: 6 }} data-testid="selected-geo-name">
              <span>{selectedGeo?.name || 'Toàn cầu'}</span>
              <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.18)', color: '#38bdf8' }}>
                {selectedGeo?.code || 'WORLD'}
              </span>
            </div>
            <div style={{ fontSize: 10.5, color: '#94a3b8' }}>
              Mốc: {formatDisplayYear(year)} · Dân số: {selectedGeo?.population ? `${(selectedGeo.population / 1_000_000).toFixed(1)}M` : '—'} · {selectedGeo?.currencyCode || 'USD'}
            </div>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
            <select
              data-testid="country-quick-jump"
              className="atlas-select"
              style={{ width: 138, padding: '3px 6px', fontSize: 11 }}
              value={quickJumpCountries.some((c) => c.code === selectedGeo?.code) ? selectedGeo.code : ''}
              onChange={(e) => {
                if (e.target.value && onSelectGeo) {
                  onSelectGeo(e.target.value);
                  onTabChange('lifecycle');
                }
              }}
              title="Nhảy nhanh tới 46+ quốc gia hoặc Toàn cầu"
            >
              <option value="">🌐 Chọn Quốc gia...</option>
              {quickJumpCountries.map((c) => (
                <option key={`qj-${c.code}`} value={c.code}>
                  {c.name} ({c.code})
                </option>
              ))}
            </select>
            <button
              type="button"
              data-testid="drawer-close-btn"
              className="icon-close-btn"
              title="Thu gọn Bảng Phân tích"
              onClick={onToggleOpen}
            >
              ▶
            </button>
          </div>
        </div>

        <div className="drawer-fullpage-cta" data-testid="drawer-fullpage-cta">
          <button
            type="button"
            data-testid="drawer-expand-fullpage-btn"
            className="pill-btn primary mf-hud-expand-btn"
            onClick={() => onOpenFullPage?.(activeTab)}
            title="Mở toàn trang phân tích 1440px (không còn bó hẹp 380px)"
          >
            <span>Mở toàn trang phân tích ↗</span>
          </button>
          <button
            type="button"
            data-testid="drawer-country-deepdive-btn"
            className="pill-btn mf-hud-country-btn"
            onClick={() => onOpenCountryDeepDive?.(selectedGeo?.code === 'WORLD' ? 'VN' : (selectedGeo?.code || 'VN'))}
            title="Mở trang Phân tích Quốc gia Toàn diện 6 tab"
          >
            🌍 Hồ sơ {selectedGeo?.code === 'WORLD' ? 'VN' : (selectedGeo?.code || 'VN')}
          </button>
        </div>

        <div className="drawer-tabs-dense">
          {DRAWER_TABS.map((tab) => (
            <button
              key={tab.id}
              type="button"
              data-testid={`tab-${tab.id}`}
              className={`drawer-tab ${activeTab === tab.id ? 'active' : ''}`}
              onClick={() => onTabChange(tab.id)}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <div className="drawer-body">
          {activeTab !== 'geopolitics' && activeTab !== 'services' && activeTab !== 'yearly-shift' && !(activeTab === 'lifecycle' && (year >= 2027 || activeSector === 'SERVICES')) && (
          <div className="atlas-wf-wrap">
            <VinaWorkflowMap
              compact
              title="Luồng Tình báo Vĩ mô & Thương mại Toàn cầu (6 Bước)"
              subtitle="Bấm vào từng bước để mở trực tiếp Dữ liệu Live, Bản đồ Dòng chảy, Lợi suất, CBAM/Sốc, Rủi ro Hành lang hoặc Xuất BI."
              activeStepId={
                activeTab === 'realtime' ? 'mf-b1-live'
                  : activeTab === 'corridors' ? 'mf-b2-flows'
                    : activeTab === 'yield-policy' ? 'mf-b3-yield'
                      : activeTab === 'shock-sim' ? 'mf-b4-cbam'
                        : activeTab === 'watchlist' ? 'mf-b5-risk'
                          : 'mf-b1-live'
              }
              steps={[
                {
                  id: 'mf-b1-live',
                  stepNo: 1,
                  phase: 'input',
                  title: 'Dữ liệu Vĩ mô 10 Nền kinh tế & Tỷ giá Live',
                  subtitle: 'Đồng bộ tỷ giá FX trực tiếp, BTC/ETH & tin vĩ mô thế giới',
                  role: 'Phân tích',
                  countLabel: signalRConnected ? 'LIVE' : 'Sync',
                  status: 'ok',
                  action: () => onTabChange('realtime')
                },
                {
                  id: 'mf-b2-flows',
                  stepNo: 2,
                  phase: 'process',
                  title: 'Bản đồ Dòng chảy Thương mại & Sản phẩm',
                  subtitle: 'Quét 92 sản phẩm, 9 ngành & hành lang dịch chuyển vốn',
                  role: 'Nghiên cứu',
                  count: allProducts.length || 92,
                  countLabel: 'SP',
                  status: 'ok',
                  passLabel: 'Xem Hồ sơ Sản phẩm',
                  passRoute: 'products',
                  failLabel: 'Kiểm tra Rủi ro Hành lang',
                  failRoute: 'watchlist',
                  action: () => {
                    onTabChange('corridors');
                    onOpenProductDock?.();
                  }
                },
                {
                  id: 'mf-b3-yield',
                  stepNo: 3,
                  phase: 'process',
                  title: 'Đường cong Lợi suất & Chu kỳ Lãi suất',
                  subtitle: 'Theo dõi đường cong lợi suất & lãi suất điều hành NHTW',
                  role: 'Tài chính',
                  countLabel: '10 NHTW',
                  status: 'ok',
                  action: () => onTabChange('yield-policy')
                },
                {
                  id: 'mf-b4-cbam',
                  stepNo: 4,
                  phase: 'approve',
                  title: 'Thuế quan FTA, EU CBAM 2026 & Kịch bản',
                  subtitle: 'Mô phỏng cú sốc thuế quan, CBAM & chi phí logistics',
                  role: 'Chiến lược',
                  countLabel: 'CBAM',
                  status: 'warn',
                  passLabel: 'Đạt chuẩn CBAM → Hành lang',
                  passRoute: 'corridors',
                  failLabel: 'Vượt ngưỡng → Watchlist',
                  failRoute: 'watchlist',
                  action: () => onTabChange('shock-sim')
                },
                {
                  id: 'mf-b5-risk',
                  stepNo: 5,
                  phase: 'finance',
                  title: 'Đánh giá Rủi ro Hành lang & Landed Cost',
                  subtitle: 'Cảnh báo tỷ giá, cước biển & chi phí về tay theo tuyến',
                  role: 'Chuỗi cung ứng',
                  countLabel: 'Watchlist',
                  status: 'ok',
                  passLabel: 'Đạt ngưỡng → Auto-Scan BI',
                  passRoute: 'scanner',
                  failLabel: 'Bật Sốc Vĩ mô ứng phó',
                  failRoute: 'shock-sim',
                  action: () => onTabChange('watchlist')
                },
                {
                  id: 'mf-b6-bi',
                  stepNo: 6,
                  phase: 'done',
                  title: 'Xuất Báo cáo Điều hành Excel/PDF',
                  subtitle: 'Mở ma trận 46 QG & xuất báo cáo Excel/PDF cho Ban GĐ',
                  role: 'Ban GĐ',
                  countLabel: 'BI 46 QG',
                  status: 'ok',
                  action: () => {
                    onOpenMatrixModal?.();
                    onExportReport?.('xlsx');
                  }
                }
              ]}
              onSelectStep={(step) => {
                if (!step) return;
                if (step.route && DRAWER_TABS.some((d) => d.id === step.route)) {
                  onTabChange(step.route);
                  return;
                }
                step.action?.();
              }}
            />
          </div>
          )}

          {activeTab === 'geopolitics' && (
            <GeopoliticalLeadershipPanel
              year={year}
              onYearChange={onYearChange}
              selectedGeoCode={selectedGeo?.code || 'VN'}
              onSelectGeo={onSelectGeo}
            />
          )}

          {activeTab === 'yield-policy' && (
            <YieldCurvePolicyPanel onSelectGeo={onSelectGeo} />
          )}

          {activeTab === 'shock-sim' && (
            <ShockSimulatorPanel selectedGeoCode={selectedGeo?.code || 'VN'} year={year} />
          )}

          {activeTab === 'watchlist' && <WatchlistPanel />}

          {activeTab === 'corridors' && (
            <CorridorsPanel sectors={sectors} year={year} onCorridorsChanged={onCorridorsChanged} />
          )}

          {/* TAB MẶC ĐỊNH: CHU KỲ 4 GIAI ĐOẠN, TỶ LỆ CHUYỂN ĐỔI & SANKEY */}
          {activeTab === 'lifecycle' && (
            <>
              {(year >= 2027 || activeSector === 'SERVICES') && (
                <ServiceSectorShiftPanel
                  shifts={analysis?.serviceSubSectorShifts}
                  year={year}
                  scenario={scenario}
                  geoName={selectedGeo?.name || 'Việt Nam'}
                  highlighted
                  onYearChange={onYearChange}
                  onSelectServiceSector={() => onSelectSector && onSelectSector('SERVICES')}
                />
              )}

              <div className="card-box lifecycle-hero-card" data-testid="lifecycle-hero-card">
                <div className="card-title" style={{ marginBottom: 6 }}>
                  <span>Chu kỳ Ngành · {regionLifecycle?.geoName || selectedGeo?.name || 'Toàn cầu'}</span>
                  <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.2)', color: '#34d399', border: '1px solid rgba(16,185,129,0.5)' }}>
                    {year}
                  </span>
                </div>

                <div className="kpi-grid-3" style={{ marginBottom: 8 }}>
                  <div className="kpi-mini-box" style={{ borderColor: 'rgba(16,185,129,0.4)' }}>
                    <div className="kpi-mini-lbl">Tỷ lệ chuyển đổi</div>
                    <div className="kpi-mini-val" data-testid="lifecycle-conversion-rate" style={{ color: '#34d399', fontSize: 15 }}>
                      {Number(regionLifecycle?.conversionSummary?.overallConversionRatePct || 0).toFixed(1)}%
                    </div>
                  </div>
                  <div className="kpi-mini-box" style={{ borderColor: 'rgba(245,158,11,0.4)' }}>
                    <div className="kpi-mini-lbl">Vốn dịch chuyển</div>
                    <div className="kpi-mini-val" data-testid="lifecycle-capital-shifted" style={{ color: '#fbbf24', fontSize: 15 }}>
                      ${Number(regionLifecycle?.conversionSummary?.capitalShiftedUsdBn || 0).toLocaleString('en-US', { maximumFractionDigits: 1 })}B
                    </div>
                  </div>
                  <div className="kpi-mini-box" style={{ borderColor: 'rgba(56,189,248,0.4)' }}>
                    <div className="kpi-mini-lbl">Nhân lực chuyển</div>
                    <div className="kpi-mini-val" style={{ color: '#38bdf8', fontSize: 15 }}>
                      {Number(regionLifecycle?.conversionSummary?.laborShiftedPct || 0).toFixed(1)}%
                    </div>
                  </div>
                </div>

                <p style={{ fontSize: 11, color: '#e2e8f0', margin: '0 0 8px', lineHeight: 1.45 }}>
                  {regionLifecycle?.conversionSummary?.dominantShiftHeadlineVi || 'Đang tải cấu trúc chuyển đổi ngành của quốc gia...'}
                </p>

                <button
                  type="button"
                  data-testid="drawer-open-matrix-btn"
                  className="pill-btn primary"
                  style={{ width: '100%', justifyContent: 'center', fontWeight: 700, padding: '7px 10px' }}
                  onClick={() => onOpenMatrixModal && onOpenMatrixModal()}
                >
                  📊 Mở Toàn cảnh Sankey &amp; Ma trận 46 Quốc gia
                </button>
              </div>

              {/* Biểu đồ Sankey SVG Tương tác ngay trong Panel */}
              <div className="card-box" data-testid="lifecycle-sankey-card">
                <div className="card-title">
                  <span>Sankey Chuyển đổi Vốn &amp; Cơ cấu (%)</span>
                  <span style={{ color: '#38bdf8' }}>{regionLifecycle?.sankeyLinks?.length || 0} luồng</span>
                </div>
                <SankeyConversionChart
                  links={regionLifecycle?.sankeyLinks || []}
                  geoName={regionLifecycle?.geoName || selectedGeo?.name || 'Toàn cầu'}
                />
              </div>

              {/* 1. 🟢 ĐANG LÊN MẠNH (2024–2026) */}
              <div className="card-box" data-testid="lifecycle-rising-card" style={{ borderColor: 'rgba(16,185,129,0.35)' }}>
                <div className="card-title">
                  <span style={{ color: '#34d399' }}>🟢 ĐANG LÊN MẠNH · 2024–2026</span>
                  <span style={{ color: '#34d399' }}>{regionLifecycle?.rising?.length || 0} ngành</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {(regionLifecycle?.rising || []).map((item, idx) => (
                    <div key={`ris-${idx}`} className="lifecycle-item-card rising">
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 6 }}>
                        <span style={{ fontWeight: 700, color: '#f8fafc', fontSize: 11.5 }}>{item.name}</span>
                        <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.2)', color: '#34d399', flexShrink: 0 }}>
                          +{Number(item.growthPct || 0).toFixed(1)}%
                        </span>
                      </div>
                      <div style={{ display: 'flex', gap: 10, fontSize: 10, color: '#cbd5e1', marginTop: 3, flexWrap: 'wrap' }}>
                        <span>Tỷ trọng: <strong style={{ color: '#38bdf8' }}>{item.sharePct}%</strong></span>
                        <span>Hút vốn: <strong style={{ color: '#34d399' }}>{item.inflowConversionPct}%</strong></span>
                        <span>Biên LN: <strong style={{ color: '#fbbf24' }}>{item.grossMarginPct}%</strong></span>
                      </div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8', marginTop: 3, lineHeight: 1.38 }}>{item.reasonVi}</div>
                      {safeHttpsUrl(item.evidenceUrl) && (
                        <a href={safeHttpsUrl(item.evidenceUrl)} target="_blank" rel="noopener noreferrer" style={{ fontSize: 10, color: '#38bdf8', fontWeight: 700, textDecoration: 'none', display: 'inline-block', marginTop: 3 }}>
                          Nguồn thực chứng ↗
                        </a>
                      )}
                    </div>
                  ))}
                </div>
              </div>

              {/* 2. 🚀 CÓ THỂ LÊN · SÓNG 2027–2036 */}
              <div className="card-box" data-testid="lifecycle-emerging-card" style={{ borderColor: 'rgba(168,85,247,0.38)' }}>
                <div className="card-title">
                  <span style={{ color: '#d8b4fe' }}>🚀 CÓ THỂ LÊN · SÓNG 2027–2036</span>
                  <span style={{ color: '#d8b4fe' }}>{regionLifecycle?.emerging?.length || 0} ngành</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {(regionLifecycle?.emerging || []).map((item, idx) => {
                    const isGlobalWatch = item.investmentVerdict === 'THEO DÕI TOÀN CẦU';
                    return (
                      <div key={`emg-${idx}`} className="lifecycle-item-card emerging">
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 6 }}>
                          <span style={{ fontWeight: 700, color: '#f8fafc', fontSize: 11.5 }}>{item.name}</span>
                          <span
                            className="badge-tag"
                            style={{
                              background: isGlobalWatch ? 'rgba(56,189,248,0.2)' : 'rgba(168,85,247,0.24)',
                              color: isGlobalWatch ? '#38bdf8' : '#e9d5ff',
                              flexShrink: 0
                            }}
                          >
                            {item.investmentVerdict}
                          </span>
                        </div>
                        <div style={{ display: 'flex', gap: 10, fontSize: 10, color: '#cbd5e1', marginTop: 3, flexWrap: 'wrap' }}>
                          <span>Xác suất bứt phá: <strong style={{ color: '#d8b4fe' }}>{item.breakoutProbabilityPct}%</strong></span>
                          <span>CAGR: <strong style={{ color: '#4ade80' }}>+{item.projectedCagrPct}%</strong></span>
                          <span>Vốn: <strong style={{ color: '#fbbf24' }}>{item.capitalTier}</strong></span>
                        </div>
                        <div style={{ fontSize: 10, color: '#fda4af', marginTop: 3 }}>
                          <strong>Thay thế:</strong> {item.replacesWhat}
                        </div>
                        <div style={{ fontSize: 10.5, color: '#cbd5e1', marginTop: 2, lineHeight: 1.38 }}>
                          {item.actionableOpportunityVi}
                        </div>
                        {safeHttpsUrl(item.evidenceUrl) && (
                          <a href={safeHttpsUrl(item.evidenceUrl)} target="_blank" rel="noopener noreferrer" style={{ fontSize: 10, color: '#38bdf8', fontWeight: 700, textDecoration: 'none', display: 'inline-block', marginTop: 3 }}>
                            Tài liệu triển vọng ↗
                          </a>
                        )}
                      </div>
                    );
                  })}
                </div>
              </div>

              {/* 3. 🔵 ĐÃ LÊN / ĐỈNH CHU KỲ */}
              <div className="card-box" data-testid="lifecycle-matured-card" style={{ borderColor: 'rgba(56,189,248,0.32)' }}>
                <div className="card-title">
                  <span style={{ color: '#7dd3fc' }}>🔵 ĐÃ LÊN / BÃO HÒA CHU KỲ</span>
                  <span style={{ color: '#7dd3fc' }}>{regionLifecycle?.matured?.length || 0} ngành</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {(regionLifecycle?.matured || []).map((item, idx) => (
                    <div key={`mat-${idx}`} className="lifecycle-item-card matured">
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 6 }}>
                        <span style={{ fontWeight: 700, color: '#f8fafc', fontSize: 11.5 }}>{item.name}</span>
                        <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.18)', color: '#7dd3fc', flexShrink: 0 }}>
                          Chuyển {item.outflowConversionPct}%
                        </span>
                      </div>
                      <div style={{ display: 'flex', gap: 10, fontSize: 10, color: '#cbd5e1', marginTop: 3 }}>
                        <span>Tỷ trọng: <strong>{item.sharePct}%</strong></span>
                        <span>Tăng trưởng: <strong style={{ color: item.growthPct >= 0 ? '#93c5fd' : '#fda4af' }}>{item.growthPct >= 0 ? '+' : ''}{item.growthPct}%</strong></span>
                      </div>
                      <div style={{ fontSize: 10, color: '#86efac', marginTop: 3 }}>
                        <strong>Đang nhường chỗ cho:</strong> {item.replacedBy}
                      </div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8', marginTop: 2, lineHeight: 1.38 }}>{item.reasonVi}</div>
                    </div>
                  ))}
                </div>
              </div>

              {/* 4. 🔴 ĐANG THU HẸP / BỊ THAY THẾ */}
              <div className="card-box" data-testid="lifecycle-declining-card" style={{ borderColor: 'rgba(244,63,94,0.35)' }}>
                <div className="card-title">
                  <span style={{ color: '#fda4af' }}>🔴 ĐANG THU HẸP / BỊ THAY THẾ</span>
                  <span style={{ color: '#fda4af' }}>{regionLifecycle?.declining?.length || 0} ngành</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {(regionLifecycle?.declining || []).map((item, idx) => (
                    <div key={`dec-${idx}`} className="lifecycle-item-card declining">
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 6 }}>
                        <span style={{ fontWeight: 700, color: '#f8fafc', fontSize: 11.5 }}>{item.name}</span>
                        <span className="badge-tag" style={{ background: 'rgba(244,63,94,0.2)', color: '#fda4af', flexShrink: 0 }}>
                          {Number(item.declineRatePct || 0).toFixed(1)}%
                        </span>
                      </div>
                      <div style={{ fontSize: 10, color: '#cbd5e1', marginTop: 3 }}>
                        <span>Tỷ trọng còn: <strong>{item.sharePct}%</strong> · Hấp thụ bởi <strong style={{ color: '#34d399' }}>{item.absorbedBy} ({item.absorptionRatePct}%)</strong></span>
                      </div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8', marginTop: 2, lineHeight: 1.38 }}>{item.reasonVi}</div>
                    </div>
                  ))}
                </div>
              </div>
            </>
          )}

          {/* TAB #2: DỰ BÁO CHUYỂN DỊCH CƠ CẤU TỪNG NĂM (2026–2036) */}
          {activeTab === 'yearly-shift' && (
            <YearlyShiftPanel
              data={yearlyShiftData}
              loading={yearlyShiftLoading}
              error={yearlyShiftError}
              scenario={scenario}
              onScenarioChange={onScenarioChange}
              timelineYear={year}
              onYearChange={onYearChange}
              serviceSubSectorShifts={analysis?.serviceSubSectorShifts}
              onSelectServiceSector={() => onSelectSector && onSelectSector('SERVICES')}
              onFocusAdminTarget={onFocusAdminTarget}
              selectedGeo={selectedGeo}
              activeAdminTarget={activeAdminTarget}
              onClearAdminTarget={onClearAdminTarget}
            />
          )}

          {/* TAB #3: XÃ/PHƯỜNG & ĐÍCH VỐN (10.051 XÃ/PHƯỜNG VN + 46 QG + 195 QG OSM LIVE) */}
          {activeTab === 'admin-atlas' && (
            <AdminAtlasPanel
              adminSummary={adminSummary}
              allNodes={allNodes}
              selectedGeo={selectedGeo}
              year={year}
              activeAdminTarget={activeAdminTarget}
              yearlyShiftData={yearlyShiftData}
              yearlyShiftLoading={yearlyShiftLoading}
              onSelectAdminLocation={(target) => onFocusAdminTarget && onFocusAdminTarget(target, { switchToYearly: false })}
              onOpenYearlyShiftForTarget={onOpenYearlyShiftForTarget}
            />
          )}

          {/* TAB CHI TIẾT QUỐC GIA / TOÀN CẦU */}
          {activeTab === 'country' && (
            <>
              <div className="card-box" data-testid="country-overview-card">
                <div className="card-title">
                  <span>Tổng quan Kinh tế {regionIndustries?.region?.name || selectedGeo?.name || 'Toàn cầu'}</span>
                  <span style={{ color: '#4ade80' }}>
                    {(regionIndustries?.avgGrowthRatePct ?? 0) >= 0 ? '+' : ''}
                    {(regionIndustries?.avgGrowthRatePct ?? 0).toFixed(1)}% YoY
                  </span>
                </div>
                <div className="kpi-grid-3" style={{ marginBottom: 8 }}>
                  <div className="kpi-mini-box">
                    <div className="kpi-mini-lbl">Tổng GDP ({regionIndustries?.year || year})</div>
                    <div className="kpi-mini-val" style={{ color: '#38bdf8' }}>
                      ${Number(regionIndustries?.totalGdpBillionUsd || 0).toLocaleString('en-US', { maximumFractionDigits: 0 })}B
                    </div>
                  </div>
                  <div className="kpi-mini-box">
                    <div className="kpi-mini-lbl">Dân số</div>
                    <div className="kpi-mini-val">
                      {selectedGeo?.population
                        ? selectedGeo.population >= 1_000_000_000
                          ? `${(selectedGeo.population / 1_000_000_000).toFixed(2)}B`
                          : `${(selectedGeo.population / 1_000_000).toFixed(1)}M`
                        : '—'}
                    </div>
                  </div>
                  <div className="kpi-mini-box">
                    <div className="kpi-mini-lbl">Tiền tệ</div>
                    <div className="kpi-mini-val" style={{ color: '#fbbf24' }}>{selectedGeo?.currencyCode || 'USD'}</div>
                  </div>
                </div>
                <p style={{ fontSize: 11, color: '#cbd5e1', margin: 0, lineHeight: 1.45 }}>
                  {regionIndustries?.region?.summary || selectedGeo?.summary}
                </p>
              </div>

              {/* Cơ cấu nhóm ngành (%) */}
              <div className="card-box" data-testid="country-8-sectors-card">
                <div className="card-title">
                  <span>Cơ cấu {countrySectors.length || sectors.length || 9} Nhóm ngành (%)</span>
                  <span style={{ color: '#38bdf8' }}>{countrySectors.length} nhóm ngành</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                  {countrySectors.map((sec) => (
                    <div key={sec.sectorCode}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, marginBottom: 2 }}>
                        <span style={{ color: '#f1f5f9', fontWeight: 600, display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                          <span className="sector-chip-dot" style={{ background: sec.colorHex }} />
                          {sec.sectorName}
                        </span>
                        <span style={{ display: 'inline-flex', gap: 6, alignItems: 'center' }}>
                          <strong style={{ color: '#f8fafc' }}>{sec.sharePct.toFixed(1)}%</strong>
                          <span style={{ color: '#94a3b8', fontSize: 10 }}>${sec.gdpBillionUsd.toLocaleString('en-US', { maximumFractionDigits: 0 })}B</span>
                          <span
                            className="badge-tag"
                            style={{
                              background: sec.growthRatePct >= 0 ? 'rgba(34,197,94,0.16)' : 'rgba(244,63,94,0.16)',
                              color: sec.growthRatePct >= 0 ? '#4ade80' : '#fda4af'
                            }}
                          >
                            {sec.growthRatePct >= 0 ? '+' : ''}{sec.growthRatePct.toFixed(1)}%
                          </span>
                        </span>
                      </div>
                      <div style={{ height: 6, background: 'rgba(148,163,184,0.14)', borderRadius: 99, overflow: 'hidden' }}>
                        <div style={{ width: `${Math.min(100, sec.sharePct * 2.3)}%`, height: '100%', background: sec.colorHex, borderRadius: 99 }} />
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Chi tiết Ngành con của quốc gia này */}
              <div className="card-box" data-testid="country-28-subindustries-card">
                <div className="card-title">
                  <span>Chi tiết {regionIndustries?.subIndustries?.length || subIndustries.length || 45} Ngành con</span>
                  <span style={{ color: '#4ade80' }}>{countrySubs.length} hiển thị</span>
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, marginBottom: 8 }}>
                  <input
                    data-testid="country-sub-search"
                    className="atlas-input"
                    style={{ fontSize: 11, padding: '4px 7px' }}
                    placeholder={`Lọc ${regionIndustries?.subIndustries?.length || subIndustries.length || 45} ngành con...`}
                    value={subFilterQuery}
                    onChange={(e) => setSubFilterQuery(e.target.value)}
                  />
                  <select
                    data-testid="country-sub-sector-filter"
                    className="atlas-select"
                    style={{ fontSize: 11, padding: '4px 6px' }}
                    value={subSectorFilter}
                    onChange={(e) => setSubSectorFilter(e.target.value)}
                  >
                    <option value="ALL">Tất cả {sectors.length || 9} ngành</option>
                    {sectors.map((s) => (
                      <option key={`cs-${s.code}`} value={s.code}>{s.name}</option>
                    ))}
                  </select>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {pagedCountrySubs.map((sub) => {
                    const st = getStatusPillStyle(sub.statusLabel);
                    return (
                      <div
                        key={sub.code}
                        data-testid={`country-sub-${sub.code}`}
                        style={{
                          padding: '7px 8px',
                          borderRadius: 8,
                          background: 'rgba(6,11,20,0.65)',
                          border: '1px solid rgba(148,163,184,0.15)',
                          fontSize: 11
                        }}
                      >
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                          <span style={{ fontWeight: 700, color: '#f8fafc', display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                            <span className="sector-chip-dot" style={{ background: sub.colorHex }} />
                            {sub.name}
                          </span>
                          <span
                            className="badge-tag"
                            style={{ background: st.bg, border: `1px solid ${st.border}`, color: st.color, flexShrink: 0 }}
                          >
                            {sub.statusLabel}
                          </span>
                        </div>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, marginTop: 3, color: '#cbd5e1' }}>
                          <span>Tỷ trọng: <strong style={{ color: '#38bdf8' }}>{sub.sharePct.toFixed(1)}%</strong></span>
                          <span>Tăng trưởng: <strong style={{ color: sub.growthRatePct >= 0 ? '#4ade80' : '#fda4af' }}>{sub.growthRatePct >= 0 ? '+' : ''}{sub.growthRatePct.toFixed(1)}%</strong></span>
                          <span style={{ color: '#fbbf24' }}>{sub.investmentScore}đ</span>
                        </div>
                        <div style={{ fontSize: 10, color: '#94a3b8', marginTop: 3, lineHeight: 1.35 }}>
                          {sub.localMaturityNote}
                        </div>
                      </div>
                    );
                  })}
                </div>
                <PaginationBar
                  compact
                  page={countrySubPage}
                  pageSize={countrySubSize}
                  totalCount={countrySubs.length}
                  onPageChange={setCountrySubPage}
                  onPageSizeChange={setCountrySubSize}
                  unit="ngành con"
                />
              </div>

              {/* Luồng Dịch chuyển Ngành nghề của quốc gia này */}
              <div className="card-box" data-testid="country-transitions-card">
                <div className="card-title">
                  <span>Dịch chuyển Ngành nghề ({selectedGeo?.code})</span>
                  <span style={{ color: '#fbbf24' }}>{countryTransitions.length} giai đoạn</span>
                </div>
                {countryTransitions.length === 0 ? (
                  <div style={{ fontSize: 11, color: '#94a3b8' }}>
                    Đang tổng hợp thêm chuỗi lịch sử chuyển dịch cho {selectedGeo?.name}. Xem thêm tại tab <strong>Chuyển đổi</strong>.
                  </div>
                ) : (
                  <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                    {countryTransitions.map((t) => (
                      <div key={t.id} style={{ padding: 8, borderRadius: 8, background: 'rgba(6,11,20,0.65)', border: '1px solid rgba(148,163,184,0.16)' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 3 }}>
                          <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.18)', color: '#38bdf8' }}>
                            {formatDisplayYear(t.fromYear)} → {formatDisplayYear(t.toYear)}
                          </span>
                          <span style={{ fontSize: 10, color: '#fbbf24', fontWeight: 700 }}>{t.substitutionType}</span>
                        </div>
                        <div style={{ fontSize: 11, fontWeight: 700, marginBottom: 3 }}>
                          <span style={{ color: '#fda4af' }}>{t.fromIndustryName}</span>
                          <span style={{ color: '#94a3b8' }}> ➔ </span>
                          <span style={{ color: '#86efac' }}>{t.toIndustryName}</span>
                        </div>
                        <div style={{ fontSize: 10.5, color: '#cbd5e1', lineHeight: 1.4, marginBottom: 4 }}>{t.mechanism}</div>
                        {safeHttpsUrl(t.evidenceUrl) && (
                          <a href={safeHttpsUrl(t.evidenceUrl)} target="_blank" rel="noopener noreferrer" style={{ fontSize: 10.5, color: '#38bdf8', fontWeight: 700, textDecoration: 'none' }}>
                            {t.evidenceTitle} ↗
                          </a>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Luồng Xuất / Nhập nổi bật (Click để bay tới đối tác trên bản đồ) */}
              <div className="card-box" data-testid="country-flows-card">
                <div className="card-title">
                  <span>Luồng Xuất / Nhập nổi bật</span>
                  <span style={{ color: '#f59e0b' }}>{countryOutbound.length} đi · {countryInbound.length} vào</span>
                </div>
                {countryOutbound.length > 0 && (
                  <div style={{ marginBottom: 8 }}>
                    <div style={{ fontSize: 10.5, fontWeight: 700, color: '#f59e0b', marginBottom: 4 }}>
                      🟠 Dòng đi / Xuất khẩu ({countryOutbound.length})
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                      {countryOutbound.slice(0, 8).map((f) => (
                        <button
                          key={`out-${f.id}`}
                          type="button"
                          data-testid={`country-outbound-flow-${f.id}`}
                          className="region-prod-row"
                          onClick={() => onSelectGeo && onSelectGeo(f.targetGeoCode)}
                          title={f.narrative}
                        >
                          <span style={{ fontSize: 11, color: '#f1f5f9', fontWeight: 600, textAlign: 'left' }}>
                            {getNodeLabel(f.sourceGeoCode)} ➔ {getNodeLabel(f.targetGeoCode)}
                            <span style={{ color: '#94a3b8', fontSize: 10, display: 'block' }}>{f.directionLabel}</span>
                            {f.targetAdminPath && (
                              <span style={{ color: '#34d399', fontSize: 9.5, display: 'block', marginTop: 2 }}>
                                Đích: {f.targetAdminPath}
                              </span>
                            )}
                            {f.moneyFlowChannel && (
                              <span style={{ color: '#7dd3fc', fontSize: 9.5, display: 'block', marginTop: 1 }}>
                                Luồng tiền: {f.moneyFlowChannel}
                              </span>
                            )}
                            {f.orgRestructuringShift && (
                              <span style={{ color: '#fde68a', fontSize: 9.5, display: 'block', marginTop: 1 }}>
                                Tổ chức: {f.orgRestructuringShift}
                              </span>
                            )}
                          </span>
                          <span style={{ fontSize: 11, fontWeight: 800, color: '#f59e0b', flexShrink: 0 }}>
                            ${Number(f.volumeBillionUsd || 0).toFixed(0)}B
                          </span>
                        </button>
                      ))}
                    </div>
                  </div>
                )}

                {countryInbound.length > 0 && (
                  <div>
                    <div style={{ fontSize: 10.5, fontWeight: 700, color: '#10b981', marginBottom: 4 }}>
                      🟢 Dòng vào / Nhập khẩu ({countryInbound.length})
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                      {countryInbound.slice(0, 8).map((f) => (
                        <button
                          key={`in-${f.id}`}
                          type="button"
                          data-testid={`country-inbound-flow-${f.id}`}
                          className="region-prod-row"
                          onClick={() => onSelectGeo && onSelectGeo(f.sourceGeoCode)}
                          title={f.narrative}
                        >
                          <span style={{ fontSize: 11, color: '#f1f5f9', fontWeight: 600, textAlign: 'left' }}>
                            {getNodeLabel(f.sourceGeoCode)} ➔ {getNodeLabel(f.targetGeoCode)}
                            <span style={{ color: '#94a3b8', fontSize: 10, display: 'block' }}>{f.directionLabel}</span>
                            {f.targetAdminPath && (
                              <span style={{ color: '#34d399', fontSize: 9.5, display: 'block', marginTop: 2 }}>
                                Đích: {f.targetAdminPath}
                              </span>
                            )}
                            {f.moneyFlowChannel && (
                              <span style={{ color: '#7dd3fc', fontSize: 9.5, display: 'block', marginTop: 1 }}>
                                Luồng tiền: {f.moneyFlowChannel}
                              </span>
                            )}
                            {f.orgRestructuringShift && (
                              <span style={{ color: '#fde68a', fontSize: 9.5, display: 'block', marginTop: 1 }}>
                                Tổ chức: {f.orgRestructuringShift}
                              </span>
                            )}
                          </span>
                          <span style={{ fontSize: 11, fontWeight: 800, color: '#10b981', flexShrink: 0 }}>
                            ${Number(f.volumeBillionUsd || 0).toFixed(0)}B
                          </span>
                        </button>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            </>
          )}

          {/* TAB REALTIME LIVE: TỶ GIÁ FX, WEB3 GLOBAL WATCH & TIN KINH TẾ THẾ GIỚI */}
          {activeTab === 'realtime' && (
            <>
              <div className="card-box" data-testid="realtime-status-card">
                <div className="card-title">
                  <span>SignalR Live Telemetry</span>
                  <span
                    className="badge-tag"
                    style={{
                      background: signalRConnected ? 'rgba(16,185,129,0.2)' : 'rgba(245,158,11,0.2)',
                      color: signalRConnected ? '#34d399' : '#fbbf24'
                    }}
                  >
                    {signalRConnected ? '● REALTIME LIVE' : '◌ POLLING'}
                  </span>
                </div>
                <div style={{ fontSize: 11, color: '#cbd5e1', marginBottom: 8 }}>
                  Cập nhật gần nhất:{' '}
                  <strong>
                    {realtimeSnapshot?.updatedAtUtc
                      ? new Date(realtimeSnapshot.updatedAtUtc).toLocaleTimeString('vi-VN')
                      : '—'}
                  </strong>{' '}
                  · Chu kỳ: <strong>{realtimeSnapshot?.refreshIntervalSeconds || 60}s</strong> · Nguồn:{' '}
                  <strong>{realtimeSnapshot?.fxSource || 'ECB / Frankfurter'}</strong>
                </div>
                <button
                  type="button"
                  data-testid="realtime-refresh-btn"
                  className="pill-btn primary"
                  style={{ width: '100%' }}
                  disabled={busyAction === 'realtime'}
                  onClick={onRefreshRealtime}
                >
                  {busyAction === 'realtime' ? 'Đang lấy dữ liệu Live...' : '⟳ Làm mới Live Telemetry ngay'}
                </button>
              </div>

              <div className="card-box" data-testid="realtime-fx-card">
                <div className="card-title">
                  <span>Tỷ giá Hối đoái Trực tiếp (1 USD =)</span>
                  <span style={{ color: realtimeSnapshot?.fxLive ? '#4ade80' : '#fbbf24' }}>
                    {realtimeSnapshot?.fxAsOfDate || 'Live'}
                  </span>
                </div>
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                  {(realtimeSnapshot?.fxRates || []).map((fx) => (
                    <div
                      key={fx.currency}
                      style={{
                        padding: '6px 8px',
                        borderRadius: 8,
                        background: 'rgba(6,11,20,0.65)',
                        border: '1px solid rgba(148,163,184,0.14)',
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center'
                      }}
                    >
                      <div>
                        <div style={{ fontSize: 11.5, fontWeight: 800, color: '#f8fafc' }}>{fx.currency}</div>
                        <div style={{ fontSize: 9.5, color: '#94a3b8' }}>{fx.label}</div>
                      </div>
                      <div style={{ fontSize: 12, fontWeight: 700, color: '#38bdf8' }}>
                        {Number(fx.ratePerUsd || 0).toLocaleString('en-US', { maximumFractionDigits: 4 })}
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box" data-testid="realtime-crypto-card">
                <div className="card-title">
                  <span>Web3 / Crypto Global Watch</span>
                  <span style={{ color: '#94a3b8' }}>Trung lập Toàn cầu</span>
                </div>
                <div className="kpi-grid-3">
                  {(realtimeSnapshot?.cryptoWatch || []).map((c) => (
                    <div key={c.id} className="kpi-mini-box">
                      <div className="kpi-mini-lbl">{c.symbol} · {c.name}</div>
                      <div className="kpi-mini-val" style={{ fontSize: 12 }}>
                        ${Number(c.priceUsd || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })}
                      </div>
                      <div style={{ fontSize: 10, fontWeight: 700, color: c.change24hPct >= 0 ? '#4ade80' : '#fda4af' }}>
                        {c.change24hPct >= 0 ? '+' : ''}{Number(c.change24hPct || 0).toFixed(2)}% (24h)
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box" data-testid="realtime-news-card">
                <div className="card-title">
                  <span>Tin Kinh tế Thế giới Trực tiếp</span>
                  <span style={{ color: '#38bdf8' }}>{(realtimeSnapshot?.news || []).length} bản tin</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                  {(realtimeSnapshot?.news || []).map((n, idx) => {
                    const safeUrl = safeHttpsUrl(n.link);
                    return (
                      <div key={idx} style={{ padding: 8, borderRadius: 8, background: 'rgba(6,11,20,0.65)', border: '1px solid rgba(148,163,184,0.16)' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9.5, color: '#94a3b8', marginBottom: 3 }}>
                          <span style={{ color: '#38bdf8', fontWeight: 700 }}>{n.source}</span>
                          <span>{n.publishedAt}</span>
                        </div>
                        {safeUrl ? (
                          <a href={safeUrl} target="_blank" rel="noopener noreferrer" style={{ fontSize: 11.5, fontWeight: 700, color: '#f8fafc', textDecoration: 'none', display: 'block', marginBottom: 3 }}>
                            {n.title} ↗
                          </a>
                        ) : (
                          <div style={{ fontSize: 11.5, fontWeight: 700, color: '#f8fafc', marginBottom: 3 }}>{n.title}</div>
                        )}
                        {n.summary && (
                          <div style={{ fontSize: 10.5, color: '#cbd5e1', lineHeight: 1.4 }}>{n.summary}</div>
                        )}
                      </div>
                    );
                  })}
                </div>
              </div>
            </>
          )}

          {/* TAB 1: SẢN PHẨM & CHUỖI GIÁ TRỊ */}
          {activeTab === 'products' && (
            <>
              {activeProduct && (
                <div className="card-box product-detail-card" data-testid="product-detail-panel">
                  <div className="card-title">
                    <span>Hồ sơ Sản phẩm &amp; Cơ hội</span>
                    <span
                      className="verdict-pill"
                      style={{
                        background: activeProdVerdict.bg,
                        borderColor: activeProdVerdict.border,
                        color: activeProdVerdict.color
                      }}
                    >
                      {activeProduct.investmentVerdict}
                    </span>
                  </div>

                  <div style={{ fontSize: 14, fontWeight: 800, color: '#f8fafc', lineHeight: 1.3 }}>
                    {activeProduct.nameVi}
                  </div>
                  <div style={{ fontSize: 11, color: '#94a3b8', marginTop: 2, marginBottom: 8 }}>
                    {activeProduct.nameEn} · <strong style={{ color: '#38bdf8' }}>HS {activeProduct.hsCode}</strong> · {activeProduct.eraTag}
                  </div>

                  {(() => {
                    const fallbackImg = buildEconomicProductSvg(activeProduct);
                    const imgs = splitMediaUrls(activeProduct.imageUrls);
                    const displayImgs = imgs.length > 0 ? imgs : [fallbackImg];
                    const pdfHref = activeProduct.pdfSpecUrl || `/api/v1/export/executive-brief.pdf?geoCode=${encodeURIComponent(selectedGeo?.code === 'WORLD' ? 'VN' : (selectedGeo?.code || 'VN'))}`;
                    return (
                      <div style={{ display: 'grid', gap: 8, marginBottom: 10 }}>
                        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                          {displayImgs.map((u, i) => (
                            <img
                              key={`${i}-${u.slice(0, 24)}`}
                              src={u}
                              alt={`${activeProduct.nameVi} (${i + 1})`}
                              data-zoomable="1"
                              data-zoom-title={`${activeProduct.nameVi} (${activeProduct.code})`}
                              onError={(e) => {
                                if (e.currentTarget.src !== fallbackImg) e.currentTarget.src = fallbackImg;
                              }}
                              style={{
                                width: i === 0 ? '100%' : 76,
                                maxHeight: i === 0 ? 150 : 54,
                                objectFit: 'cover',
                                borderRadius: 8,
                                border: '1px solid rgba(56,189,248,0.35)',
                                background: '#0f172a',
                                cursor: 'zoom-in'
                              }}
                            />
                          ))}
                        </div>
                        {activeProduct.videoUrl && (
                          <video
                            controls
                            preload="metadata"
                            src={activeProduct.videoUrl}
                            style={{ width: '100%', maxHeight: 165, borderRadius: 8, background: '#020617' }}
                          >
                            Trình duyệt không hỗ trợ phát video.
                          </video>
                        )}
                        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                          <a
                            href={pdfHref}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="pill-btn"
                            style={{ fontSize: 10.5, padding: '3px 9px', textDecoration: 'none' }}
                          >
                            📄 Xem / Tải PDF Đặc tả
                          </a>
                        </div>
                      </div>
                    );
                  })()}

                  <div className="kpi-grid-3">
                    <div className="kpi-mini-box">
                      <div className="kpi-mini-lbl">Quy mô TT</div>
                      <div className="kpi-mini-val">${activeProduct.marketSizeUsdBn}B</div>
                    </div>
                    <div className="kpi-mini-box">
                      <div className="kpi-mini-lbl">Biên LN gộp</div>
                      <div className="kpi-mini-val" style={{ color: '#38bdf8' }}>{activeProduct.grossMarginPct}%</div>
                    </div>
                    <div className="kpi-mini-box">
                      <div className="kpi-mini-lbl">CAGR 2036</div>
                      <div className="kpi-mini-val" style={{ color: activeProduct.cagr2026To2036Pct >= 0 ? '#4ade80' : '#fda4af' }}>
                        {activeProduct.cagr2026To2036Pct >= 0 ? '+' : ''}{activeProduct.cagr2026To2036Pct}%
                      </div>
                    </div>
                  </div>

                  <p style={{ fontSize: 11.5, color: '#cbd5e1', lineHeight: 1.5, margin: '8px 0' }}>
                    {activeProduct.summaryVi}
                  </p>

                  <div className="chain-box">
                    <div><strong style={{ color: '#fda4af' }}>Thay thế SP cũ:</strong> {activeProduct.replacesProduct}</div>
                    <div style={{ marginTop: 4 }}><strong style={{ color: '#c084fc' }}>Thế hệ kế tiếp:</strong> {activeProduct.nextGenReplacement}</div>
                    <div style={{ marginTop: 4 }}><strong style={{ color: '#fbbf24' }}>Chuỗi giá trị:</strong> {activeProduct.valueChainSummary}</div>
                  </div>

                  <div className="opportunity-callout" data-testid="product-opportunity-box">
                    <div style={{ fontSize: 10.5, fontWeight: 800, color: '#4ade80', marginBottom: 3 }}>
                      💡 CƠ HỘI KINH DOANH / TMĐT / ĐẦU TƯ CỤ THỂ
                    </div>
                    <div style={{ fontSize: 11.5, color: '#ecfdf5', lineHeight: 1.5 }}>
                      {activeProduct.actionableOpportunityVi}
                    </div>
                  </div>

                  <div style={{ fontSize: 11, color: '#94a3b8', marginTop: 8, lineHeight: 1.5 }}>
                    <div><strong>Hub sản xuất/XK:</strong> {activeProduct.exportHub}</div>
                    <div><strong>Thị trường NK:</strong> {activeProduct.importHub}</div>
                  </div>

                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, marginTop: 8, alignItems: 'center' }}>
                    <span style={{ fontSize: 10.5, color: '#94a3b8' }}>Vùng trọng điểm:</span>
                    {(activeProduct.primaryRegions || '')
                      .split(',')
                      .map((r) => r.trim())
                      .filter(Boolean)
                      .slice(0, 7)
                      .map((code) => (
                        <button
                          key={code}
                          type="button"
                          className="region-chip-btn"
                          onClick={() => onSelectGeo && onSelectGeo(code)}
                        >
                          {code}
                        </button>
                      ))}
                  </div>

                  <div style={{ marginTop: 8, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    {safeHttpsUrl(activeProduct.evidenceUrl) ? (
                      <a
                        href={safeHttpsUrl(activeProduct.evidenceUrl)}
                        target="_blank"
                        rel="noopener noreferrer"
                        style={{ fontSize: 11, color: '#38bdf8', fontWeight: 700, textDecoration: 'none' }}
                      >
                        Nguồn kiểm chứng quốc tế ↗
                      </a>
                    ) : (
                      <span style={{ fontSize: 11, color: '#64748b' }}>Nguồn nội bộ</span>
                    )}
                    <button
                      type="button"
                      className="pill-btn"
                      style={{ padding: '3px 8px', fontSize: 10.5 }}
                      onClick={() => onTabChange('screener')}
                    >
                      Mở Screener ➔
                    </button>
                  </div>
                </div>
              )}

              <div className="card-box" data-testid="region-top-products-card">
                <div className="card-title">
                  <span>Sản phẩm Chủ lực tại {selectedGeo?.name || 'Việt Nam'}</span>
                  <span style={{ color: '#38bdf8' }}>{regionTopProducts.length} SP</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {regionTopProducts.map((rp) => {
                    const secColor = SECTOR_COLORS[rp.sectorCode] || '#38bdf8';
                    return (
                      <button
                        key={rp.code}
                        type="button"
                        className="region-prod-row"
                        onClick={() => onSelectProduct && onSelectProduct(rp)}
                      >
                        <div style={{ display: 'flex', alignItems: 'center', gap: 6, minWidth: 0 }}>
                          <span className="sector-chip-dot" style={{ background: secColor }} />
                          <span style={{ fontWeight: 700, color: '#f1f5f9', fontSize: 11.5, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                            {rp.nameVi}
                          </span>
                        </div>
                        <span style={{ fontSize: 11, color: '#4ade80', fontWeight: 700, flexShrink: 0 }}>
                          +{rp.cagr2026To2036Pct}%
                        </span>
                      </button>
                    );
                  })}
                </div>
              </div>
            </>
          )}

          {/* TAB 2: KHU VỰC & BIẾN ĐỘNG NHÓM NGÀNH DỊCH VỤ 2026–2036 */}
          {activeTab === 'services' && (
            <>
              <ServiceSectorShiftPanel
                shifts={analysis?.serviceSubSectorShifts}
                year={year}
                scenario={scenario}
                geoName={selectedGeo?.name || 'Việt Nam'}
                highlighted={year >= 2027 || activeSector === 'SERVICES'}
                onYearChange={onYearChange}
                onSelectServiceSector={() => onSelectSector && onSelectSector('SERVICES')}
              />

              <div className="card-box" data-testid="service-health-card">
                <div className="card-title">
                  <span>Sức khỏe Ngành Dịch vụ</span>
                  <span style={{ color: '#38bdf8' }}>{health.toFixed(1)} / 100</span>
                </div>

                <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
                  <svg viewBox="0 0 120 70" style={{ width: 96, height: 58, flexShrink: 0 }}>
                    <path d="M 12 60 A 48 48 0 0 1 108 60" fill="none" stroke="rgba(148,163,184,0.2)" strokeWidth="10" strokeLinecap="round" />
                    <path d="M 12 60 A 48 48 0 0 1 108 60" fill="none" stroke="#38bdf8" strokeWidth="10" strokeLinecap="round" strokeDasharray={`${(gaugeAngle / 100) * 150.8} 150.8`} />
                    <text x="60" y="54" textAnchor="middle" fill="#f8fafc" fontSize="18" fontWeight="800">{health.toFixed(0)}</text>
                  </svg>

                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, flex: 1 }}>
                    <div>
                      <div style={{ fontSize: 10, color: '#94a3b8' }}>Tăng trưởng YoY</div>
                      <div style={{ fontSize: 13, fontWeight: 700, color: (analysis?.serviceYoYGrowthPct ?? 0) >= 0 ? '#4ade80' : '#f87171' }}>
                        {(analysis?.serviceYoYGrowthPct ?? 0) >= 0 ? '+' : ''}{(analysis?.serviceYoYGrowthPct ?? 0).toFixed(2)}%
                      </div>
                    </div>
                    <div>
                      <div style={{ fontSize: 10, color: '#94a3b8' }}>Quy mô Dịch vụ</div>
                      <div style={{ fontSize: 13, fontWeight: 700, color: '#f8fafc' }}>${(analysis?.serviceGdpBillionUsd ?? 0).toFixed(1)}B</div>
                    </div>
                    <div>
                      <div style={{ fontSize: 10, color: '#94a3b8' }}>Tỷ trọng LĐ</div>
                      <div style={{ fontSize: 12, fontWeight: 600, color: '#cbd5e1' }}>{(analysis?.serviceEmploymentSharePct ?? 0).toFixed(1)}%</div>
                    </div>
                    <div>
                      <div style={{ fontSize: 10, color: '#94a3b8' }}>Dân số vùng</div>
                      <div style={{ fontSize: 12, fontWeight: 600, color: '#cbd5e1' }}>
                        {selectedGeo?.population ? `${(selectedGeo.population / 1_000_000).toFixed(2)}M` : '—'}
                      </div>
                    </div>
                  </div>
                </div>

                <p style={{ fontSize: 11.5, lineHeight: 1.5, color: '#cbd5e1', margin: '8px 0 0' }} data-testid="service-narrative">
                  {analysis?.executiveNarrative || 'Đang tổng hợp phân tích liên ngành...'}
                </p>
              </div>

              <div className="card-box">
                <div className="card-title">
                  <span>Tác động từ {analysis?.crossSectorElasticity?.length || 8} nhóm ngành lên Dịch vụ</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {(analysis?.crossSectorElasticity || []).map((item) => (
                    <div key={item.sectorCode}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, marginBottom: 2 }}>
                        <span style={{ color: '#e2e8f0', fontWeight: 600 }}>{item.sectorName}</span>
                        <span style={{ color: item.growthRatePct >= 0 ? '#4ade80' : '#f87171' }}>
                          {item.contributionScore.toFixed(1)}đ ({item.growthRatePct >= 0 ? '+' : ''}{item.growthRatePct.toFixed(1)}%)
                        </span>
                      </div>
                      <div style={{ height: 5, background: 'rgba(148,163,184,0.14)', borderRadius: 99, overflow: 'hidden' }}>
                        <div style={{ width: `${Math.min(100, item.contributionScore * 4)}%`, height: '100%', background: item.colorHex, borderRadius: 99 }} />
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box" data-testid="investment-advisor-card">
                <div className="card-title">
                  <span>Cố vấn Đầu tư &amp; Quỹ đạo Thế giới</span>
                  <span style={{ color: '#4ade80' }}>{investmentAdvice?.topInvest?.length || 0} ưu tiên</span>
                </div>
                <p style={{ fontSize: 11, color: '#cbd5e1', margin: '0 0 8px' }}>
                  {investmentAdvice?.policyFocusSummary}
                </p>

                <div style={{ fontSize: 10.5, fontWeight: 700, color: '#86efac', marginBottom: 4 }}>
                  ▲ NÊN ĐẦU TƯ ({visibleSubIndustries.length} phân ngành lọc)
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5, marginBottom: 8 }}>
                  {(investmentAdvice?.topInvest || []).slice(0, 5).map((item) => (
                    <div key={item.subIndustryCode} style={{ padding: '6px 8px', borderRadius: 8, background: 'rgba(34,197,94,0.1)', border: '1px solid rgba(34,197,94,0.28)', fontSize: 11 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#f8fafc' }}>
                        <span>{item.subIndustryName}</span>
                        <span style={{ color: '#4ade80' }}>{item.investmentScore}đ</span>
                      </div>
                      <div style={{ color: '#cbd5e1', marginTop: 2 }}>{item.rationale}</div>
                    </div>
                  ))}
                </div>

                <div style={{ fontSize: 10.5, fontWeight: 700, color: '#38bdf8', marginBottom: 4 }}>
                  ◎ THEO DÕI TOÀN CẦU
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5, marginBottom: 8 }} data-testid="investment-watchlist">
                  {(investmentAdvice?.watchList || []).slice(0, 3).map((item) => (
                    <div key={item.subIndustryCode} style={{ padding: '6px 8px', borderRadius: 8, background: 'rgba(56,189,248,0.1)', border: '1px solid rgba(56,189,248,0.3)', fontSize: 11 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#e0f2fe' }}>
                        <span>{item.subIndustryName}</span>
                        <span style={{ color: '#38bdf8' }}>{item.recommendation}</span>
                      </div>
                      <div style={{ color: '#cbd5e1', marginTop: 2 }}>{item.localMaturityNote}</div>
                    </div>
                  ))}
                </div>

                <div style={{ padding: 7, borderRadius: 8, background: 'rgba(6,11,20,0.65)', fontSize: 11, color: '#cbd5e1' }}>
                  <div style={{ marginBottom: 3 }}><strong style={{ color: '#fbbf24' }}>1–3 năm:</strong> {investmentAdvice?.roadmap1To3Years}</div>
                  <div><strong style={{ color: '#c084fc' }}>3–10 năm:</strong> {investmentAdvice?.roadmap3To10Years}</div>
                </div>
              </div>
            </>
          )}

          {/* TAB 3: SO SÁNH QUỐC GIA / THỜI KỲ (COMMERCIAL FEATURE) */}
          {activeTab === 'compare' && (
            <>
              <div className="card-box" data-testid="compare-panel">
                <div className="card-title">
                  <span>So sánh Quốc gia &amp; Thời kỳ</span>
                  <div style={{ display: 'flex', gap: 4 }}>
                    <button
                      type="button"
                      data-testid="compare-mode-regions"
                      className={`era-btn ${compareMode === 'regions' ? 'active' : ''}`}
                      style={{ padding: '2px 7px', fontSize: 10 }}
                      onClick={() => setCompareMode('regions')}
                    >
                      2 Quốc gia
                    </button>
                    <button
                      type="button"
                      data-testid="compare-mode-years"
                      className={`era-btn ${compareMode === 'years' ? 'active' : ''}`}
                      style={{ padding: '2px 7px', fontSize: 10 }}
                      onClick={() => setCompareMode('years')}
                    >
                      2 Thời kỳ
                    </button>
                  </div>
                </div>

                {compareMode === 'regions' ? (
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                    <div>
                      <label style={{ fontSize: 10, color: '#38bdf8', fontWeight: 700 }}>Bên A</label>
                      <select
                        data-testid="compare-left-geo"
                        className="atlas-select"
                        style={{ fontSize: 11, padding: '5px 6px' }}
                        value={leftGeo}
                        onChange={(e) => setLeftGeo(e.target.value)}
                      >
                        {countryNodes.length === 0 && <option value="">-- Đang tải --</option>}
                        {countryNodes.map((n) => (
                          <option key={`ca-${n.code}`} value={n.code}>{n.name} ({n.code})</option>
                        ))}
                      </select>
                    </div>
                    <div>
                      <label style={{ fontSize: 10, color: '#f59e0b', fontWeight: 700 }}>Bên B</label>
                      <select
                        data-testid="compare-right-geo"
                        className="atlas-select"
                        style={{ fontSize: 11, padding: '5px 6px' }}
                        value={rightGeo}
                        onChange={(e) => setRightGeo(e.target.value)}
                      >
                        {countryNodes.length === 0 && <option value="">-- Đang tải --</option>}
                        {countryNodes.map((n) => (
                          <option key={`cb-${n.code}`} value={n.code}>{n.name} ({n.code})</option>
                        ))}
                      </select>
                    </div>
                  </div>
                ) : (
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                    <div>
                      <label style={{ fontSize: 10, color: '#38bdf8', fontWeight: 700 }}>Năm A ({selectedGeo?.code})</label>
                      <select
                        className="atlas-select"
                        style={{ fontSize: 11, padding: '5px 6px' }}
                        value={leftYear}
                        onChange={(e) => setLeftYear(Number(e.target.value))}
                      >
                        {[-3000, 1760, 1986, 2015, 2020, 2026].map((y) => (
                          <option key={`ya-${y}`} value={y}>{formatDisplayYear(y)}</option>
                        ))}
                      </select>
                    </div>
                    <div>
                      <label style={{ fontSize: 10, color: '#f59e0b', fontWeight: 700 }}>Năm B ({selectedGeo?.code})</label>
                      <select
                        className="atlas-select"
                        style={{ fontSize: 11, padding: '5px 6px' }}
                        value={rightYear}
                        onChange={(e) => setRightYear(Number(e.target.value))}
                      >
                        {[2026, 2030, 2033, 2036].map((y) => (
                          <option key={`yb-${y}`} value={y}>{formatDisplayYear(y)}</option>
                        ))}
                      </select>
                    </div>
                  </div>
                )}
              </div>

              {compareLoading && (
                <div className="card-box" style={{ fontSize: 11.5, color: '#94a3b8' }}>Đang tính toán đối chiếu đa chiều...</div>
              )}

              {!compareLoading && compareData && (
                <>
                  <div className="card-box">
                    <div className="card-title">
                      <span>Chênh lệch Chỉ số Vĩ mô (Delta)</span>
                    </div>
                    <div className="compare-kpi-table">
                      {[
                        {
                          label: 'Sức khỏe Dịch vụ',
                          a: compareData.aSvc?.serviceHealthScore ?? 0,
                          b: compareData.bSvc?.serviceHealthScore ?? 0,
                          unit: 'đ'
                        },
                        {
                          label: 'Tăng trưởng YoY',
                          a: compareData.aSvc?.serviceYoYGrowthPct ?? 0,
                          b: compareData.bSvc?.serviceYoYGrowthPct ?? 0,
                          unit: '%'
                        },
                        {
                          label: 'GDP Dịch vụ',
                          a: compareData.aSvc?.serviceGdpBillionUsd ?? 0,
                          b: compareData.bSvc?.serviceGdpBillionUsd ?? 0,
                          unit: 'B'
                        }
                      ].map((row) => {
                        const delta = row.a - row.b;
                        return (
                          <div key={row.label} className="compare-delta-row">
                            <span style={{ color: '#cbd5e1', fontSize: 11 }}>{row.label}</span>
                            <span style={{ color: '#38bdf8', fontWeight: 700 }}>{row.a.toFixed(1)}{row.unit}</span>
                            <span style={{ color: '#f59e0b', fontWeight: 700 }}>{row.b.toFixed(1)}{row.unit}</span>
                            <span style={{ color: delta >= 0 ? '#4ade80' : '#fda4af', fontWeight: 700, fontSize: 10.5 }}>
                              {delta >= 0 ? '+' : ''}{delta.toFixed(1)}
                            </span>
                          </div>
                        );
                      })}
                    </div>
                  </div>

                  <div className="card-box">
                    <div className="card-title"><span>Thống lĩnh {sectors.length || 9} Nhóm ngành (Index 0–1000)</span></div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                      {sectors.map((sec) => {
                        const mA = (compareData.aMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
                        const mB = (compareData.bMet || []).find((m) => m.sectorCode === sec.code)?.indexValue ?? 0;
                        return (
                          <div key={sec.code}>
                            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, marginBottom: 2 }}>
                              <span style={{ color: '#e2e8f0', fontWeight: 600 }}>{sec.name}</span>
                              <span>
                                <strong style={{ color: '#38bdf8' }}>{Math.round(mA)}</strong>
                                <span style={{ color: '#64748b' }}> vs </span>
                                <strong style={{ color: '#f59e0b' }}>{Math.round(mB)}</strong>
                              </span>
                            </div>
                            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 3 }}>
                              <div style={{ height: 5, background: 'rgba(148,163,184,0.14)', borderRadius: 99, overflow: 'hidden' }}>
                                <div style={{ width: `${Math.min(100, mA / 10)}%`, height: '100%', background: '#38bdf8' }} />
                              </div>
                              <div style={{ height: 5, background: 'rgba(148,163,184,0.14)', borderRadius: 99, overflow: 'hidden' }}>
                                <div style={{ width: `${Math.min(100, mB / 10)}%`, height: '100%', background: '#f59e0b' }} />
                              </div>
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </div>

                  <div className="card-box">
                    <div className="card-title"><span>Lợi thế Sản phẩm Chủ lực</span></div>
                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
                      <div>
                        <div style={{ fontSize: 10.5, fontWeight: 700, color: '#38bdf8', marginBottom: 4 }}>
                          {compareData.gA} ({formatDisplayYear(compareData.yA)})
                        </div>
                        {(compareData.aDet?.topProducts || []).slice(0, 4).map((p) => (
                          <div key={`pa-${p.code}`} className="compare-prod-chip" onClick={() => onSelectProduct && onSelectProduct(p)}>
                            <span>{p.nameVi}</span>
                            <strong style={{ color: '#4ade80' }}>+{p.cagr2026To2036Pct}%</strong>
                          </div>
                        ))}
                      </div>
                      <div>
                        <div style={{ fontSize: 10.5, fontWeight: 700, color: '#f59e0b', marginBottom: 4 }}>
                          {compareData.gB} ({formatDisplayYear(compareData.yB)})
                        </div>
                        {(compareData.bDet?.topProducts || []).slice(0, 4).map((p) => (
                          <div key={`pb-${p.code}`} className="compare-prod-chip" onClick={() => onSelectProduct && onSelectProduct(p)}>
                            <span>{p.nameVi}</span>
                            <strong style={{ color: '#4ade80' }}>+{p.cagr2026To2036Pct}%</strong>
                          </div>
                        ))}
                      </div>
                    </div>
                  </div>
                </>
              )}
            </>
          )}

          {/* TAB 4: SCREENER CƠ HỘI ĐẦU TƯ & EXPORT UTF-8 BOM CSV */}
          {activeTab === 'screener' && (
            <>
              <div className="card-box" data-testid="screener-panel">
                <div className="card-title">
                  <span>Bộ lọc Cơ hội Đầu tư (Screener)</span>
                  <span style={{ color: '#4ade80' }}>{screenerProducts.length} SP · {screenerSubs.length} ngành</span>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, marginBottom: 8 }}>
                  <div>
                    <label style={{ fontSize: 10, color: '#94a3b8' }}>Ngành</label>
                    <select
                      data-testid="screener-sector-select"
                      className="atlas-select"
                      style={{ fontSize: 11, padding: '4px 6px' }}
                      value={screenerSector}
                      onChange={(e) => setScreenerSector(e.target.value)}
                    >
                      <option value="ALL">Tất cả {sectors.length || 9} ngành</option>
                      {sectors.map((s) => (
                        <option key={s.code} value={s.code}>{s.name}</option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label style={{ fontSize: 10, color: '#94a3b8' }}>Khuyến nghị</label>
                    <select
                      data-testid="screener-verdict-select"
                      className="atlas-select"
                      style={{ fontSize: 11, padding: '4px 6px' }}
                      value={screenerVerdict}
                      onChange={(e) => setScreenerVerdict(e.target.value)}
                    >
                      <option value="ALL">Tất cả khuyến nghị</option>
                      <option value="ĐẦU TƯ MẠNH">ĐẦU TƯ MẠNH</option>
                      <option value="TÍCH LŨY">TÍCH LŨY</option>
                      <option value="THEO DÕI TOÀN CẦU">THEO DÕI TOÀN CẦU</option>
                    </select>
                  </div>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8, marginBottom: 8 }}>
                  <div>
                    <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, color: '#cbd5e1' }}>
                      <span>CAGR tối thiểu</span>
                      <strong style={{ color: '#4ade80' }}>{screenerMinCagr}%+</strong>
                    </div>
                    <input
                      type="range"
                      data-testid="screener-cagr-range"
                      min={0}
                      max={35}
                      step={1}
                      value={screenerMinCagr}
                      onChange={(e) => setScreenerMinCagr(Number(e.target.value))}
                      style={{ width: '100%', accentColor: '#4ade80' }}
                    />
                  </div>
                  <div>
                    <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, color: '#cbd5e1' }}>
                      <span>Biên LN tối thiểu</span>
                      <strong style={{ color: '#38bdf8' }}>{screenerMinMargin}%+</strong>
                    </div>
                    <input
                      type="range"
                      data-testid="screener-margin-range"
                      min={0}
                      max={70}
                      step={2}
                      value={screenerMinMargin}
                      onChange={(e) => setScreenerMinMargin(Number(e.target.value))}
                      style={{ width: '100%', accentColor: '#38bdf8' }}
                    />
                  </div>
                </div>

                <button
                  type="button"
                  data-testid="screener-export-csv-btn"
                  className="pill-btn primary"
                  style={{ width: '100%' }}
                  onClick={() => handleScreenerCsvExport(screenerProducts, screenerSubs)}
                >
                  ⬇ Xuất Hồ sơ Đầu tư CSV (UTF-8 BOM · {screenerProducts.length + screenerSubs.length} dòng)
                </button>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Sản phẩm Đạt Chuẩn Lọc ({screenerProducts.length})</span></div>
                <div className="table-wrap">
                  <table className="data-table" data-testid="screener-results-table">
                    <thead>
                      <tr>
                        <th>Sản phẩm</th>
                        <th>Biên LN</th>
                        <th>CAGR</th>
                        <th>Verdict</th>
                      </tr>
                    </thead>
                    <tbody>
                      {pagedScreenerProducts.map((p) => (
                        <tr
                          key={p.code}
                          style={{ cursor: 'pointer' }}
                          onClick={() => onSelectProduct && onSelectProduct(p)}
                        >
                          <td style={{ fontWeight: 600, color: '#f1f5f9' }}>{p.nameVi}</td>
                          <td style={{ color: '#38bdf8' }}>{p.grossMarginPct}%</td>
                          <td style={{ color: '#4ade80', fontWeight: 700 }}>+{p.cagr2026To2036Pct}%</td>
                          <td style={{ fontSize: 9.5, color: '#fbbf24' }}>{p.investmentVerdict}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <PaginationBar
                  compact
                  page={screenerPage}
                  pageSize={screenerPageSize}
                  totalCount={screenerProducts.length}
                  onPageChange={setScreenerPage}
                  onPageSizeChange={setScreenerPageSize}
                  unit="SP"
                />
              </div>
            </>
          )}

          {/* TAB 5: CHUYỂN ĐỔI NGÀNH */}
          {activeTab === 'transitions' && (
            <>
              <div className="card-box" data-testid="transition-filter-box">
                <div className="card-title">
                  <span>Bộ lọc Khu vực &amp; Thời gian</span>
                  <span style={{ color: '#38bdf8' }}>{transitions.length} dịch chuyển</span>
                </div>

                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5, marginBottom: 8 }}>
                  {TRANSITION_REGIONS.map((r) => {
                    const checked = (transitionFilters.geoCodes || []).includes(r.code);
                    return (
                      <label
                        key={r.code}
                        data-testid={`geo-checkbox-${r.code}`}
                        style={{
                          display: 'inline-flex',
                          alignItems: 'center',
                          gap: 4,
                          padding: '3px 7px',
                          borderRadius: 7,
                          fontSize: 10.5,
                          cursor: 'pointer',
                          background: checked ? 'rgba(56,189,248,0.2)' : 'rgba(15,23,42,0.7)',
                          border: `1px solid ${checked ? '#38bdf8' : 'rgba(148,163,184,0.22)'}`,
                          color: checked ? '#fff' : '#cbd5e1'
                        }}
                      >
                        <input
                          type="checkbox"
                          checked={checked}
                          onChange={() => toggleGeoCheckbox(r.code)}
                          style={{ accentColor: '#38bdf8' }}
                        />
                        {r.label}
                      </label>
                    );
                  })}
                </div>

                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5, marginBottom: 8 }}>
                  {TIME_PRESETS.map((p) => {
                    const active = transitionFilters.fromYear === p.from && transitionFilters.toYear === p.to;
                    return (
                      <button
                        key={p.label}
                        type="button"
                        data-testid={`time-preset-${p.from}-${p.to}`}
                        className={`era-btn ${active ? 'active' : ''}`}
                        onClick={() => onTransitionFiltersChange({ ...transitionFilters, fromYear: p.from, toYear: p.to })}
                      >
                        {p.label}
                      </button>
                    );
                  })}
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                  <input
                    type="number"
                    className="atlas-input"
                    data-testid="transition-from-year"
                    value={transitionFilters.fromYear}
                    onChange={(e) => onTransitionFiltersChange({ ...transitionFilters, fromYear: Number(e.target.value) })}
                  />
                  <input
                    type="number"
                    className="atlas-input"
                    data-testid="transition-to-year"
                    value={transitionFilters.toYear}
                    onChange={(e) => onTransitionFiltersChange({ ...transitionFilters, toYear: Number(e.target.value) })}
                  />
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Sơ đồ Thay thế Ngành</span></div>
                <TransitionSankeySvg transitions={transitions} />
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }} data-testid="transitions-list">
                {transitions.map((t) => (
                  <div key={t.id} className="card-box" style={{ padding: 9 }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 4 }}>
                      <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.16)', color: '#38bdf8' }}>
                        {t.geoCode} · {formatDisplayYear(t.fromYear)} → {formatDisplayYear(t.toYear)}
                      </span>
                      <span style={{ fontSize: 10, color: '#fbbf24', fontWeight: 700 }}>{t.substitutionType}</span>
                    </div>
                    <div style={{ fontSize: 11.5, fontWeight: 700, color: '#f8fafc', marginBottom: 3 }}>
                      <span style={{ color: '#fda4af' }}>{t.fromIndustryName}</span>
                      <span style={{ color: '#94a3b8' }}> ➔ </span>
                      <span style={{ color: '#86efac' }}>{t.toIndustryName}</span>
                    </div>
                    <p style={{ fontSize: 11, color: '#cbd5e1', margin: '0 0 4px', lineHeight: 1.4 }}>{t.mechanism}</p>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 10.5 }}>
                      <span style={{ color: '#94a3b8' }}>Vốn: <strong style={{ color: '#4ade80' }}>{t.capitalShiftPct}%</strong></span>
                      {safeHttpsUrl(t.evidenceUrl) ? (
                        <a href={safeHttpsUrl(t.evidenceUrl)} target="_blank" rel="noopener noreferrer" style={{ color: '#38bdf8', fontWeight: 700, textDecoration: 'none' }}>
                          Bằng chứng ↗
                        </a>
                      ) : (
                        <span style={{ color: '#64748b' }}>Nguồn nội bộ</span>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </>
          )}

          {/* TAB 6: DỰ BÁO 2036 */}
          {activeTab === 'forecast' && (
            <>
              <div className="card-box" data-testid="forecast-chart-card">
                <div className="card-title">
                  <span>Dự báo 10 năm (2027–2036)</span>
                  <span style={{ color: '#d8b4fe' }}>CAGR: {(forecast?.forecastCagrPct ?? 0).toFixed(2)}%/năm</span>
                </div>
                <div style={{ fontSize: 11, color: '#94a3b8', marginBottom: 6 }}>
                  Ngành: <strong style={{ color: '#f8fafc' }}>{forecast?.sectorName || activeSector}</strong> · Kịch bản: <strong style={{ color: '#d8b4fe' }}>{scenario.toUpperCase()}</strong>
                </div>
                <ForecastSvgChart points={forecast?.points || []} />
                <div style={{ display: 'flex', gap: 6, marginTop: 8 }}>
                  <button type="button" data-testid="recompute-forecast-btn" className="pill-btn primary" disabled={busyAction === 'recompute'} onClick={onRecomputeForecast}>
                    {busyAction === 'recompute' ? 'Đang tính...' : '↻ Tính lại & Lưu DB'}
                  </button>
                  <button type="button" className="pill-btn" onClick={handleForecastCsvExport}>⬇ Xuất CSV</button>
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Bảng dự báo P10 / P50 / P90</span></div>
                <div className="table-wrap">
                  <table className="data-table" data-testid="forecast-table">
                    <thead>
                      <tr><th>Năm</th><th>P10</th><th>P50</th><th>P90</th><th>YoY</th></tr>
                    </thead>
                    <tbody>
                      {(forecast?.points || []).filter((p) => p.isForecast).map((p) => (
                        <tr key={p.year}>
                          <td style={{ fontWeight: 700, color: '#d8b4fe' }}>{p.year}</td>
                          <td>{p.p10.toFixed(1)}</td>
                          <td style={{ fontWeight: 700, color: '#f8fafc' }}>{p.p50.toFixed(1)}</td>
                          <td>{p.p90.toFixed(1)}</td>
                          <td style={{ color: p.growthRatePct >= 0 ? '#4ade80' : '#f87171' }}>
                            {p.growthRatePct >= 0 ? '+' : ''}{p.growthRatePct.toFixed(1)}%
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {/* TAB 7: TRI THỨC TOÀN CẦU */}
          {activeTab === 'knowledge' && (
            <>
              <div className="card-box" data-testid="knowledge-comprehension-box">
                <div className="card-title">
                  <span>Kho Tri thức Toàn cầu</span>
                  <span style={{ color: '#38bdf8' }}>{dossierResponse?.totalDossiers || 0} hồ sơ</span>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, marginBottom: 8 }}>
                  <select
                    data-testid="pillar-filter-select"
                    className="atlas-select"
                    value={knowledgeFilters.pillar}
                    onChange={(e) => onKnowledgeFiltersChange({ ...knowledgeFilters, pillar: e.target.value })}
                  >
                    <option value="ALL">— {dossierResponse?.availablePillars?.length || 10} Trụ cột —</option>
                    {(dossierResponse?.availablePillars || []).map((p) => (
                      <option key={p} value={p}>{p}</option>
                    ))}
                  </select>
                  <input
                    data-testid="dossier-search-input"
                    className="atlas-input"
                    placeholder="Tìm ngữ nghĩa toàn văn..."
                    value={knowledgeFilters.query}
                    onChange={(e) => onKnowledgeFiltersChange({ ...knowledgeFilters, query: e.target.value })}
                  />
                </div>

                <button
                  type="button"
                  data-testid="reload-packs-btn"
                  className="pill-btn"
                  disabled={busyAction === 'reloadPacks'}
                  onClick={onReloadKnowledgePacks}
                >
                  {busyAction === 'reloadPacks' ? 'Đang nạp...' : '↻ Nạp lại gói KnowledgeBase/*.json'}
                </button>
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }} data-testid="dossiers-list">
                {(dossierResponse?.dossiers || []).map((doc) => (
                  <div key={doc.id} className="card-box" style={{ padding: 9, fontSize: 11 }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 3 }}>
                      <span className="badge-tag" style={{ background: 'rgba(168,85,247,0.2)', color: '#e9d5ff' }}>{doc.domainPillar}</span>
                      <span style={{ color: '#94a3b8', fontSize: 10 }}>{doc.geoCode} · {doc.yearRange}</span>
                    </div>
                    <div style={{ fontWeight: 700, color: '#f8fafc', marginBottom: 3 }}>{doc.title}</div>
                    <p style={{ color: '#cbd5e1', margin: '0 0 5px', lineHeight: 1.45 }}>{doc.fullNarrative}</p>
                    <div style={{ fontSize: 10.5, color: '#86efac', marginBottom: 4 }}>
                      <strong>Cơ hội mới:</strong> {doc.emergingOpportunities}
                    </div>
                    {safeHttpsUrl(doc.evidenceUrl) ? (
                      <a href={safeHttpsUrl(doc.evidenceUrl)} target="_blank" rel="noopener noreferrer" style={{ color: '#38bdf8', fontWeight: 700, fontSize: 10.5, textDecoration: 'none' }}>
                        Nguồn: {doc.evidenceSource} ↗
                      </a>
                    ) : (
                      <span style={{ color: '#64748b', fontSize: 10.5 }}>Nguồn: {doc.evidenceSource}</span>
                    )}
                  </div>
                ))}
              </div>

              <div className="card-box">
                <div className="card-title"><span>Nạp &amp; Đọc hiểu Toàn văn Mới</span></div>
                <form onSubmit={handleSubmitFullText} style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  <input
                    className="atlas-input"
                    data-testid="fulltext-title-input"
                    placeholder="Tiêu đề báo cáo..."
                    value={docForm.title}
                    onChange={(e) => setDocForm({ ...docForm, title: e.target.value })}
                  />
                  <textarea
                    className="atlas-input"
                    data-testid="fulltext-content-input"
                    rows={3}
                    placeholder="Dán toàn văn phân tích kinh tế..."
                    value={docForm.content}
                    onChange={(e) => setDocForm({ ...docForm, content: e.target.value })}
                    required
                  />
                  <button type="submit" data-testid="fulltext-submit-btn" className="pill-btn primary" disabled={busyAction === 'analyzeText'}>
                    {busyAction === 'analyzeText' ? 'Đang lưu...' : '+ Đọc hiểu & Lưu Hồ sơ'}
                  </button>
                </form>
              </div>
            </>
          )}

          {/* TAB 8: LỊCH SỬ (-3000 -> 2026) */}
          {activeTab === 'history' && (
            <>
              <div className="card-box" data-testid="history-tab-panel">
                <div className="card-title">
                  <span>Cột mốc Lịch sử quanh {formatDisplayYear(year)}</span>
                  <span style={{ color: '#fbbf24' }}>Thời kỳ {eraKey}</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                  {(events || []).map((ev) => (
                    <div key={ev.id} style={{ padding: 8, borderRadius: 8, background: 'rgba(6,11,20,0.65)', border: '1px solid rgba(148,163,184,0.16)' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, fontWeight: 700 }}>
                        <span style={{ color: '#fbbf24' }}>{formatDisplayYear(ev.year)} · {ev.era}</span>
                        <span style={{ color: '#38bdf8' }}>{ev.sectorCode}</span>
                      </div>
                      <div style={{ fontSize: 12, fontWeight: 700, color: '#f8fafc', margin: '3px 0' }}>{ev.title}</div>
                      <div style={{ fontSize: 11, color: '#cbd5e1', lineHeight: 1.4 }}>{ev.impactOnServices}</div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Sản phẩm Định hình Thời kỳ {eraKey}</span></div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {eraProducts.slice(0, 8).map((p) => (
                    <button
                      key={p.code}
                      type="button"
                      className="region-prod-row"
                      onClick={() => onSelectProduct && onSelectProduct(p)}
                    >
                      <span style={{ fontSize: 11.5, fontWeight: 600, color: '#f1f5f9', textAlign: 'left' }}>{p.nameVi}</span>
                      <span style={{ fontSize: 10.5, color: '#fbbf24', flexShrink: 0 }}>${p.marketSizeUsdBn}B</span>
                    </button>
                  ))}
                </div>
              </div>
            </>
          )}

          {/* TAB 9: AUTO-SCAN & LUỒNG DB */}
          {activeTab === 'scanner' && (
            <>
              <div className="card-box">
                <div className="card-title"><span>World Bank Open Data API</span></div>
                <div
                  data-testid="scanner-autoscan-badge"
                  className={`autoscan-pill ${scannerStatus?.autoScanEnabled === false ? 'paused' : ''}`}
                  style={{ marginBottom: 8, cursor: 'default' }}
                >
                  <span
                    className="autoscan-dot"
                    style={scannerStatus?.autoScanEnabled === false ? { background: '#94a3b8', boxShadow: 'none' } : undefined}
                  />
                  <span>
                    Tự động quét: {scannerStatus?.autoScanEnabled === false ? 'Tắt' : `Bật · ${scannerStatus?.intervalHours || 6}h/lần`}
                  </span>
                </div>
                {scannerStatus && (
                  <div style={{ fontSize: 11, color: '#cbd5e1', marginBottom: 8 }}>
                    Tổng lượt quét: <strong>{scannerStatus.totalScans ?? 0}</strong> · Cập nhật gần nhất:{' '}
                    <strong>{scannerStatus.lastRecordsUpdated ?? 0}</strong> bản ghi
                  </div>
                )}
                <button type="button" data-testid="sync-worldbank-btn" className="pill-btn primary" disabled={busyAction === 'sync'} onClick={onSyncWorldBank}>
                  {busyAction === 'sync' ? 'Đang quét...' : '⟳ Quét & Đồng bộ World Bank ngay'}
                </button>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Thêm Luồng Mới Vào DB Server</span></div>
                <form onSubmit={handleSubmitFlow} style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                    <select className="atlas-select" data-testid="flow-src-select" value={flowForm.sourceGeoCode} onChange={(e) => setFlowForm({ ...flowForm, sourceGeoCode: e.target.value })}>
                      {allNodes.length === 0 && <option value="">-- Đang tải nguồn --</option>}
                      {allNodes.map((n) => (<option key={`src-${n.code}`} value={n.code}>{n.name}</option>))}
                    </select>
                    <select className="atlas-select" data-testid="flow-tgt-select" value={flowForm.targetGeoCode} onChange={(e) => setFlowForm({ ...flowForm, targetGeoCode: e.target.value })}>
                      {allNodes.length === 0 && <option value="">-- Đang tải đích --</option>}
                      {allNodes.map((n) => (<option key={`tgt-${n.code}`} value={n.code}>{n.name}</option>))}
                    </select>
                  </div>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 6 }}>
                    <select className="atlas-select" value={flowForm.sectorCode} onChange={(e) => setFlowForm({ ...flowForm, sectorCode: e.target.value })}>
                      {sectors.length === 0 && <option value="">-- Ngành --</option>}
                      {sectors.map((s) => (<option key={s.code} value={s.code}>{s.code}</option>))}
                    </select>
                    <input className="atlas-input" type="number" min="1" max="100" value={flowForm.flowIntensity} onChange={(e) => setFlowForm({ ...flowForm, flowIntensity: e.target.value })} />
                    <input className="atlas-input" type="number" step="0.1" value={flowForm.volumeBillionUsd} onChange={(e) => setFlowForm({ ...flowForm, volumeBillionUsd: e.target.value })} />
                  </div>
                  <input className="atlas-input" data-testid="flow-label-input" value={flowForm.directionLabel} onChange={(e) => setFlowForm({ ...flowForm, directionLabel: e.target.value })} required />
                  <button type="submit" data-testid="flow-submit-btn" className="pill-btn primary" disabled={busyAction === 'addFlow'}>
                    {busyAction === 'addFlow' ? 'Đang lưu...' : '+ Lưu Luồng Lên Server DB'}
                  </button>
                </form>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Nhật ký Quét ({(scannerLogs || []).length})</span></div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5, fontSize: 10.5 }}>
                  {(scannerLogs || []).slice(0, 5).map((log) => (
                    <div key={log.id} style={{ padding: '6px 8px', background: 'rgba(6,11,20,0.6)', borderRadius: 7, border: '1px solid rgba(148,163,184,0.12)' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700 }}>
                        <span style={{ color: '#e2e8f0' }}>{log.sourceName}</span>
                        <span style={{ color: log.status === 'Success' ? '#4ade80' : '#fbbf24' }}>{log.status}</span>
                      </div>
                      <div style={{ color: '#94a3b8', marginTop: 2 }}>{log.message}</div>
                    </div>
                  ))}
                </div>
              </div>
            </>
          )}
        </div>
      </aside>
    </>
  );
}
