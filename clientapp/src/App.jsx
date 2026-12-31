import { useEffect, useMemo, useRef, useState } from 'react';
import L from 'leaflet';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import {
  analyzeFullTextKnowledge,
  clearApiGetCache,
  downloadMacroExport,
  fetchAdminSummary,
  fetchBiSnapshotByToken,
  fetchBreadcrumb,
  fetchFlows,
  fetchForecastSeries,
  fetchGeoNodes,
  fetchHealth,
  fetchInvestmentAdvice,
  fetchKnowledgeDossiers,
  fetchLifecycleSummary,
  fetchMacroEvents,
  fetchMapConfig,
  fetchProducts,
  fetchRealtimeSnapshot,
  fetchRegionDetail,
  fetchRegionIndustries,
  fetchRegionLifecycle,
  fetchScannerLogs,
  fetchScannerStatus,
  fetchSectors,
  fetchServiceAnalysis,
  fetchSsoSession,
  fetchSubIndustries,
  fetchTransitions,
  fetchYearlyStructuralShift,
  logoutSso,
  recomputeForecast,
  refreshRealtimeSnapshot,
  reloadKnowledgePacks,
  syncWorldBankScanner,
  upsertFlowBatch
} from './api';
import {
  getAvailableBasemaps,
  resolveBasemapLayers,
  STORAGE_BASEMAP_ID,
  STORAGE_CUSTOM_KEY,
  STORAGE_CUSTOM_PROVIDER
} from './basemaps';
import WindyFlowCanvas, { SECTOR_COLORS } from './components/WindyFlowCanvas';
import SectorRail from './components/SectorRail';
import ProductDock from './components/ProductDock';
import TimelineScrubber, { TIMELINE_ANCHORS } from './components/TimelineScrubber';
import IntelligenceDrawer from './components/IntelligenceDrawer';
import CountryDeepDivePage from './components/CountryDeepDivePage';
import AnalyticsWorkspacePage from './components/AnalyticsWorkspacePage';
import ApiMapModal from './components/ApiMapModal';
import LifecycleMatrixModal from './components/LifecycleMatrixModal';
import PrivacyConsentModal from './components/PrivacyConsentModal';
import OverviewPage from './pages/OverviewPage.jsx';
import './vinacore-ui/styles/vinacore-responsive.css';
import {
  VinaCopilotDrawer,
  VinaLanguageSwitcher,
  VinaNotifBell,
  VinaPageExportProvider,
  VinaRowDetailHost,
  useVinaPageExportContext
} from './vinacore-ui';
import { VinaSkyTopbar } from './vinacore-ui/components/VinaSkyTopbar.jsx';

function resolveLevelFromZoom(zoom) {
  if (zoom >= 12) return 4;
  if (zoom >= 9) return 3;
  if (zoom >= 6) return 2;
  return 1;
}

const DEFAULT_LAT_LNG = [22.0, 22.0];

function toFiniteLatLng(lat, lng, fallback = DEFAULT_LAT_LNG) {
  const latOk = lat !== null && lat !== undefined && lat !== '';
  const lngOk = lng !== null && lng !== undefined && lng !== '';
  const nLat = latOk ? Number(lat) : NaN;
  const nLng = lngOk ? Number(lng) : NaN;
  return Number.isFinite(nLat) && Number.isFinite(nLng) ? [nLat, nLng] : fallback;
}

function resolveTargetView(node) {
  if (!node) return { center: [...DEFAULT_LAT_LNG], zoom: 1.5 };
  const upper = (node.code || '').toUpperCase();
  if (upper === 'WORLD' || node.level < 0) {
    return { center: [...DEFAULT_LAT_LNG], zoom: 1.5 };
  }
  if (upper === 'RU') {
    // Khung nhìn Á-Âu để thấy rõ cả Nga + hành lang tới Trung Quốc, Ấn Độ, Thổ Nhĩ Kỳ, UAE, Châu Âu
    return { center: [46.0, 64.0], zoom: 3.0 };
  }
  if (upper === 'US') {
    return { center: [24.0, 12.0], zoom: 1.75 };
  }
  if (upper === 'VN') {
    return { center: [16.0, 109.6], zoom: 5.75 };
  }
  if (upper === 'CN') {
    return { center: [26.0, 96.0], zoom: 2.5 };
  }
  const center = toFiniteLatLng(node.lat, node.lng);
  switch (node.level) {
    case 0:
      return { center, zoom: 3 };
    case 1:
      return { center, zoom: ['BR', 'CA', 'AU'].includes(upper) ? 3.5 : 4.5 };
    case 2:
      return { center, zoom: 9 };
    case 3:
      return { center, zoom: 12 };
    case 4:
      return { center, zoom: 14 };
    default:
      return { center, zoom: 4 };
  }
}

const HUB_PRIORITY = new Set([
  'RU', 'US', 'CN', 'VN', 'DE', 'IN', 'BR', 'SA', 'AE', 'JP',
  'GB', 'FR', 'AU', 'ZA', 'CA', 'MX', 'TR', 'ID', 'KR', 'EG',
  'KZ', 'NG', 'AR', 'SG', 'PL', 'TH', 'TW', 'UA', 'KE', 'MA', 'NO', 'SE'
]);

function formatMapNodeLabel(node) {
  if (!node) return '';
  if (node.code === 'RU') return 'Nga';
  if (node.code === 'GB') return 'Anh';
  return node.name || node.code;
}

function rectsOverlap(a, b, pad = 6) {
  return !(
    a.x + a.w + pad < b.x ||
    b.x + b.w + pad < a.x ||
    a.y + a.h + pad < b.y ||
    b.y + b.h + pad < a.y
  );
}

function readStorage(key, fallback) {
  try {
    return window.localStorage.getItem(key) || fallback;
  } catch {
    return fallback;
  }
}

function writeStorage(key, value) {
  try {
    window.localStorage.setItem(key, value);
  } catch (err) { console.warn('[VinaCore]', err?.message || err); }
}

function escapeHtml(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function sanitizeHexColor(color) {
  return typeof color === 'string' && /^#[0-9a-fA-F]{3,8}$/.test(color.trim())
    ? color.trim()
    : '#38bdf8';
}

function isAbortError(err) {
  return err?.name === 'AbortError';
}

/**
 * Thành phần gốc MacroFlow Atlas v2:
 * - Bản đồ Vệ tinh Trái Đất mặc định + Bộ chuyển đổi đa lớp bản đồ miễn phí + API Key Free
 * - Tầng Heatmap Nhiệt Kinh tế + 720 hạt dòng chảy Windy.com + 8 nhãn hành lang chống chồng lấn
 * - Thanh lớp Ngành Windy nổi (9 Ngành + 45 Ngành con) luôn hiển thị trên bản đồ
 * - Dock Trái (92 Sản phẩm & Chuỗi giá trị) + Dock Phải (9 tab thương mại: Sản phẩm, Khu vực, So sánh, Screener CSV...)
 */
const WORKSPACE_ROUTE_ALIASES = {
  'yearly-shift': 'yearly-shift',
  'admin-atlas': 'admin-atlas',
  simulator: 'simulator',
  'shock-sim': 'simulator',
  compare: 'compare',
  screener: 'screener',
  geopolitics: 'geopolitics',
  corridors: 'corridors',
  watchlist: 'watchlist',
  pulses: 'pulses',
  'yield-policy': 'yield-policy',
  realtime: 'realtime',
  products: 'products',
  services: 'services',
  transitions: 'transitions',
  forecast: 'forecast',
  knowledge: 'knowledge',
  scanner: 'scanner'
};

function parseAtlasRoute() {
  if (typeof window === 'undefined') return { mode: 'home' };
  const rawHash = (window.location.hash || '').replace(/^#/, '');
  const rawPath = rawHash.startsWith('/') ? rawHash : (window.location.pathname || '/');
  const [pathPart, hashQuery] = rawPath.split('?');
  const searchParams = new URLSearchParams(hashQuery || window.location.search || '');
  const cleanPath = (pathPart || '/').replace(/\/+$/, '') || '/';

  const countryMatch = cleanPath.match(/^\/country\/([a-zA-Z0-9_-]+)$/);
  if (countryMatch) {
    return {
      mode: 'country',
      countryCode: countryMatch[1].toUpperCase(),
      tab: searchParams.get('tab') || 'overview'
    };
  }

  const wsMatch = cleanPath.match(/^\/workspace\/([a-zA-Z0-9_-]+)$/);
  if (wsMatch) {
    const key = wsMatch[1].toLowerCase();
    return {
      mode: 'workspace',
      panel: WORKSPACE_ROUTE_ALIASES[key] || 'yearly-shift'
    };
  }

  if (cleanPath === '/map') return { mode: 'map' };

  const directSlug = cleanPath.replace(/^\//, '').toLowerCase();
  if (directSlug && WORKSPACE_ROUTE_ALIASES[directSlug]) {
    return {
      mode: 'workspace',
      panel: WORKSPACE_ROUTE_ALIASES[directSlug]
    };
  }

  return { mode: 'home' };
}

function buildWorkspacePath(panel) {
  const normalized = WORKSPACE_ROUTE_ALIASES[(panel || '').toLowerCase()] || 'yearly-shift';
  if (['yearly-shift', 'admin-atlas', 'simulator', 'compare', 'screener'].includes(normalized)) {
    return `/${normalized}`;
  }
  return `/workspace/${normalized}`;
}

const SKY_NAV_GROUPS = [
  {
    id: 'home',
    label: 'Tổng quan',
    direct: true,
    items: [
      { id: 'overview', label: 'Tổng quan', action: 'overview' }
    ]
  },
  {
    id: 'map',
    label: 'Bản đồ',
    direct: true,
    items: [
      { id: 'map-home', label: 'Bản đồ dòng chảy', action: 'map-home' }
    ]
  },
  {
    id: 'g1',
    label: 'Dữ liệu & Quốc gia',
    items: [
      { id: 'country-deepdive', label: 'Hồ sơ Quốc gia Toàn trang', action: 'country-deepdive' },
      { id: 'realtime', label: 'Số liệu Kinh tế & Tỷ giá Live', workspace: 'realtime' },
      { id: 'admin-atlas', label: 'Bản đồ Hành chính (Xã/Phường & 46 QG)', workspace: 'admin-atlas' },
      { id: 'products', label: 'Danh mục 92 Sản phẩm & Chuỗi Giá trị', workspace: 'products' },
      { id: 'dock', label: 'Mở Dock 92 Sản phẩm trên Bản đồ', action: 'dock' },
      { id: 'api', label: 'Nguồn Bản đồ Miễn phí (API Free)', action: 'api' }
    ]
  },
  {
    id: 'g2',
    label: 'Dòng tiền & Dự báo',
    items: [
      { id: 'yearly-shift', label: 'Dự báo Dịch chuyển Cơ cấu 2026–2036', workspace: 'yearly-shift' },
      { id: 'corridors', label: 'Tuyến Thương mại & Dòng vốn', workspace: 'corridors' },
      { id: 'yield-policy', label: 'Lợi suất Trái phiếu & Lãi suất NHTW', workspace: 'yield-policy' },
      { id: 'services', label: 'Sức khỏe Dịch vụ & Cố vấn Đầu tư', workspace: 'services' },
      { id: 'forecast', label: 'Dự báo Kịch bản P10 / P50 / P90', workspace: 'forecast' },
      { id: 'transitions', label: 'Chuyển đổi & Thay thế Ngành Lịch sử', workspace: 'transitions' }
    ]
  },
  {
    id: 'g3',
    label: 'Phân tích & Rủi ro',
    items: [
      { id: 'compare', label: 'So sánh Đa Quốc gia & Thời kỳ', workspace: 'compare' },
      { id: 'screener', label: 'Screener Cơ hội Đầu tư Toàn cầu', workspace: 'screener' },
      { id: 'geopolitics', label: 'Địa chính trị, Nguyên thủ & Niềm tin 2036', workspace: 'geopolitics' },
      { id: 'simulator', label: 'Thuế quan, CBAM EU & Mô phỏng Cú sốc', workspace: 'simulator' },
      { id: 'watchlist', label: 'Watchlist & Cảnh báo Ngưỡng SLA', workspace: 'watchlist' },
      { id: 'pulses', label: 'BI Pulse & Lịch phát Bản tin', workspace: 'pulses' },
      { id: 'knowledge', label: 'Kho Tri thức Địa kinh tế Toàn văn', workspace: 'knowledge' },
      { id: 'scanner', label: 'World Bank Auto-Scan & Luồng DB', workspace: 'scanner' }
    ]
  },
  {
    id: 'g4',
    label: 'Quản trị',
    items: [
      { id: 'matrix', label: 'Bảng Chu kỳ 46 Quốc gia', action: 'matrix' },
      { id: 'privacy', label: 'Quyền riêng tư (NĐ 13/2023)', action: 'privacy' }
    ]
  }
];

/**
 * Cổng xác thực MiniSSO toàn trang: không sidebar, không topbar, không popup đăng nhập trước khi xác thực.
 */
export function SsoGate({ children }) {
  const [session, setSession] = useState(null);
  const [checked, setChecked] = useState(false);
  const [ssoError, setSsoError] = useState('');

  useEffect(() => {
    try {
      const qs = new URLSearchParams(window.location.search);
      const err = qs.get('sso_error');
      if (err) {
        setSsoError(err);
        qs.delete('sso_error');
        const nextQuery = qs.toString();
        const nextUrl = `${window.location.pathname}${nextQuery ? `?${nextQuery}` : ''}${window.location.hash}`;
        window.history.replaceState({}, '', nextUrl);
      }
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  }, []);

  useEffect(() => {
    let cancelled = false;
    fetchSsoSession()
      .then((s) => {
        if (!cancelled) setSession(s || null);
      })
      .catch(() => {})
      .finally(() => {
        if (!cancelled) setChecked(true);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const authenticated = Boolean(session?.authenticated);

  const startSsoLogin = () => {
    window.location.assign(
      `${session?.ssoLoginUrl || '/api/auth/sso/login'}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search + window.location.hash)}`
    );
  };

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1';
        } catch {
          return false;
        }
      })()
  );

  useEffect(() => {
    if (authenticated) {
      try {
        sessionStorage.removeItem('vc_sso_retried');
      } catch (err) { console.warn('[VinaCore]', err?.message || err); }
      return;
    }
    if (!checked) return;
    if (!ssoError) {
      startSsoLogin();
      return;
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try {
            sessionStorage.setItem('vc_sso_retried', '1');
          } catch (err) { console.warn('[VinaCore]', err?.message || err); }
          startSsoLogin();
        }, 1200);
        return () => clearTimeout(t);
      }
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [checked, authenticated, ssoError]);

  if (!checked || (!authenticated && (!ssoError || ssoRetrying))) {
    return (
      <div
        data-testid="sso-splash"
        style={{
          minHeight: '100dvh',
          display: 'grid',
          placeItems: 'center',
          background: '#0f172a',
          color: '#e2e8f0',
          fontSize: 14,
          fontWeight: 600,
          padding: 16,
          textAlign: 'center'
        }}
      >
        Đang đồng bộ phiên đăng nhập tập trung MiniSSO...
      </div>
    );
  }

  if (!authenticated) {
    return (
      <div
        data-testid="sso-login-card"
        style={{
          minHeight: '100dvh',
          display: 'grid',
          placeItems: 'center',
          background: '#0f172a',
          color: '#e2e8f0',
          padding: 16
        }}
      >
        <div
          style={{
            width: 'min(420px, 100%)',
            padding: 24,
            borderRadius: 16,
            background: 'rgba(15, 23, 42, 0.96)',
            border: '1px solid rgba(148, 163, 184, 0.3)',
            display: 'flex',
            flexDirection: 'column',
            gap: 12,
            textAlign: 'center'
          }}
        >
          <div style={{ fontSize: 18, fontWeight: 800 }}>MacroFlow Atlas</div>
          <div style={{ fontSize: 12.5, color: '#fca5a5' }}>
            Đăng nhập MiniSSO không hoàn tất ({ssoError}).
          </div>
          <button type="button" className="pill-btn primary" style={{ padding: '10px 14px', fontSize: 13 }} onClick={startSsoLogin}>
            Đăng nhập qua MiniSSO
          </button>
        </div>
      </div>
    );
  }

  return children(session, setSession);
}

function MacroFlowAtlasContent({ ssoSession, setSsoSession }) {
  const mapContainerRef = useRef(null);
  const mapInstanceRef = useRef(null);
  const tileGroupRef = useRef(null);
  const markerLayerRef = useRef(null);
  const toastTimerRef = useRef(null);
  const modalLifecycleAbortRef = useRef(null);
  const mobileNavBackdropRef = useRef(false);
  const { exportConfig } = useVinaPageExportContext();
  const [navQuery, setNavQuery] = useState('');

  const [mapReady, setMapReady] = useState(null);
  const [zoomLevel, setZoomLevel] = useState(2);

  // Basemap state v4: ưu tiên MapTiler HD qua proxy máy chủ khi có MAPTILER_API_KEY, fallback Esri 0-key
  const [serverMapConfig, setServerMapConfig] = useState({
    hasMapTiler: false,
    defaultStyle: 'esri-dark',
    tileProxyPrefix: '/api/v1/map/tiles'
  });
  const [seedReady, setSeedReady] = useState(false);
  const [basemapId, setBasemapId] = useState(() => readStorage(STORAGE_BASEMAP_ID, ''));
  const [customProvider, setCustomProvider] = useState(() => readStorage(STORAGE_CUSTOM_PROVIDER, 'openfreemap'));
  const [customApiKey, setCustomApiKey] = useState(() => readStorage(STORAGE_CUSTOM_KEY, ''));
  const [apiModalOpen, setApiModalOpen] = useState(false);
  const [privacyModalOpen, setPrivacyModalOpen] = useState(false);

  const [atlasRoute, setAtlasRoute] = useState(() => parseAtlasRoute());
  const [allNodes, setAllNodes] = useState([]);
  const [sectors, setSectors] = useState([]);
  const [subIndustries, setSubIndustries] = useState([]);
  const [selectedGeoCode, setSelectedGeoCode] = useState(() => {
    const r = parseAtlasRoute();
    return r.mode === 'country' && r.countryCode ? r.countryCode : 'WORLD';
  });
  const [breadcrumb, setBreadcrumb] = useState([]);
  const [childNodes, setChildNodes] = useState([]);
  const [regionDetail, setRegionDetail] = useState(null);
  const [regionIndustries, setRegionIndustries] = useState(null);
  const [regionLifecycle, setRegionLifecycle] = useState(null);
  const [lifecycleSummaries, setLifecycleSummaries] = useState([]);
  const [matrixModalOpen, setMatrixModalOpen] = useState(false);
  const anyModalOpen = apiModalOpen || privacyModalOpen || matrixModalOpen;
  useEffect(() => {
    if (!anyModalOpen) return undefined;
    const onKey = (e) => {
      if (e.key !== 'Escape') return;
      setApiModalOpen(false);
      setPrivacyModalOpen(false);
      setMatrixModalOpen(false);
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [anyModalOpen]);
  const [matrixModalLifecycle, setMatrixModalLifecycle] = useState(null);
  const [showCountryBadges, setShowCountryBadges] = useState(true);
  const [realtimeSnapshot, setRealtimeSnapshot] = useState(null);
  const [signalRConnected, setSignalRConnected] = useState(false);
  const [tickerNewsIndex, setTickerNewsIndex] = useState(0);

  const [year, setYear] = useState(2026);
  const [activeSector, setActiveSector] = useState('ALL');
  const [activeSubIndustry, setActiveSubIndustry] = useState('ALL');
  const [flowTypeFilter, setFlowTypeFilter] = useState('ALL');
  const [scenario, setScenario] = useState('baseline');
  const [isPlaying, setIsPlaying] = useState(false);

  // Product intelligence state
  const [allProducts, setAllProducts] = useState([]);
  const [productsCatalog, setProductsCatalog] = useState(null);
  const [productFilters, setProductFilters] = useState({ q: '', verdict: 'ALL' });
  const [selectedProduct, setSelectedProduct] = useState(null);

  const [flows, setFlows] = useState([]);
  const [analysis, setAnalysis] = useState(null);
  const [forecast, setForecast] = useState(null);
  const [investmentAdvice, setInvestmentAdvice] = useState(null);
  const [transitions, setTransitions] = useState([]);
  const [transitionFilters, setTransitionFilters] = useState({
    geoCodes: ['WORLD', 'VN', 'US', 'CN'],
    fromYear: -3000,
    toYear: 2036
  });
  const [dossierResponse, setDossierResponse] = useState(null);
  const [knowledgeFilters, setKnowledgeFilters] = useState({
    pillar: 'ALL',
    query: ''
  });
  const [events, setEvents] = useState([]);
  const [scannerLogs, setScannerLogs] = useState([]);
  const [scannerStatus, setScannerStatus] = useState(null);
  const [healthStats, setHealthStats] = useState(null);
  const [adminSummary, setAdminSummary] = useState(null);
  const [activeAdminTarget, setActiveAdminTarget] = useState(null);
  const [yearlyShiftData, setYearlyShiftData] = useState(null);
  const [yearlyShiftLoading, setYearlyShiftLoading] = useState(false);
  const [yearlyShiftError, setYearlyShiftError] = useState('');

  const [leftDockOpen, setLeftDockOpen] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth >= 1660 : false
  );
  const [drawerOpen, setDrawerOpen] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth >= 1280 : true
  );
  const [activeTab, setActiveTab] = useState('lifecycle');
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [busyAction, setBusyAction] = useState('');
  const [exportingType, setExportingType] = useState('');
  const [toastMsg, setToastMsg] = useState('');

  const handleExportReport = async (type) => {
    if (exportingType) return;
    setExportingType(type);
    try {
      if (type === 'xlsx') {
        if (exportConfig?.onExportExcel) {
          await exportConfig.onExportExcel();
          showToast(`Đã xuất Excel (.xlsx): ${exportConfig.title || 'MacroFlow Atlas'}`);
        } else {
          await downloadMacroExport('macro.xlsx', 'macroflow-atlas-2026-2036.xlsx');
          showToast('Đã xuất báo cáo Excel MacroFlow Atlas (.xlsx).');
        }
      } else {
        if (exportConfig?.onExportPdf) {
          await exportConfig.onExportPdf();
          showToast(`Đã tạo báo cáo PDF (.pdf): ${exportConfig.title || 'MacroFlow Atlas'}`);
        } else {
          await downloadMacroExport('macro.pdf', 'macroflow-atlas-report.pdf');
          showToast('Đã tạo báo cáo PDF MacroFlow Atlas (.pdf).');
        }
      }
    } catch (err) {
      showToast(err?.message || 'Lỗi khi xuất báo cáo.');
    } finally {
      setExportingType('');
    }
  };

  // SkyCS topbar active item key
  const activeSkyKey = atlasRoute.mode === 'country'
    ? 'country-deepdive'
    : atlasRoute.mode === 'workspace'
      ? atlasRoute.panel
      : atlasRoute.mode === 'home' ? 'overview' : 'map-home';

  const handleSsoLogout = async () => {
    try {
      const res = await logoutSso();
      setSsoSession((prev) => (prev ? { ...prev, authenticated: false, name: null, email: null } : null));
      if (res?.ssoLogoutUrl) {
        window.location.href = res.ssoLogoutUrl;
        return;
      }
      showToast('Đã đăng xuất phiên MiniSSO.');
    } catch {
      showToast('Đã đăng xuất phiên làm việc.');
    }
  };

  const ssoAuthority = ssoSession?.ssoAuthority || 'https://minisso-pw2f.onrender.com';
  const ssoLoginUrl = `${ssoSession?.ssoLoginUrl || '/api/auth/sso/login'}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search + window.location.hash)}`;
  const ssoRegisterUrl = ssoSession?.ssoRegisterUrl || `${ssoAuthority}/register`;
  const ssoUserBadge = ssoSession?.authenticated
    ? `[${ssoSession?.tenant || 'VinaCore'}] ${ssoSession?.name || ssoSession?.email || 'Tài khoản'}`
    : '';

  const showToast = (msg) => {
    setToastMsg(msg);
    if (toastTimerRef.current) clearTimeout(toastTimerRef.current);
    toastTimerRef.current = setTimeout(() => setToastMsg(''), 3500);
  };

  // 1. Khởi tạo bản đồ Leaflet ở góc nhìn Toàn cầu [22, 20], zoom 2 (thấy toàn bộ Trái Đất)
  useEffect(() => {
    if (!mapContainerRef.current || mapInstanceRef.current) return;

    const map = L.map(mapContainerRef.current, {
      center: [22.0, 22.0],
      zoom: 1.5,
      minZoom: 1.5,
      maxZoom: 17,
      zoomSnap: 0.25,
      zoomControl: false,
      worldCopyJump: true,
      dragging: true,
      inertia: true,
      inertiaDeceleration: 2400,
      inertiaMaxSpeed: 1800,
      scrollWheelZoom: true,
      doubleClickZoom: true,
      touchZoom: true,
      boxZoom: true
    });

    const tileGroup = L.layerGroup().addTo(map);
    tileGroupRef.current = tileGroup;

    L.control.zoom({ position: 'bottomright' }).addTo(map);

    const markerLayer = L.layerGroup().addTo(map);
    markerLayerRef.current = markerLayer;
    mapInstanceRef.current = map;
    window.__macroflowMap = map;

    const syncMapMeta = () => {
      if (mapContainerRef.current) {
        try {
          const c = map.getCenter();
          if (c && Number.isFinite(c.lat) && Number.isFinite(c.lng)) {
            mapContainerRef.current.setAttribute('data-center', `${c.lat.toFixed(4)},${c.lng.toFixed(4)}`);
          }
          const z = map.getZoom();
          if (Number.isFinite(z)) {
            mapContainerRef.current.setAttribute('data-zoom', String(z));
          }
        } catch (err) {
          console.warn('[MacroFlowAtlas] syncMapMeta skipped:', err?.message || err);
        }
      }
    };
    syncMapMeta();
    setZoomLevel(map.getZoom());
    map.on('move moveend', syncMapMeta);
    map.on('zoomend', () => {
      setZoomLevel(map.getZoom());
      syncMapMeta();
    });

    setMapReady(map);

    return () => {
      if (toastTimerRef.current) clearTimeout(toastTimerRef.current);
      modalLifecycleAbortRef.current?.abort();
      if (window.__macroflowMap === map) {
        delete window.__macroflowMap;
      }
      map.remove();
      mapInstanceRef.current = null;
      setMapReady(null);
    };
  }, []);

  useEffect(() => {
    const m = mapInstanceRef.current;
    if (!m) return;
    if (atlasRoute.mode !== 'map') {
      try { m.stop(); } catch (err) { console.warn('[MacroFlowAtlas] map stop skipped:', err?.message || err); }
    } else {
      try { m.invalidateSize({ animate: false }); } catch (err) { console.warn('[MacroFlowAtlas] map invalidateSize skipped:', err?.message || err); }
    }
  }, [atlasRoute.mode]);

  // 1b. Tải cấu hình MapTiler HD từ máy chủ & cập nhật lớp bản đồ nền (không lộ khóa API)
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    fetchMapConfig({ signal: controller.signal })
      .then((cfg) => {
        if (cancelled || !cfg) return;
        setServerMapConfig(cfg);
        const saved = readStorage(STORAGE_BASEMAP_ID, '');
        if (!saved) {
          setBasemapId(cfg.defaultStyle || (cfg.hasMapTiler ? 'maptiler-dataviz-dark' : 'esri-dark'));
        }
      })
      .catch((err) => {
        if (cancelled || isAbortError(err)) return;
        if (!readStorage(STORAGE_BASEMAP_ID, '')) {
          setBasemapId('esri-dark');
        }
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, []);

  const hasCustomMapTiler = useMemo(() => {
    return (customProvider === 'maptiler_dark' || customProvider === 'maptiler_hybrid') &&
      Boolean((customApiKey || '').trim());
  }, [customProvider, customApiKey]);

  const hasAnyMapTiler = Boolean(serverMapConfig?.hasMapTiler) || hasCustomMapTiler;

  const availableBasemaps = useMemo(
    () => getAvailableBasemaps(hasAnyMapTiler),
    [hasAnyMapTiler]
  );

  const effectiveBasemapId = basemapId || (hasAnyMapTiler ? 'maptiler-dataviz-dark' : 'esri-dark');

  const resolvedBasemap = useMemo(
    () =>
      resolveBasemapLayers(
        effectiveBasemapId,
        customProvider,
        customApiKey,
        Boolean(serverMapConfig?.hasMapTiler),
        serverMapConfig?.tileProxyPrefix || '/api/v1/map/tiles'
      ),
    [effectiveBasemapId, customProvider, customApiKey, serverMapConfig]
  );

  useEffect(() => {
    const group = tileGroupRef.current;
    if (!group) return;
    group.clearLayers();
    resolvedBasemap.layers.forEach((layerCfg) => {
      const tl = L.tileLayer(layerCfg.url, layerCfg.options || {});
      tl.on('tileerror', () => {
        // Tránh bắn lỗi chưa bắt lên console khi nhà cung cấp tile giới hạn tốc độ tạm thời
      });
      tl.addTo(group);
    });
    if (basemapId) {
      writeStorage(STORAGE_BASEMAP_ID, basemapId);
    }
  }, [basemapId, resolvedBasemap]);

  // 2. Tải dữ liệu khởi tạo (GeoNodes, Sectors, SubIndustries, Products, Health, Scanner)
  // Nếu Neon PostgreSQL đang seed nền (!seedReady), poll /api/v1/health mỗi 2s (tối đa 15 lần) rồi kích hoạt nạp lại đồng bộ
  useEffect(() => {
    let cancelled = false;
    let pollTimer = null;
    let activeController = new AbortController();

    const loadInitial = (signal) =>
      Promise.all([
        fetchGeoNodes({}, { signal }),
        fetchSectors({ signal }),
        fetchSubIndustries(null, { signal }),
        fetchProducts({}, { signal }),
        fetchScannerLogs({ signal }),
        fetchScannerStatus({ signal }).catch((err) => (isAbortError(err) ? Promise.reject(err) : null)),
        fetchHealth({ signal }).catch((err) => (isAbortError(err) ? Promise.reject(err) : null))
      ]).then(([nodesData, sectorsData, subsData, prodData, logsData, statusData, healthData]) => {
        if (cancelled) return null;
        setAllNodes(nodesData);
        setSectors(sectorsData);
        setSubIndustries(subsData);
        setAllProducts(prodData?.items || []);
        setProductsCatalog(prodData);
        setScannerLogs(logsData);
        if (statusData) setScannerStatus(statusData);
        if (healthData) setHealthStats(healthData);
        return healthData;
      });

    const scheduleHealthPoll = (attempt) => {
      if (cancelled || attempt >= 15) return;
      pollTimer = setTimeout(async () => {
        if (cancelled) return;
        const pollCtrl = new AbortController();
        activeController = pollCtrl;
        try {
          const health = await fetchHealth({ signal: pollCtrl.signal });
          if (cancelled) return;
          if (health) setHealthStats(health);
          if (health?.seedReady) {
            clearApiGetCache();
            const reloadCtrl = new AbortController();
            activeController = reloadCtrl;
            await loadInitial(reloadCtrl.signal).catch((err) => {
              if (!cancelled && !isAbortError(err)) {
                showToast(`Lỗi nạp dữ liệu sau khi khởi tạo DB: ${err.message}`);
              }
            });
            if (!cancelled) setSeedReady(true);
            return;
          }
        } catch (err) {
          if (cancelled || isAbortError(err)) return;
        }
        scheduleHealthPoll(attempt + 1);
      }, 2000);
    };

    loadInitial(activeController.signal)
      .then((healthData) => {
        if (cancelled) return;
        if (healthData?.seedReady) {
          setSeedReady(true);
        } else {
          scheduleHealthPoll(0);
        }
      })
      .catch((err) => {
        if (cancelled || isAbortError(err)) return;
        scheduleHealthPoll(0);
      });

    return () => {
      cancelled = true;
      if (pollTimer) clearTimeout(pollTimer);
      activeController.abort();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // 2a. Reload danh mục sản phẩm (dùng sau CRUD ProductDock)
  const reloadProducts = async () => {
    try {
      const [allRes, filteredRes] = await Promise.all([
        fetchProducts({}),
        fetchProducts({ sectorCode: activeSector, q: productFilters.q, verdict: productFilters.verdict })
      ]);
      setAllProducts(allRes?.items || []);
      setProductsCatalog(filteredRes);
    } catch (err) {
      showToast(`Lỗi tải lại sản phẩm: ${err.message}`);
    }
  };

  // 2b. Lọc danh mục sản phẩm theo ngành, từ khóa và khuyến nghị
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    fetchProducts(
      {
        sectorCode: activeSector,
        q: productFilters.q,
        verdict: productFilters.verdict
      },
      { signal: controller.signal }
    )
      .then((res) => {
        if (!cancelled) setProductsCatalog(res);
      })
      .catch((err) => {
        if (!cancelled && !isAbortError(err)) showToast(`Lỗi lọc sản phẩm: ${err.message}`);
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [activeSector, productFilters]);

  // 3. Tải breadcrumb, nút con, chi tiết sản phẩm, hồ sơ 9 ngành + 45 phân ngành & Chu kỳ chuyển đổi 4 giai đoạn
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    const opts = { signal: controller.signal };
    Promise.all([
      fetchBreadcrumb(selectedGeoCode, opts).catch((err) => (isAbortError(err) ? Promise.reject(err) : [])),
      fetchGeoNodes({ parentCode: selectedGeoCode }, opts).catch((err) => (isAbortError(err) ? Promise.reject(err) : [])),
      fetchRegionDetail(selectedGeoCode, year, opts).catch((err) => (isAbortError(err) ? Promise.reject(err) : null)),
      fetchRegionIndustries(selectedGeoCode, year, opts).catch((err) => (isAbortError(err) ? Promise.reject(err) : null)),
      fetchRegionLifecycle(selectedGeoCode, year, opts).catch((err) => (isAbortError(err) ? Promise.reject(err) : null))
    ])
      .then(([crumb, children, detail, indData, lifeData]) => {
        if (cancelled) return;
        setBreadcrumb(crumb);
        setChildNodes(children);
        setRegionDetail(detail);
        setRegionIndustries(indData);
        setRegionLifecycle(lifeData);
      })
      .catch((err) => {
        if (!cancelled && !isAbortError(err)) {
          // Bỏ qua lỗi cục bộ khi DB đang khởi tạo
        }
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [selectedGeoCode, year, seedReady]);

  // 3a. Tải bảng tóm tắt Chu kỳ & Tỷ lệ chuyển đổi 46+ quốc gia cho nhãn bản đồ & Ma trận
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    fetchLifecycleSummary(year, { signal: controller.signal })
      .then((rows) => {
        if (!cancelled && Array.isArray(rows)) setLifecycleSummaries(rows);
      })
      .catch((err) => {
        if (cancelled || isAbortError(err)) return;
        // Giữ nguyên danh sách trước đó nếu mạng tạm thời gián đoạn
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [year, seedReady]);

  // 3a-v5. Tải thống kê độ phủ 4 tầng hành chính (46 QG · 63 Tỉnh VN · 10.051 Xã/Phường + OSM Live)
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    fetchAdminSummary({ signal: controller.signal })
      .then((summary) => {
        if (!cancelled && summary) setAdminSummary(summary);
      })
      .catch((err) => {
        if (!cancelled && !isAbortError(err)) {
          // Giữ giá trị hiện có nếu server đang khởi tạo
        }
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [seedReady]);

  // 3a-v5b. Tải dự báo chuyển dịch cơ cấu từng năm (2026–2036) cho địa bàn hoặc xã/phường đang chọn
  useEffect(() => {
    const targetCode = activeAdminTarget?.code || selectedGeoCode || 'WORLD';
    let cancelled = false;
    const controller = new AbortController();
    setYearlyShiftLoading(true);
    setYearlyShiftError('');
    fetchYearlyStructuralShift(
      targetCode,
      { fromYear: 2026, toYear: 2036, scenario },
      { signal: controller.signal }
    )
      .then((res) => {
        if (!cancelled) setYearlyShiftData(res);
      })
      .catch((err) => {
        if (!cancelled && !isAbortError(err)) {
          setYearlyShiftError(err.message || 'Không tải được dữ liệu dự báo từng năm.');
        }
      })
      .finally(() => {
        if (!cancelled) setYearlyShiftLoading(false);
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [selectedGeoCode, activeAdminTarget?.code, scenario, seedReady]);

  // 3b. Kết nối SignalR Real-time Hub (/hubs/macro-live) + fallback snapshot tức thì
  useEffect(() => {
    let cancelled = false;
    fetchRealtimeSnapshot()
      .then((snap) => {
        if (!cancelled && snap) setRealtimeSnapshot(snap);
      })
      .catch(() => {
        // Bỏ qua nếu server đang khởi động
      });

    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/macro-live')
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    conn.on('ReceiveLiveTick', (snap) => {
      if (!cancelled && snap) {
        setRealtimeSnapshot(snap);
        setSignalRConnected(true);
      }
    });
    conn.onreconnecting(() => {
      if (!cancelled) setSignalRConnected(false);
    });
    conn.onreconnected(() => {
      if (!cancelled) setSignalRConnected(true);
    });
    conn.onclose(() => {
      if (!cancelled) setSignalRConnected(false);
    });

    conn
      .start()
      .then(() => {
        if (!cancelled) setSignalRConnected(true);
      })
      .catch(() => {
        if (!cancelled) setSignalRConnected(false);
      });

    const newsTimer = setInterval(() => {
      setTickerNewsIndex((prev) => prev + 1);
    }, 6500);

    return () => {
      cancelled = true;
      clearInterval(newsTimer);
      conn.stop().catch(() => {});
    };
  }, []);

  // 4. Tải luồng dòng chảy từ DB server (kèm featuredProducts)
  const displayLevel = resolveLevelFromZoom(zoomLevel);

  const reloadFlows = async (signal) => {
    try {
      const selUpper = (selectedGeoCode || 'WORLD').toUpperCase();
      const isVnFocus = selUpper === 'VN' || selUpper.startsWith('VN-');
      const parentHint = isVnFocus
        ? (selUpper.startsWith('VN-') && displayLevel >= 3 ? selUpper : 'VN')
        : null;
      const effectiveLevel = isVnFocus ? Math.max(displayLevel, 2) : displayLevel;

      const data = await fetchFlows(
        {
          year,
          sector: activeSector,
          level: effectiveLevel,
          parentCode: parentHint,
          subIndustry: activeSubIndustry,
          flowType: flowTypeFilter
        },
        signal ? { signal } : {}
      );
      if (!signal?.aborted) setFlows(data);
    } catch (err) {
      if (!isAbortError(err)) showToast(`Lỗi tải luồng: ${err.message}`);
    }
  };

  useEffect(() => {
    const controller = new AbortController();
    reloadFlows(controller.signal);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [year, activeSector, activeSubIndustry, flowTypeFilter, displayLevel, selectedGeoCode, seedReady]);

  // 5. Tải phân tích Dịch vụ, Dự báo 10 năm, Cố vấn Đầu tư & Sự kiện lịch sử
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    const opts = { signal: controller.signal };
    const forecastSector = activeSector === 'ALL' ? 'SERVICES' : activeSector;
    Promise.all([
      fetchServiceAnalysis(selectedGeoCode, year, opts),
      fetchForecastSeries(selectedGeoCode, forecastSector, scenario, opts),
      fetchInvestmentAdvice(selectedGeoCode, year, scenario, opts),
      fetchMacroEvents({ year, geoCode: selectedGeoCode }, opts)
    ])
      .then(([svcData, fcData, advData, evData]) => {
        if (cancelled) return;
        setAnalysis(svcData);
        setForecast(fcData);
        setInvestmentAdvice(advData);
        setEvents(evData);
      })
      .catch((err) => {
        if (!cancelled && !isAbortError(err)) showToast(`Lỗi phân tích: ${err.message}`);
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [selectedGeoCode, year, activeSector, scenario, seedReady]);

  // 6. Tải chuyển đổi ngành
  useEffect(() => {
    let cancelled = false;
    const controller = new AbortController();
    fetchTransitions(transitionFilters, { signal: controller.signal })
      .then((res) => {
        if (!cancelled) setTransitions(res);
      })
      .catch((err) => {
        if (!cancelled && !isAbortError(err)) showToast(`Lỗi tải chuyển đổi ngành: ${err.message}`);
      });
    return () => {
      cancelled = true;
      controller.abort();
    };
  }, [transitionFilters]);

  // 7. Tải kho hồ sơ tri thức
  const reloadDossiers = async (signal) => {
    try {
      const data = await fetchKnowledgeDossiers(
        {
          pillar: knowledgeFilters.pillar,
          geoCode: 'ALL',
          q: knowledgeFilters.query
        },
        signal ? { signal } : {}
      );
      if (!signal?.aborted) setDossierResponse(data);
    } catch (err) {
      if (!isAbortError(err)) showToast(`Lỗi tải kho tri thức: ${err.message}`);
    }
  };

  useEffect(() => {
    const controller = new AbortController();
    reloadDossiers(controller.signal);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [knowledgeFilters]);

  // 8. Phát tự động dòng thời gian
  useEffect(() => {
    if (!isPlaying) return;
    const timer = setInterval(() => {
      setYear((prev) => {
        const idx = TIMELINE_ANCHORS.indexOf(prev);
        const nextIdx = idx < 0 || idx >= TIMELINE_ANCHORS.length - 1 ? 0 : idx + 1;
        return TIMELINE_ANCHORS[nextIdx];
      });
    }, 1150);
    return () => clearInterval(timer);
  }, [isPlaying]);

  // 9. Vẽ marker địa bàn động theo cấp zoom (chống chồng lấn thông minh ở zoom toàn cầu + hiển thị đủ 14 tỉnh FDI Việt Nam)
  const visibleMarkers = useMemo(() => {
    if (allNodes.length === 0) return [];
    const selUpper = (selectedGeoCode || 'WORLD').toUpperCase();
    const isVnFocus = selUpper === 'VN' || selUpper.startsWith('VN-');
    const byLevel = allNodes.filter((n) => n.level === displayLevel);

    if (isVnFocus || zoomLevel >= 5.2) {
      const vnProvinces = allNodes.filter((n) => n.level === 2 && n.parentCode === 'VN');
      const investorCodes = new Set(['US', 'KR', 'JP', 'SG', 'TW', 'CN', 'DE', 'NL', 'AE', 'TH']);
      const investors = allNodes.filter((n) => n.level === 1 && investorCodes.has((n.code || '').toUpperCase()));
      const merged = new Map();
      vnProvinces.forEach((n) => merged.set(n.code, n));
      investors.forEach((n) => merged.set(n.code, n));
      byLevel.forEach((n) => merged.set(n.code, n));
      const selected = allNodes.find((n) => n.code === selectedGeoCode && n.level >= 0);
      if (selected) merged.set(selected.code, selected);
      return Array.from(merged.values());
    }

    const selected = allNodes.find((n) => n.code === selectedGeoCode && n.level >= 0);
    if (selected && !byLevel.some((n) => n.code === selected.code)) {
      return [selected, ...byLevel];
    }
    return byLevel;
  }, [allNodes, displayLevel, selectedGeoCode, zoomLevel]);

  const handleSelectGeo = (nodeOrCode) => {
    const codeStr = typeof nodeOrCode === 'string' ? nodeOrCode : nodeOrCode?.code;
    const node =
      typeof nodeOrCode === 'string'
        ? allNodes.find((n) => n.code.toUpperCase() === codeStr.toUpperCase())
        : nodeOrCode;

    const resolvedCode = node?.code || codeStr?.toUpperCase();
    if (!resolvedCode) return;

    setActiveAdminTarget(null);
    setSelectedGeoCode(resolvedCode);
    setActiveTab('lifecycle');
    setDrawerOpen(true);

    if (mapInstanceRef.current) {
      const view = resolveTargetView(resolvedCode === 'WORLD' ? { code: 'WORLD', level: -1 } : node);
      const safeCenter = toFiniteLatLng(view?.center?.[0], view?.center?.[1]);
      const safeZoom = Number.isFinite(Number(view?.zoom)) ? Number(view.zoom) : 2;
      const m = mapInstanceRef.current;
      const mSize = m.getSize();
      try {
        m.stop();
        if (mSize && mSize.x > 40 && mSize.y > 40) m.setView(safeCenter, safeZoom, { animate: false });
      } catch (err) {
        console.warn('[MacroFlowAtlas] handleSelectGeo setView skipped:', err?.message || err);
        showToast('Không thể định vị bản đồ tới khu vực đã chọn.');
      }
    }
  };

  const handleFocusAdminTarget = (target, options = {}) => {
    if (!target?.code) return;
    setActiveAdminTarget(target);

    if (target.countryCode) {
      const cUpper = target.countryCode.toUpperCase();
      const matchedCountry = allNodes.find((n) => n.level === 1 && n.code.toUpperCase() === cUpper);
      if (matchedCountry && selectedGeoCode.toUpperCase() !== matchedCountry.code.toUpperCase()) {
        setSelectedGeoCode(matchedCountry.code);
      }
    }

    if (options?.switchToYearly) {
      setActiveTab('yearly-shift');
      setDrawerOpen(true);
    }

    const lat = target.lat !== null && target.lat !== undefined && target.lat !== '' ? Number(target.lat) : NaN;
    const lng = target.lng !== null && target.lng !== undefined && target.lng !== '' ? Number(target.lng) : NaN;
    if (mapInstanceRef.current && Number.isFinite(lat) && Number.isFinite(lng) && (lat !== 0 || lng !== 0)) {
      const safeCenter = toFiniteLatLng(lat, lng);
      const targetZoom = target.level === 4 ? 11 : target.level === 3 ? 9 : 6.5;
      const m = mapInstanceRef.current;
      const mSize = m.getSize();
      try {
        m.stop();
        if (mSize && mSize.x > 40 && mSize.y > 40) m.setView(safeCenter, targetZoom, { animate: false });
      } catch (err) {
        console.warn('[MacroFlowAtlas] handleFocusAdminTarget setView skipped:', err?.message || err);
        showToast('Không thể định vị bản đồ tới địa bàn mục tiêu.');
      }
    }
  };

  const handleOpenYearlyShiftForTarget = (target) => {
    handleFocusAdminTarget(target, { switchToYearly: true });
  };

  const handleSelectProduct = (product) => {
    setSelectedProduct(product);
    if (!product) return;

    setActiveTab('products');
    setDrawerOpen(true);

    const regionCodes = (product.primaryRegions || '')
      .split(',')
      .map((s) => s.trim())
      .filter((s) => s && s !== 'WORLD');

    if (regionCodes.length > 0 && !regionCodes.includes(selectedGeoCode)) {
      const matchNode = regionCodes
        .map((c) => allNodes.find((n) => n.code.toUpperCase() === c.toUpperCase()))
        .find(Boolean);
      if (matchNode && mapInstanceRef.current) {
        setSelectedGeoCode(matchNode.code);
        const view = resolveTargetView(matchNode);
        const safeCenter = toFiniteLatLng(view?.center?.[0], view?.center?.[1]);
        const safeZoom = Number.isFinite(Number(view?.zoom)) ? Math.max(4, Number(view.zoom)) : 4;
        const m = mapInstanceRef.current;
        const mSize = m.getSize();
        try {
          m.stop();
          if (mSize && mSize.x > 40 && mSize.y > 40) m.setView(safeCenter, safeZoom, { animate: false });
        } catch (err) {
          console.warn('[MacroFlowAtlas] handleSelectProduct setView skipped:', err?.message || err);
          showToast('Không thể định vị bản đồ tới thị trường sản phẩm.');
        }
      }
    }
  };

  const handleSelectFlowBadge = (edge, topProduct) => {
    const selUpper = (selectedGeoCode || 'WORLD').toUpperCase();
    if (edge) {
      const partnerCode =
        edge.sourceGeoCode?.toUpperCase() === selUpper ? edge.targetGeoCode : edge.sourceGeoCode;
      if (partnerCode && partnerCode !== 'WORLD') {
        handleSelectGeo(partnerCode);
        return;
      }
    }
    if (topProduct) {
      const fullProd = allProducts.find((p) => p.code === topProduct.code) || null;
      if (fullProd) {
        handleSelectProduct(fullProd);
      }
    }
  };

  const lifecycleSummaryMap = useMemo(() => {
    const m = new Map();
    (lifecycleSummaries || []).forEach((s) => {
      if (s?.geoCode) m.set(s.geoCode.toUpperCase(), s);
    });
    return m;
  }, [lifecycleSummaries]);

  const rightSafeInset = drawerOpen ? 548 : 172;

  useEffect(() => {
    const layer = markerLayerRef.current;
    const map = mapInstanceRef.current;
    if (!layer || !map) return;

    const renderMarkers = () => {
      layer.clearLayers();
      const mapSize = map.getSize();
      if (!mapSize || mapSize.x <= 0 || mapSize.y <= 0) return;
      const safeRightX = Math.max(220, mapSize.x - rightSafeInset);
      const safeLeftX = leftDockOpen ? 324 : 20;
      const curZoom = map.getZoom();

      // Sắp xếp ưu tiên nút đang chọn + các nền kinh tế chủ chốt để không bị che khuất chữ ở zoom toàn cầu
      const ordered = [...visibleMarkers].sort((a, b) => {
        if (a.code === selectedGeoCode) return -1;
        if (b.code === selectedGeoCode) return 1;
        const pa = HUB_PRIORITY.has(a.code) ? 1 : 0;
        const pb = HUB_PRIORITY.has(b.code) ? 1 : 0;
        if (pa !== pb) return pb - pa;
        return (b.population || 0) - (a.population || 0);
      });

      const placedBoxes = [];

      ordered.forEach((node) => {
        const [safeLat, safeLng] = toFiniteLatLng(node?.lat, node?.lng);
        const pt = map.latLngToContainerPoint([safeLat, safeLng]);
        if (pt.x > safeRightX + 18 || pt.x < safeLeftX - 18 || pt.y < 86 || pt.y > mapSize.y - 86) {
          return;
        }
        const nearRightEdge = pt.x > safeRightX - 135;
        const isSelected = node.code === selectedGeoCode;

        const shortLabel = formatMapNodeLabel(node);
        const lifeSum = lifecycleSummaryMap.get((node.code || '').toUpperCase());
        const showBadgeAllowed = showCountryBadges && (isSelected || curZoom >= 3.2 || HUB_PRIORITY.has(node.code));
        const rawTag = showBadgeAllowed && lifeSum?.topRisingShort ? lifeSum.topRisingShort : '';
        const sectorTag = rawTag.length > 22 ? `${rawTag.slice(0, 21)}…` : rawTag;

        const estWWithBadge = sectorTag
          ? Math.min(230, Math.max(115, shortLabel.length * 7.0 + sectorTag.length * 6.0 + 38))
          : Math.max(58, shortLabel.length * 7.0 + 28);
        const estWPlain = Math.max(58, shortLabel.length * 7.0 + 28);

        const makeBox = (w) => ({
          x: nearRightEdge ? pt.x - w : pt.x - 10,
          y: pt.y - 12,
          w,
          h: 24
        });

        const boxWithBadge = makeBox(estWWithBadge);
        const boxPlain = makeBox(estWPlain);
        const MARKER_PAD = curZoom < 4.5 ? 12 : curZoom < 7.5 ? 5 : 2;

        const canPlaceWithBadge =
          Boolean(sectorTag) &&
          (isSelected || !placedBoxes.some((b) => rectsOverlap(b, boxWithBadge, MARKER_PAD)));

        const overlapsPlain =
          !isSelected &&
          curZoom < 7.5 &&
          placedBoxes.some((b) => rectsOverlap(b, boxPlain, MARKER_PAD));

        const matchingProd = allProducts.find((p) =>
          (p.primaryRegions || '')
            .split(',')
            .map((s) => s.trim().toUpperCase())
            .includes(node.code.toUpperCase())
        );
        const dotColor = sanitizeHexColor(
          isSelected ? '#f59e0b' : (matchingProd ? SECTOR_COLORS[matchingProd.sectorCode] || '#38bdf8' : '#38bdf8')
        );
        const safeCode = escapeHtml(node.code);
        const safeName = escapeHtml(shortLabel);
        const safeSectorTag = escapeHtml(sectorTag);
        const tooltipText = lifeSum
          ? `${safeName} · ${escapeHtml(lifeSum.topRisingShort)} (Chuyển đổi ${Number(lifeSum.conversionRatePct || 0).toFixed(0)}%)`
          : safeName;

        let icon;
        if (!canPlaceWithBadge && overlapsPlain) {
          icon = L.divIcon({
            className: '',
            html: `<div class="geo-marker-dot-only" data-geo="${safeCode}" title="${tooltipText}" style="background:${dotColor};box-shadow:0 0 8px ${dotColor}"></div>`,
            iconSize: [12, 12],
            iconAnchor: [6, 6]
          });
        } else {
          const showBadgeHere = canPlaceWithBadge;
          placedBoxes.push(showBadgeHere ? boxWithBadge : boxPlain);
          icon = L.divIcon({
            className: '',
            html: `<div class="geo-marker-wrap ${isSelected ? 'selected' : ''} ${nearRightEdge ? 'flip-left' : ''}" data-geo="${safeCode}" title="${tooltipText}">
                     <span class="geo-marker-dot" style="background:${dotColor};box-shadow:0 0 8px ${dotColor}"></span>
                     <span>${safeName}</span>
                     ${showBadgeHere ? `<span class="geo-sector-mini">· ${safeSectorTag}</span>` : ''}
                   </div>`,
            iconSize: null,
            iconAnchor: nearRightEdge ? [8, 12] : [14, 12]
          });
        }

        const marker = L.marker([safeLat, safeLng], { icon });
        if (!canPlaceWithBadge && overlapsPlain) {
          marker.bindTooltip(tooltipText, { direction: 'top', offset: [0, -6] });
        }
        marker.on('click', () => handleSelectGeo(node));
        marker.addTo(layer);
      });
    };

    renderMarkers();
    map.on('moveend zoomend resize', renderMarkers);
    return () => {
      map.off('moveend zoomend resize', renderMarkers);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visibleMarkers, selectedGeoCode, allProducts, rightSafeInset, leftDockOpen, lifecycleSummaryMap, showCountryBadges]);

  const selectedGeo = useMemo(
    () => allNodes.find((n) => n.code === selectedGeoCode) || { code: 'WORLD', name: 'Toàn cầu', population: 8_160_000_000, currencyCode: 'USD' },
    [allNodes, selectedGeoCode]
  );

  const handleRefreshRealtime = async () => {
    setBusyAction('realtime');
    try {
      const snap = await refreshRealtimeSnapshot();
      setRealtimeSnapshot(snap);
      showToast(
        snap?.throttled
          ? 'Dữ liệu Live vừa được cập nhật (cooldown 15s — dùng snapshot mới nhất).'
          : 'Đã cập nhật tỷ giá FX, Web3 Watch & Tin kinh tế Live!'
      );
    } catch (err) {
      showToast(`Lỗi làm mới Live: ${err.message}`);
    } finally {
      setBusyAction('');
    }
  };

  const handleSyncWorldBank = async () => {
    setBusyAction('sync');
    try {
      const log = await syncWorldBankScanner({ recomputeForecastAfterSync: true });
      const [logs, fcData, statusData] = await Promise.all([
        fetchScannerLogs(),
        fetchForecastSeries(selectedGeoCode, activeSector === 'ALL' ? 'SERVICES' : activeSector, scenario),
        fetchScannerStatus().catch(() => null)
      ]);
      setScannerLogs(logs);
      setForecast(fcData);
      if (statusData) setScannerStatus(statusData);
      showToast(`Quét tri thức hoàn tất: ${log.status}`);
    } catch (err) {
      showToast(`Lỗi quét World Bank: ${err.message}`);
    } finally {
      setBusyAction('');
    }
  };

  const handleRecomputeForecast = async () => {
    setBusyAction('recompute');
    try {
      const res = await recomputeForecast(selectedGeoCode, scenario);
      const fcData = await fetchForecastSeries(
        selectedGeoCode,
        activeSector === 'ALL' ? 'SERVICES' : activeSector,
        scenario
      );
      setForecast(fcData);
      showToast(`Đã tính lại & lưu ${res.updatedRecords} bản ghi dự báo (${scenario}).`);
    } catch (err) {
      showToast(`Lỗi tính dự báo: ${err.message}`);
    } finally {
      setBusyAction('');
    }
  };

  const handleAddFlowEdge = async (payload) => {
    setBusyAction('addFlow');
    try {
      await upsertFlowBatch([payload]);
      await reloadFlows();
      showToast(`Đã lưu luồng "${payload.directionLabel}" vào DB Server!`);
    } catch (err) {
      showToast(`Lỗi lưu luồng: ${err.message}`);
    } finally {
      setBusyAction('');
    }
  };

  const handleReloadKnowledgePacks = async () => {
    setBusyAction('reloadPacks');
    try {
      const log = await reloadKnowledgePacks();
      await reloadDossiers();
      const logs = await fetchScannerLogs();
      setScannerLogs(logs);
      showToast(log.message || 'Đã nạp gói tri thức JSON.');
    } catch (err) {
      showToast(`Lỗi nạp gói tri thức: ${err.message}`);
    } finally {
      setBusyAction('');
    }
  };

  const handleAnalyzeFullText = async (payload) => {
    setBusyAction('analyzeText');
    try {
      const res = await analyzeFullTextKnowledge(payload);
      await reloadDossiers();
      showToast(`Đã đọc hiểu toàn văn & lưu hồ sơ "${res.dossier.title}"!`);
    } catch (err) {
      showToast(`Lỗi phân tích toàn văn: ${err.message}`);
    } finally {
      setBusyAction('');
    }
  };

  const handleApplyCustomMap = (provider, key) => {
    setCustomProvider(provider);
    setCustomApiKey(key);
    writeStorage(STORAGE_CUSTOM_PROVIDER, provider);
    writeStorage(STORAGE_CUSTOM_KEY, key);
    setBasemapId('custom');
    showToast(`Đã chuyển bản đồ sang ${provider === 'openfreemap' ? 'OpenFreeMap (0 Key)' : provider}.`);
  };

  const handleYearChange = (nextYear) => {
    const numYear = Number(nextYear);
    setYear(numYear);
    if (numYear >= 2027) {
      setDrawerOpen(true);
    }
  };

  const handleSelectSector = (secCode) => {
    setActiveSector(secCode);
    if (secCode === 'SERVICES') {
      setActiveTab('services');
      setDrawerOpen(true);
    }
  };

  const handleOpenServiceShiftPanel = () => {
    setActiveTab('services');
    setDrawerOpen(true);
  };

  const handleOpenGeopoliticsPanel = () => {
    setActiveTab('geopolitics');
    setDrawerOpen(true);
  };

  const handleOpenMatrixModal = () => {
    setMatrixModalLifecycle(regionLifecycle);
    setMatrixModalOpen(true);
  };

  const handleInspectGeoInModal = async (code) => {
    modalLifecycleAbortRef.current?.abort();
    const controller = new AbortController();
    modalLifecycleAbortRef.current = controller;
    try {
      const data = await fetchRegionLifecycle(code, year, { signal: controller.signal });
      if (!controller.signal.aborted && data) {
        setMatrixModalLifecycle(data);
      }
    } catch (err) {
      if (!isAbortError(err)) {
        showToast(`Lỗi tải Sankey ${code}: ${err.message}`);
      }
    }
  };

  const pushAtlasUrl = (path, nextRoute) => {
    try {
      if (window.location.pathname + window.location.search !== path) {
        window.history.pushState({}, '', path);
      }
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
    setAtlasRoute(nextRoute);
  };

  const navigateHome = () => pushAtlasUrl('/', { mode: 'home' });

  const navigateToMap = () => {
    pushAtlasUrl('/map', { mode: 'map' });
    setTimeout(() => {
      try {
        mapInstanceRef.current?.invalidateSize();
      } catch (err) { console.warn('[VinaCore]', err?.message || err); }
    }, 60);
  };

  const navigateToCountry = (codeOrNode, tab = 'overview') => {
    const rawCode = typeof codeOrNode === 'string' ? codeOrNode : codeOrNode?.code;
    const resolved = (rawCode && rawCode.toUpperCase() !== 'WORLD' ? rawCode.toUpperCase() : 'VN');
    setActiveAdminTarget(null);
    setSelectedGeoCode(resolved);
    const qs = tab && tab !== 'overview' ? `?tab=${encodeURIComponent(tab)}` : '';
    pushAtlasUrl(`/country/${encodeURIComponent(resolved)}${qs}`, {
      mode: 'country',
      countryCode: resolved,
      tab: tab || 'overview'
    });
  };

  const navigateToWorkspace = (panel) => {
    const normalized = WORKSPACE_ROUTE_ALIASES[(panel || '').toLowerCase()] || 'yearly-shift';
    const nextPath = buildWorkspacePath(normalized);
    pushAtlasUrl(nextPath, { mode: 'workspace', panel: normalized });
  };

  const handleOpenFullPageFromHud = (tab) => {
    if (!tab || tab === 'lifecycle' || tab === 'country') {
      navigateToCountry(selectedGeoCode === 'WORLD' ? 'VN' : selectedGeoCode, 'overview');
      return;
    }
    navigateToWorkspace(tab);
  };

  useEffect(() => {
    const syncFromLocation = () => {
      const parsed = parseAtlasRoute();
      setAtlasRoute(parsed);
      if (parsed.mode === 'country' && parsed.countryCode) {
        setSelectedGeoCode(parsed.countryCode);
      } else if (parsed.mode === 'map') {
        setTimeout(() => {
          try {
            mapInstanceRef.current?.invalidateSize();
          } catch (err) { console.warn('[VinaCore]', err?.message || err); }
        }, 60);
      }
    };
    window.addEventListener('popstate', syncFromLocation);
    window.addEventListener('hashchange', syncFromLocation);
    return () => {
      window.removeEventListener('popstate', syncFromLocation);
      window.removeEventListener('hashchange', syncFromLocation);
    };
  }, []);

  const runNavItem = (item) => {
    setMobileMenuOpen(false);
    if (item.action === 'overview') {
      navigateHome();
      return;
    }
    if (item.action === 'map-home') {
      navigateToMap();
      return;
    }
    if (item.action === 'country-deepdive') {
      navigateToCountry(selectedGeoCode === 'WORLD' ? 'VN' : selectedGeoCode, 'overview');
      return;
    }
    if (item.workspace) {
      navigateToWorkspace(item.workspace);
      return;
    }
    if (item.tab) {
      setActiveTab(item.tab);
      setDrawerOpen(true);
      setLeftDockOpen(false);
      return;
    }
    if (item.action === 'dock') {
      navigateToMap();
      setDrawerOpen(false);
      setLeftDockOpen(true);
    } else if (item.action === 'api') {
      setApiModalOpen(true);
    } else if (item.action === 'matrix') {
      handleOpenMatrixModal();
    } else if (item.action === 'privacy') {
      setPrivacyModalOpen(true);
    }
  };

  const hasPageExport = Boolean(exportConfig?.onExportExcel || exportConfig?.onExportPdf);

  const windyRailRightPx = drawerOpen ? 394 : 14;
  const fxList = realtimeSnapshot?.fxRates || [];
  const fxEur = fxList.find((x) => x.currency === 'EUR')?.ratePerUsd;
  const fxJpy = fxList.find((x) => x.currency === 'JPY')?.ratePerUsd;
  const fxCny = fxList.find((x) => x.currency === 'CNY')?.ratePerUsd;
  const cryptoBtc = (realtimeSnapshot?.cryptoWatch || []).find((x) => x.symbol === 'BTC');
  const cryptoEth = (realtimeSnapshot?.cryptoWatch || []).find((x) => x.symbol === 'ETH');
  const liveNewsList = realtimeSnapshot?.news || [];
  const activeHeadline = liveNewsList.length > 0 ? liveNewsList[tickerNewsIndex % liveNewsList.length] : null;
  const countryCount = healthStats?.countries || allNodes.filter((n) => n.level === 1).length;
  const filteredBreadcrumb = breadcrumb.filter((n) => n.code !== 'WORLD').slice(-2);

  const isMapMode = atlasRoute.mode === 'map';

  return (
    <div className="vsky-shell mf-vsky-shell">
      <VinaSkyTopbar
        brandName="MacroFlow Atlas"
        brandMark="MF"
        showAppSwitcher={true}
        onBrandClick={navigateHome}
        groups={SKY_NAV_GROUPS}
        activeKey={activeSkyKey}
        onNavigate={(it) => runNavItem(it)}
        rightSlot={
          <>
            <button
              type="button"
              data-testid="topbar-matrix-btn"
              className="mf-sky-btn primary"
              onClick={handleOpenMatrixModal}
              title="Mở Toàn cảnh Sankey & Ma trận Chu kỳ 46+ Quốc gia"
            >
              Ma trận 46 QG
            </button>
            <VinaNotifBell />
            <VinaLanguageSwitcher />
            {ssoSession?.authenticated ? (
              <>
                <span
                  className="mf-sky-pill"
                  title={`Đang đăng nhập MiniSSO (${ssoSession.email || ''})`}
                >
                  {ssoUserBadge}
                </span>
                <button
                  type="button"
                  data-testid="topbar-sso-logout-btn"
                  className="mf-sky-btn"
                  onClick={handleSsoLogout}
                >
                  Đăng xuất
                </button>
              </>
            ) : (
              <>
                <a
                  href={ssoLoginUrl}
                  data-testid="topbar-sso-login-btn"
                  className="mf-sky-btn primary"
                >
                  Đăng nhập MiniSSO
                </a>
                <a
                  href={ssoRegisterUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="mf-sky-btn"
                >
                  Đăng ký
                </a>
              </>
            )}
          </>
        }
      />

      <main className={`vsky-main is-flush ${isMapMode ? 'mf-map-stage' : 'mf-fullpage-stage'}`}>
        <div className={`atlas-shell ${resolvedBasemap.isDark ? 'theme-dark' : 'theme-light'} ${isMapMode ? 'mode-map' : 'mode-fullpage'}`}>
          <div
            ref={mapContainerRef}
            data-testid="windy-map-container"
            style={{ position: 'absolute', inset: 0, display: isMapMode ? 'block' : 'none' }}
          />

          {isMapMode && (
            <>
              <WindyFlowCanvas
                map={mapReady}
                flows={flows}
                year={year}
                onYearChange={handleYearChange}
                onOpenServiceShiftPanel={handleOpenServiceShiftPanel}
                onOpenGeopoliticsPanel={handleOpenGeopoliticsPanel}
                activeSector={activeSector}
                flowTypeFilter={flowTypeFilter}
                onFlowTypeChange={setFlowTypeFilter}
                selectedGeoCode={selectedGeoCode}
                selectedProduct={selectedProduct}
                allNodes={allNodes}
                visibleMarkers={visibleMarkers}
                lifecycleSummaryMap={lifecycleSummaryMap}
                isDarkBasemap={resolvedBasemap.isDark}
                leftSafePx={leftDockOpen ? 336 : 36}
                rightSafePx={rightSafeInset}
                leftDockOpen={leftDockOpen}
                showCountryBadges={showCountryBadges}
                onToggleCountryBadges={() => setShowCountryBadges((v) => !v)}
                onSelectFlowBadge={handleSelectFlowBadge}
                activeAdminTarget={activeAdminTarget}
              />

              {/* COMPACT MAP CONTEXT BAR (KPIs + Breadcrumb + Basemap Switcher) */}
              <div className="top-hud glass-panel" data-testid="executive-topbar">
                <div className="topbar-left">
                  <div className="brand-kpis">
                    <span className="kpi-pill" data-testid="kpi-countries-count">{countryCount} Quốc gia</span>
                    <span className="kpi-pill" data-testid="kpi-products-count">{allProducts.length} SP</span>
                    <span className="kpi-pill">{healthStats?.flowEdges || flows.length} Luồng</span>
                    <button
                      type="button"
                      data-testid="topbar-realtime-badge"
                      className={`realtime-pill ${signalRConnected ? 'live' : 'polling'}`}
                      title="Mở bảng Realtime Live Telemetry (SignalR 60s)"
                      onClick={() => {
                        setActiveTab('realtime');
                        setDrawerOpen(true);
                      }}
                    >
                      <span className="realtime-dot" />
                      <span>{signalRConnected ? 'REALTIME' : 'LIVE'}</span>
                    </button>
                    <button
                      type="button"
                      data-testid="topbar-realtime-refresh-btn"
                      className="kpi-pill"
                      style={{ cursor: 'pointer', color: '#38bdf8', borderColor: 'rgba(56,189,248,0.4)' }}
                      disabled={busyAction === 'realtime'}
                      onClick={handleRefreshRealtime}
                      title="Làm mới tỷ giá & tin kinh tế Live ngay"
                    >
                      {busyAction === 'realtime' ? '⟳...' : '⟳ Live'}
                    </button>
                  </div>

                  <nav className="breadcrumb-pill" data-testid="geo-breadcrumb">
                    <button
                      type="button"
                      data-testid="crumb-WORLD"
                      className={`crumb-btn ${selectedGeoCode === 'WORLD' ? 'active' : ''}`}
                      onClick={() => handleSelectGeo('WORLD')}
                    >
                      🌍 Toàn cầu
                    </button>
                    {filteredBreadcrumb.map((node) => (
                      <span key={node.code} style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                        <span style={{ color: '#64748b', fontSize: 11 }}>›</span>
                        <button
                          type="button"
                          data-testid={`crumb-${node.code}`}
                          className={`crumb-btn ${node.code === selectedGeoCode ? 'active' : ''}`}
                          onClick={() => handleSelectGeo(node)}
                        >
                          {node.name}
                        </button>
                      </span>
                    ))}
                    {childNodes.length > 0 && (
                      <select
                        data-testid="drilldown-child-select"
                        className="atlas-select"
                        style={{ width: 122, minWidth: 108, flexShrink: 0, padding: '3px 6px', fontSize: 11 }}
                        value=""
                        onChange={(e) => {
                          if (e.target.value) handleSelectGeo(e.target.value);
                        }}
                      >
                        <option value="">↳ Cấp con ({childNodes.length})</option>
                        {childNodes.map((ch) => (
                          <option key={ch.code} value={ch.code}>{ch.name}</option>
                        ))}
                      </select>
                    )}
                  </nav>
                </div>

                <div className="topbar-right">
                  <button
                    type="button"
                    data-testid="topbar-fullpage-btn"
                    className="pill-btn primary desktop-only-pill"
                    style={{ whiteSpace: 'nowrap', background: 'linear-gradient(135deg, #059669, #0284c7)' }}
                    onClick={() => navigateToCountry(selectedGeoCode === 'WORLD' ? 'VN' : selectedGeoCode, 'overview')}
                    title="Chuyển sang Không gian Phân tích Toàn trang"
                  >
                    🧭 Toàn trang ↗
                  </button>

                  <div className="basemap-switcher" data-testid="basemap-switcher">
                    {availableBasemaps.map((bm) => (
                      <button
                        key={bm.id}
                        type="button"
                        data-testid={`basemap-btn-${bm.id}`}
                        className={`basemap-btn ${effectiveBasemapId === bm.id ? 'active' : ''}`}
                        title={bm.label}
                        onClick={() => setBasemapId(bm.id)}
                      >
                        {bm.shortLabel}
                      </button>
                    ))}
                    <button
                      type="button"
                      data-testid="basemap-btn-custom"
                      className={`basemap-btn ${effectiveBasemapId === 'custom' ? 'active' : ''}`}
                      onClick={() => setApiModalOpen(true)}
                    >
                      🔑 API Free
                    </button>
                  </div>
                </div>
              </div>

              {hasPageExport && (
                <div className="page-export-bar glass-panel" data-testid="page-export-bar">
                  {exportConfig?.onExportExcel && (
                    <button
                      type="button"
                      data-testid="page-export-xlsx-btn"
                      className="pill-btn"
                      disabled={!!exportingType}
                      onClick={() => handleExportReport('xlsx')}
                      title={`Xuất Excel (.xlsx) · ${exportConfig?.title || 'MacroFlow Atlas'}`}
                    >
                      {exportingType === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
                    </button>
                  )}
                  {exportConfig?.onExportPdf && (
                    <button
                      type="button"
                      data-testid="page-export-pdf-btn"
                      className="pill-btn"
                      disabled={!!exportingType}
                      onClick={() => handleExportReport('pdf')}
                      title={`In / Tải PDF · ${exportConfig?.title || 'MacroFlow Atlas'}`}
                    >
                      {exportingType === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}
                    </button>
                  )}
                </div>
              )}

              {/* LIVE REALTIME WORLD ECONOMY TICKER STRIP (26px) */}
      <div
        className="live-ticker-bar glass-panel"
        data-testid="live-realtime-ticker"
        onClick={() => {
          setActiveTab('realtime');
          setDrawerOpen(true);
        }}
        title="Nhấn để mở tab Realtime Live (FX, Web3 Global Watch & Tin Kinh tế Thế giới)"
      >
        <div className="ticker-metrics">
          <span className="ticker-badge">● LIVE FX</span>
          <span>USD/EUR <strong>{fxEur ? fxEur.toFixed(3) : 'chưa có'}</strong></span>
          <span>USD/JPY <strong>{fxJpy ? fxJpy.toFixed(1) : 'chưa có'}</strong></span>
          <span>USD/CNY <strong>{fxCny ? fxCny.toFixed(3) : 'chưa có'}</strong></span>
          <span style={{ color: '#475569' }}>|</span>
          <span>BTC <strong>{cryptoBtc ? `$${Number(cryptoBtc.priceUsd).toLocaleString('en-US', { maximumFractionDigits: 0 })}` : 'chưa có'}</strong></span>
          <span>ETH <strong>{cryptoEth ? `$${Number(cryptoEth.priceUsd).toLocaleString('en-US', { maximumFractionDigits: 0 })}` : 'chưa có'}</strong></span>
        </div>
        <div className="ticker-headline">
          <span style={{ color: '#38bdf8', fontWeight: 700, marginRight: 6 }}>
            {activeHeadline?.source || 'World Feed'}:
          </span>
          <span>{activeHeadline?.title || 'Đang kết nối dữ liệu kinh tế thế giới trực tiếp...'}</span>
        </div>
      </div>

      {/* LEFT DOCKED PRODUCT & VALUE CHAIN STREAM (310px) */}
      <ProductDock
        isOpen={leftDockOpen}
        onToggleOpen={() => setLeftDockOpen((v) => !v)}
        productsCatalog={productsCatalog}
        selectedProduct={selectedProduct}
        onSelectProduct={handleSelectProduct}
        productFilters={productFilters}
        onProductFiltersChange={setProductFilters}
        sectors={sectors}
        subIndustries={subIndustries}
        activeSector={activeSector}
        activeSubIndustry={activeSubIndustry}
        onSelectSector={handleSelectSector}
        onSelectSubIndustry={setActiveSubIndustry}
        flowCount={flows.length}
        onProductsChanged={reloadProducts}
      />

      {/* ICONIC WINDY FLOATING SECTOR LAYER SWITCHER (ALWAYS VISIBLE ON MAP!) */}
      <SectorRail
        sectors={sectors}
        subIndustries={subIndustries}
        activeSector={activeSector}
        activeSubIndustry={activeSubIndustry}
        onSelectSector={handleSelectSector}
        onSelectSubIndustry={setActiveSubIndustry}
        sectorBreakdown={productsCatalog?.sectorBreakdown || []}
        rightOffsetPx={windyRailRightPx}
      />

      {/* RIGHT DOCKED MACRO INTELLIGENCE PANEL (380px) */}
      <IntelligenceDrawer
        isOpen={drawerOpen}
        onToggleOpen={() => setDrawerOpen((v) => !v)}
        activeTab={activeTab}
        onTabChange={setActiveTab}
        selectedGeo={selectedGeo}
        year={year}
        onYearChange={handleYearChange}
        activeSector={activeSector}
        onSelectSector={handleSelectSector}
        activeSubIndustry={activeSubIndustry}
        scenario={scenario}
        analysis={analysis}
        forecast={forecast}
        investmentAdvice={investmentAdvice}
        transitions={transitions}
        transitionFilters={transitionFilters}
        onTransitionFiltersChange={setTransitionFilters}
        dossierResponse={dossierResponse}
        knowledgeFilters={knowledgeFilters}
        onKnowledgeFiltersChange={setKnowledgeFilters}
        events={events}
        flows={flows}
        allNodes={allNodes}
        sectors={sectors}
        subIndustries={subIndustries}
        allProducts={allProducts}
        selectedProduct={selectedProduct}
        onSelectProduct={handleSelectProduct}
        regionDetail={regionDetail}
        regionIndustries={regionIndustries}
        regionLifecycle={regionLifecycle}
        onOpenMatrixModal={handleOpenMatrixModal}
        realtimeSnapshot={realtimeSnapshot}
        signalRConnected={signalRConnected}
        onRefreshRealtime={handleRefreshRealtime}
        onSelectGeo={handleSelectGeo}
        scannerLogs={scannerLogs}
        scannerStatus={scannerStatus}
        busyAction={busyAction}
        onSyncWorldBank={handleSyncWorldBank}
        onRecomputeForecast={handleRecomputeForecast}
        onAddFlowEdge={handleAddFlowEdge}
        onReloadKnowledgePacks={handleReloadKnowledgePacks}
        onAnalyzeFullText={handleAnalyzeFullText}
        adminSummary={adminSummary}
        activeAdminTarget={activeAdminTarget}
        yearlyShiftData={yearlyShiftData}
        yearlyShiftLoading={yearlyShiftLoading}
        yearlyShiftError={yearlyShiftError}
        onScenarioChange={setScenario}
        onFocusAdminTarget={handleFocusAdminTarget}
        onClearAdminTarget={() => setActiveAdminTarget(null)}
        onOpenYearlyShiftForTarget={handleOpenYearlyShiftForTarget}
        onCorridorsChanged={reloadFlows}
        onOpenProductDock={() => setLeftDockOpen(true)}
        onExportReport={handleExportReport}
        onOpenFullPage={handleOpenFullPageFromHud}
        onOpenCountryDeepDive={(code) => navigateToCountry(code, 'overview')}
      />

      {/* BOTTOM TIMELINE + LIVE YEAR PRODUCT STRIP */}
      <TimelineScrubber
        year={year}
        onYearChange={handleYearChange}
        isPlaying={isPlaying}
        onTogglePlay={() => setIsPlaying((p) => !p)}
        scenario={scenario}
        onScenarioChange={setScenario}
        allProducts={allProducts}
        onSelectProduct={handleSelectProduct}
      />
        </>
      )}

      {atlasRoute.mode === 'home' && (
        <OverviewPage onOpenMap={navigateToMap} onOpenWorkspace={navigateToWorkspace} onOpenCountry={(code) => navigateToCountry(code)} />
      )}

      {atlasRoute.mode === 'country' && (
        <CountryDeepDivePage
          selectedGeo={selectedGeo}
          allNodes={allNodes}
          year={year}
          onYearChange={handleYearChange}
          scenario={scenario}
          onScenarioChange={setScenario}
          activeSector={activeSector}
          onSelectSector={handleSelectSector}
          sectors={sectors}
          subIndustries={subIndustries}
          allProducts={allProducts}
          regionDetail={regionDetail}
          regionIndustries={regionIndustries}
          regionLifecycle={regionLifecycle}
          analysis={analysis}
          forecast={forecast}
          adminSummary={adminSummary}
          activeAdminTarget={activeAdminTarget}
          yearlyShiftData={yearlyShiftData}
          yearlyShiftLoading={yearlyShiftLoading}
          yearlyShiftError={yearlyShiftError}
          initialTab={atlasRoute.tab || 'overview'}
          onTabChange={(nextTab) => {
            const code = selectedGeo?.code === 'WORLD' ? 'VN' : (selectedGeo?.code || 'VN');
            const qs = nextTab && nextTab !== 'overview' ? `?tab=${encodeURIComponent(nextTab)}` : '';
            pushAtlasUrl(`/country/${encodeURIComponent(code)}${qs}`, {
              mode: 'country',
              countryCode: code,
              tab: nextTab
            });
          }}
          onSelectGeo={(codeOrNode) => navigateToCountry(codeOrNode, atlasRoute.tab || 'overview')}
          onBackToMap={navigateToMap}
          onNavigateWorkspace={navigateToWorkspace}
          onSelectProduct={(prod) => {
            setSelectedProduct(prod);
            navigateToWorkspace('products');
          }}
          onOpenMatrixModal={handleOpenMatrixModal}
          onFocusAdminTarget={(target, opts) => {
            handleFocusAdminTarget(target, opts);
          }}
          onClearAdminTarget={() => setActiveAdminTarget(null)}
          onOpenYearlyShiftForTarget={(target) => {
            handleFocusAdminTarget(target, { switchToYearly: false });
          }}
          onCorridorsChanged={reloadFlows}
          onRecomputeForecast={handleRecomputeForecast}
          busyAction={busyAction}
          onExportReport={handleExportReport}
          exportingType={exportingType}
          hasPageExport={hasPageExport}
        />
      )}

      {atlasRoute.mode === 'workspace' && (
        <AnalyticsWorkspacePage
          activePanel={atlasRoute.panel}
          onSelectPanel={navigateToWorkspace}
          selectedGeo={selectedGeo}
          allNodes={allNodes}
          year={year}
          onYearChange={handleYearChange}
          scenario={scenario}
          onScenarioChange={setScenario}
          activeSector={activeSector}
          onSelectSector={handleSelectSector}
          sectors={sectors}
          subIndustries={subIndustries}
          allProducts={allProducts}
          selectedProduct={selectedProduct}
          onSelectProduct={setSelectedProduct}
          analysis={analysis}
          forecast={forecast}
          investmentAdvice={investmentAdvice}
          transitions={transitions}
          dossierResponse={dossierResponse}
          knowledgeFilters={knowledgeFilters}
          onKnowledgeFiltersChange={setKnowledgeFilters}
          realtimeSnapshot={realtimeSnapshot}
          signalRConnected={signalRConnected}
          onRefreshRealtime={handleRefreshRealtime}
          scannerLogs={scannerLogs}
          scannerStatus={scannerStatus}
          adminSummary={adminSummary}
          activeAdminTarget={activeAdminTarget}
          yearlyShiftData={yearlyShiftData}
          yearlyShiftLoading={yearlyShiftLoading}
          yearlyShiftError={yearlyShiftError}
          onSelectGeo={(codeOrNode) => {
            const code = typeof codeOrNode === 'string' ? codeOrNode : codeOrNode?.code;
            if (code) setSelectedGeoCode(code.toUpperCase());
          }}
          onOpenCountryDeepDive={(code) => navigateToCountry(code, 'overview')}
          onBackToMap={navigateToMap}
          onOpenMatrixModal={handleOpenMatrixModal}
          onFocusAdminTarget={(target, opts) => handleFocusAdminTarget(target, opts)}
          onClearAdminTarget={() => setActiveAdminTarget(null)}
          onOpenYearlyShiftForTarget={(target) => {
            handleFocusAdminTarget(target, { switchToYearly: false });
            navigateToWorkspace('yearly-shift');
          }}
          onCorridorsChanged={reloadFlows}
          onSyncWorldBank={handleSyncWorldBank}
          onRecomputeForecast={handleRecomputeForecast}
          onReloadKnowledgePacks={handleReloadKnowledgePacks}
          busyAction={busyAction}
          onExportReport={handleExportReport}
          exportingType={exportingType}
          hasPageExport={hasPageExport}
        />
      )}

      <ApiMapModal
        isOpen={apiModalOpen}
        onClose={() => setApiModalOpen(false)}
        customProvider={customProvider}
        customApiKey={customApiKey}
        onApplyCustomMap={handleApplyCustomMap}
      />

      <LifecycleMatrixModal
        isOpen={matrixModalOpen}
        onClose={() => setMatrixModalOpen(false)}
        summaries={lifecycleSummaries}
        activeLifecycle={matrixModalLifecycle || regionLifecycle}
        selectedGeoCode={selectedGeoCode}
        year={year}
        onInspectGeoInModal={handleInspectGeoInModal}
        onFlyToGeo={(code) => handleSelectGeo(code)}
      />

      <PrivacyConsentModal
        isOpen={privacyModalOpen}
        onClose={() => setPrivacyModalOpen(false)}
        notify={showToast}
        session={ssoSession}
        ssoLoginUrl={ssoLoginUrl}
      />

      <VinaCopilotDrawer
        botName="MacroCopilot"
        roleLabel="Nhà phân tích vĩ mô · Quản lý danh mục"
        ssoLoginUrl={ssoLoginUrl}
        suggestedPrompts={[
          'Xem đường cong lợi suất và lãi suất NHTW 10 nền kinh tế (Fed, SBV, ECB, BOJ)',
          'Liệt kê tín hiệu dòng vốn vĩ mô, tỷ giá FX và tin tức Live mới nhất',
          'Mô phỏng cú sốc vĩ mô VN khi USD/VND +5%, cước biển +30%, thuế quan +15%',
          'Thêm cảnh báo Watchlist tỷ giá CNY/VND vượt 3600 VND'
        ]}
        welcomeMessage="Xin chào! Tôi là MacroCopilot — trợ lý AI Vĩ mô & Dòng vốn Toàn cầu. Tôi có thể tra cứu đường cong lợi suất 10 nền kinh tế, liệt kê tín hiệu dòng vốn & FX Live, chạy mô phỏng cú sốc vĩ mô hoặc thêm cảnh báo Watchlist mới (qua Thẻ Xác Nhận)."
        onActionConfirmed={() => reloadFlows()}
      />

      {toastMsg && (
        <div
          data-testid="atlas-toast"
          className="glass-panel"
          style={{
            position: 'fixed',
            top: 66,
            left: '50%',
            transform: 'translateX(-50%)',
            zIndex: 1300,
            padding: '7px 16px',
            borderRadius: 999,
            borderColor: '#38bdf8',
            color: '#e0f2fe',
            fontSize: 12,
            fontWeight: 600
          }}
        >
          {toastMsg}
        </div>
      )}
        </div>
      </main>
    </div>
  );
}

function PublicSnapshotViewer({ token }) {
  const [snapshot, setSnapshot] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError('');
    fetchBiSnapshotByToken(token)
      .then((res) => {
        if (!cancelled) setSnapshot(res);
      })
      .catch((err) => {
        if (!cancelled) setError(err?.message || 'Liên kết Snapshot không hợp lệ hoặc đã hết hạn.');
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [token]);

  return (
    <div
      data-testid="public-snapshot-viewer"
      style={{
        minHeight: '100dvh',
        background: '#060b14',
        color: '#f8fafc',
        padding: '24px 16px',
        display: 'flex',
        justifyContent: 'center'
      }}
    >
      <div style={{ width: 'min(780px, 100%)', display: 'flex', flexDirection: 'column', gap: 14 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
          <div>
            <div style={{ fontSize: 11, fontWeight: 700, color: '#38bdf8' }}>MACROFLOW ATLAS · SHARED BI SNAPSHOT</div>
            <h1 style={{ margin: '4px 0 0', fontSize: 20 }}>{snapshot?.title || 'Báo cáo Vĩ mô Chia sẻ Bảo mật'}</h1>
          </div>
          <a href="/" className="pill-btn primary" style={{ textDecoration: 'none' }}>
            Mở Hệ thống Chính ↗
          </a>
        </div>

        {loading && <div className="card-box">Đang xác thực chữ ký HMAC-SHA256 và tải dữ liệu Snapshot...</div>}
        {error && (
          <div className="card-box" style={{ borderColor: 'rgba(244,63,94,0.55)', color: '#fda4af' }}>
            {error}
          </div>
        )}
        {snapshot && !loading && (
          <div className="card-box" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, fontSize: 12, color: '#94a3b8' }}>
              <span>Màn hình: <strong style={{ color: '#e2e8f0' }}>{snapshot.screenKey}</strong></span>
              <span>•</span>
              <span>Tạo bởi: <strong style={{ color: '#e2e8f0' }}>{snapshot.createdBy}</strong></span>
              <span>•</span>
              <span>Hết hạn: <strong style={{ color: '#fbbf24' }}>{new Date(snapshot.expiresAtUtc).toLocaleString('vi-VN')}</strong></span>
              <span>•</span>
              <span>Lượt xem: <strong style={{ color: '#4ade80' }}>{snapshot.accessCount}</strong></span>
            </div>
            <div>
              <div style={{ fontSize: 11.5, fontWeight: 700, color: '#38bdf8', marginBottom: 4 }}>Bộ lọc áp dụng</div>
              <pre style={{ margin: 0, padding: 10, borderRadius: 8, background: 'rgba(15,23,42,0.8)', color: '#cbd5e1', fontSize: 12, overflowX: 'auto' }}>
                {snapshot.filtersJson}
              </pre>
            </div>
            <div>
              <div style={{ fontSize: 11.5, fontWeight: 700, color: '#4ade80', marginBottom: 4 }}>Dữ liệu Snapshot</div>
              <pre style={{ margin: 0, padding: 10, borderRadius: 8, background: 'rgba(15,23,42,0.8)', color: '#e2e8f0', fontSize: 12, overflowX: 'auto' }}>
                {snapshot.payloadJson}
              </pre>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

export default function App() {
  const snapshotToken = useMemo(() => {
    if (typeof window === 'undefined') return '';
    try {
      return new URLSearchParams(window.location.search).get('snapshot') || '';
    } catch (err) {
      console.warn('[SnapshotToken]', err?.message || err);
      return '';
    }
  }, []);

  return (
    <VinaPageExportProvider>
      <VinaRowDetailHost />
      {snapshotToken ? (
        <PublicSnapshotViewer token={snapshotToken} />
      ) : (
        <SsoGate>
          {(session, setSession) => (
            <MacroFlowAtlasContent ssoSession={session} setSsoSession={setSession} />
          )}
        </SsoGate>
      )}
    </VinaPageExportProvider>
  );
}
