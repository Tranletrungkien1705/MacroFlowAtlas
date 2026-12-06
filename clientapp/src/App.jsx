import { useEffect, useMemo, useRef, useState } from 'react';
import L from 'leaflet';
import {
  analyzeFullTextKnowledge,
  fetchBreadcrumb,
  fetchFlows,
  fetchForecastSeries,
  fetchGeoNodes,
  fetchHealth,
  fetchInvestmentAdvice,
  fetchKnowledgeDossiers,
  fetchMacroEvents,
  fetchProducts,
  fetchRegionDetail,
  fetchScannerLogs,
  fetchScannerStatus,
  fetchSectors,
  fetchServiceAnalysis,
  fetchSubIndustries,
  fetchTransitions,
  recomputeForecast,
  reloadKnowledgePacks,
  syncWorldBankScanner,
  upsertFlowBatch
} from './api';
import {
  FREE_BASEMAPS,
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
import ApiMapModal from './components/ApiMapModal';

function resolveLevelFromZoom(zoom) {
  if (zoom >= 12) return 4;
  if (zoom >= 9) return 3;
  if (zoom >= 6) return 2;
  return 1;
}

function resolveTargetZoom(level) {
  switch (level) {
    case 0:
      return 3;
    case 1:
      return 5;
    case 2:
      return 9;
    case 3:
      return 12;
    case 4:
      return 14;
    default:
      return 5;
  }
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
  } catch {
    // Bỏ qua nếu trình duyệt chặn storage
  }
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

/**
 * Thành phần gốc MacroFlow Atlas v2:
 * - Bản đồ Vệ tinh Trái Đất mặc định + Bộ chuyển đổi đa lớp bản đồ miễn phí + API Key Free
 * - Tầng Heatmap Nhiệt Kinh tế + 720 hạt dòng chảy Windy.com + 8 nhãn hành lang chống chồng lấn
 * - Thanh lớp Ngành Windy nổi (8 Ngành + 28 Ngành con) luôn hiển thị trên bản đồ
 * - Dock Trái (64+ Sản phẩm & Chuỗi giá trị) + Dock Phải (9 tab thương mại: Sản phẩm, Khu vực, So sánh, Screener CSV...)
 */
export default function App() {
  const mapContainerRef = useRef(null);
  const mapInstanceRef = useRef(null);
  const tileGroupRef = useRef(null);
  const markerLayerRef = useRef(null);
  const toastTimerRef = useRef(null);

  const [mapReady, setMapReady] = useState(null);
  const [zoomLevel, setZoomLevel] = useState(5);

  // Basemap state (Mặc định: 'satellite' - Vệ tinh Trái Đất Esri World Imagery + Labels)
  const [basemapId, setBasemapId] = useState(() => readStorage(STORAGE_BASEMAP_ID, 'satellite'));
  const [customProvider, setCustomProvider] = useState(() => readStorage(STORAGE_CUSTOM_PROVIDER, 'openfreemap'));
  const [customApiKey, setCustomApiKey] = useState(() => readStorage(STORAGE_CUSTOM_KEY, ''));
  const [apiModalOpen, setApiModalOpen] = useState(false);

  const [allNodes, setAllNodes] = useState([]);
  const [sectors, setSectors] = useState([]);
  const [subIndustries, setSubIndustries] = useState([]);
  const [selectedGeoCode, setSelectedGeoCode] = useState('VN');
  const [breadcrumb, setBreadcrumb] = useState([]);
  const [childNodes, setChildNodes] = useState([]);
  const [regionDetail, setRegionDetail] = useState(null);

  const [year, setYear] = useState(2026);
  const [activeSector, setActiveSector] = useState('ALL');
  const [activeSubIndustry, setActiveSubIndustry] = useState('ALL');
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

  const [leftDockOpen, setLeftDockOpen] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth >= 1180 : true
  );
  const [drawerOpen, setDrawerOpen] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth >= 1280 : true
  );
  const [activeTab, setActiveTab] = useState('products');
  const [busyAction, setBusyAction] = useState('');
  const [toastMsg, setToastMsg] = useState('');

  const showToast = (msg) => {
    setToastMsg(msg);
    if (toastTimerRef.current) clearTimeout(toastTimerRef.current);
    toastTimerRef.current = setTimeout(() => setToastMsg(''), 3500);
  };

  // 1. Khởi tạo bản đồ Leaflet tại [16.5, 106.5], zoom 4 (thấy toàn cảnh Đông Á / ĐNA / Ấn Độ Dương)
  useEffect(() => {
    if (!mapContainerRef.current || mapInstanceRef.current) return;

    const map = L.map(mapContainerRef.current, {
      center: [16.5, 106.5],
      zoom: 4,
      minZoom: 2,
      maxZoom: 17,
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
        const c = map.getCenter();
        mapContainerRef.current.setAttribute('data-center', `${c.lat.toFixed(4)},${c.lng.toFixed(4)}`);
        mapContainerRef.current.setAttribute('data-zoom', String(map.getZoom()));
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
      if (window.__macroflowMap === map) {
        delete window.__macroflowMap;
      }
      map.remove();
      mapInstanceRef.current = null;
      setMapReady(null);
    };
  }, []);

  // 1b. Cập nhật lớp bản đồ nền (Satellite / Dark / Topo / Light / Custom API)
  const resolvedBasemap = useMemo(
    () => resolveBasemapLayers(basemapId, customProvider, customApiKey),
    [basemapId, customProvider, customApiKey]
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
    writeStorage(STORAGE_BASEMAP_ID, basemapId);
  }, [basemapId, resolvedBasemap]);

  // 2. Tải dữ liệu khởi tạo (GeoNodes, Sectors, SubIndustries, Products, Health, Scanner)
  // Nếu Neon PostgreSQL đang seed nền (dữ liệu rỗng hoặc health=initializing), tự thử lại 1 lần sau 2.5s
  useEffect(() => {
    let cancelled = false;
    let retryTimer = null;

    const loadInitial = (allowRetry) => {
      Promise.all([
        fetchGeoNodes(),
        fetchSectors(),
        fetchSubIndustries(),
        fetchProducts(),
        fetchScannerLogs(),
        fetchScannerStatus().catch(() => null),
        fetchHealth().catch(() => null)
      ])
        .then(([nodesData, sectorsData, subsData, prodData, logsData, statusData, healthData]) => {
          if (cancelled) return;
          setAllNodes(nodesData);
          setSectors(sectorsData);
          setSubIndustries(subsData);
          setAllProducts(prodData?.items || []);
          setProductsCatalog(prodData);
          setScannerLogs(logsData);
          if (statusData) setScannerStatus(statusData);
          if (healthData) setHealthStats(healthData);

          const stillSeeding =
            !nodesData?.length ||
            !(prodData?.items?.length) ||
            healthData?.status === 'initializing';

          if (allowRetry && stillSeeding) {
            retryTimer = setTimeout(() => {
              if (!cancelled) loadInitial(false);
            }, 2500);
          }
        })
        .catch((err) => {
          if (cancelled) return;
          if (allowRetry) {
            retryTimer = setTimeout(() => {
              if (!cancelled) loadInitial(false);
            }, 2500);
          } else {
            showToast(`Lỗi khởi tạo dữ liệu: ${err.message}`);
          }
        });
    };

    loadInitial(true);

    return () => {
      cancelled = true;
      if (retryTimer) clearTimeout(retryTimer);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // 2b. Lọc danh mục sản phẩm theo ngành, từ khóa và khuyến nghị
  useEffect(() => {
    fetchProducts({
      sectorCode: activeSector,
      q: productFilters.q,
      verdict: productFilters.verdict
    })
      .then((res) => setProductsCatalog(res))
      .catch((err) => showToast(`Lỗi lọc sản phẩm: ${err.message}`));
  }, [activeSector, productFilters]);

  // 3. Tải breadcrumb, nút con & chi tiết sản phẩm vùng đang chọn
  useEffect(() => {
    Promise.all([
      fetchBreadcrumb(selectedGeoCode).catch(() => []),
      fetchGeoNodes({ parentCode: selectedGeoCode }).catch(() => []),
      fetchRegionDetail(selectedGeoCode, year).catch(() => null)
    ]).then(([crumb, children, detail]) => {
      setBreadcrumb(crumb);
      setChildNodes(children);
      setRegionDetail(detail);
    });
  }, [selectedGeoCode, year]);

  // 4. Tải luồng dòng chảy từ DB server (kèm featuredProducts)
  const displayLevel = resolveLevelFromZoom(zoomLevel);

  const reloadFlows = async () => {
    try {
      const parentHint =
        displayLevel >= 3 && selectedGeoCode.startsWith('VN') ? selectedGeoCode : null;
      const data = await fetchFlows({
        year,
        sector: activeSector,
        level: displayLevel,
        parentCode: parentHint,
        subIndustry: activeSubIndustry
      });
      setFlows(data);
    } catch (err) {
      showToast(`Lỗi tải luồng: ${err.message}`);
    }
  };

  useEffect(() => {
    reloadFlows();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [year, activeSector, activeSubIndustry, displayLevel, selectedGeoCode]);

  // 5. Tải phân tích Dịch vụ, Dự báo 10 năm, Cố vấn Đầu tư & Sự kiện lịch sử
  useEffect(() => {
    const forecastSector = activeSector === 'ALL' ? 'SERVICES' : activeSector;
    Promise.all([
      fetchServiceAnalysis(selectedGeoCode, year),
      fetchForecastSeries(selectedGeoCode, forecastSector, scenario),
      fetchInvestmentAdvice(selectedGeoCode, year, scenario),
      fetchMacroEvents({ year, geoCode: selectedGeoCode })
    ])
      .then(([svcData, fcData, advData, evData]) => {
        setAnalysis(svcData);
        setForecast(fcData);
        setInvestmentAdvice(advData);
        setEvents(evData);
      })
      .catch((err) => showToast(`Lỗi phân tích: ${err.message}`));
  }, [selectedGeoCode, year, activeSector, scenario]);

  // 6. Tải chuyển đổi ngành
  useEffect(() => {
    fetchTransitions(transitionFilters)
      .then(setTransitions)
      .catch((err) => showToast(`Lỗi tải chuyển đổi ngành: ${err.message}`));
  }, [transitionFilters]);

  // 7. Tải kho hồ sơ tri thức
  const reloadDossiers = async () => {
    try {
      const data = await fetchKnowledgeDossiers({
        pillar: knowledgeFilters.pillar,
        geoCode: 'ALL',
        q: knowledgeFilters.query
      });
      setDossierResponse(data);
    } catch (err) {
      showToast(`Lỗi tải kho tri thức: ${err.message}`);
    }
  };

  useEffect(() => {
    reloadDossiers();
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

  // 9. Vẽ marker địa bàn động theo cấp zoom (gắn chấm màu ngành + thẻ sản phẩm nổi bật)
  const visibleMarkers = useMemo(() => {
    if (allNodes.length === 0) return [];
    const byLevel = allNodes.filter((n) => n.level === displayLevel);
    const selected = allNodes.find((n) => n.code === selectedGeoCode);
    if (selected && !byLevel.some((n) => n.code === selected.code)) {
      return [selected, ...byLevel];
    }
    return byLevel;
  }, [allNodes, displayLevel, selectedGeoCode]);

  const handleSelectGeo = (nodeOrCode) => {
    const node =
      typeof nodeOrCode === 'string'
        ? allNodes.find((n) => n.code.toUpperCase() === nodeOrCode.toUpperCase())
        : nodeOrCode;
    if (!node) return;

    setSelectedGeoCode(node.code);
    if (mapInstanceRef.current) {
      const targetZoom = resolveTargetZoom(node.level);
      mapInstanceRef.current.flyTo([node.lat, node.lng], targetZoom, {
        duration: 0.85
      });
    }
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
        mapInstanceRef.current.flyTo([matchNode.lat, matchNode.lng], Math.max(4, resolveTargetZoom(matchNode.level)), {
          duration: 0.8
        });
      }
    }
  };

  const handleSelectFlowBadge = (edge, topProduct) => {
    if (topProduct) {
      const fullProd = allProducts.find((p) => p.code === topProduct.code) || null;
      if (fullProd) {
        handleSelectProduct(fullProd);
        return;
      }
    }
    if (edge?.targetGeoCode) {
      handleSelectGeo(edge.targetGeoCode);
      setActiveTab('services');
      setDrawerOpen(true);
    }
  };

  const rightSafeInset = drawerOpen ? 548 : 172;

  useEffect(() => {
    const layer = markerLayerRef.current;
    const map = mapInstanceRef.current;
    if (!layer || !map) return;

    const renderMarkers = () => {
      layer.clearLayers();
      const mapSize = map.getSize();
      const safeRightX = Math.max(220, mapSize.x - rightSafeInset);

      visibleMarkers.forEach((node) => {
        const pt = map.latLngToContainerPoint([node.lat, node.lng]);
        // Bỏ qua marker nằm sâu trong vùng SectorRail / Drawer bên phải để không chui ra sau rail 8 NGÀNH
        if (pt.x > safeRightX + 18) {
          return;
        }
        const nearRightEdge = pt.x > safeRightX - 115;

        const isSelected = node.code === selectedGeoCode;
        const matchingProd = allProducts.find((p) =>
          (p.primaryRegions || '')
            .split(',')
            .map((s) => s.trim().toUpperCase())
            .includes(node.code.toUpperCase())
        );
        const dotColor = sanitizeHexColor(
          matchingProd ? SECTOR_COLORS[matchingProd.sectorCode] || '#38bdf8' : '#38bdf8'
        );
        const rawProdTag = matchingProd
          ? (matchingProd.nameVi.length > 14 ? `${matchingProd.nameVi.slice(0, 13)}…` : matchingProd.nameVi)
          : '';
        const safeCode = escapeHtml(node.code);
        const safeName = escapeHtml(node.name);
        const safeProdTag = nearRightEdge ? '' : escapeHtml(rawProdTag);

        const icon = L.divIcon({
          className: '',
          html: `<div class="geo-marker-wrap ${isSelected ? 'selected' : ''} ${nearRightEdge ? 'flip-left' : ''}" data-geo="${safeCode}">
                   <span class="geo-marker-dot" style="background:${dotColor};box-shadow:0 0 8px ${dotColor}"></span>
                   <span>${safeName}</span>
                   ${safeProdTag ? `<span class="geo-prod-tag">${safeProdTag}</span>` : ''}
                 </div>`,
          iconSize: null,
          iconAnchor: nearRightEdge ? [8, 12] : [44, 12]
        });

        const marker = L.marker([node.lat, node.lng], { icon });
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
  }, [visibleMarkers, selectedGeoCode, allProducts, rightSafeInset]);

  const selectedGeo = useMemo(
    () => allNodes.find((n) => n.code === selectedGeoCode) || { code: 'VN', name: 'Việt Nam' },
    [allNodes, selectedGeoCode]
  );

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

  const windyRailRightPx = drawerOpen ? 394 : 14;

  return (
    <div className={`atlas-shell ${resolvedBasemap.isDark ? 'theme-dark' : 'theme-light'}`}>
      <div
        ref={mapContainerRef}
        data-testid="windy-map-container"
        style={{ position: 'absolute', inset: 0, zIndex: 100 }}
      />

      <WindyFlowCanvas
        map={mapReady}
        flows={flows}
        activeSector={activeSector}
        selectedGeoCode={selectedGeoCode}
        selectedProduct={selectedProduct}
        visibleMarkers={visibleMarkers}
        isDarkBasemap={resolvedBasemap.isDark}
        leftSafePx={leftDockOpen ? 336 : 36}
        rightSafePx={rightSafeInset}
        onSelectFlowBadge={handleSelectFlowBadge}
      />

      {/* COMPACT EXECUTIVE TOPBAR (52px) */}
      <header className="top-hud glass-panel" data-testid="executive-topbar">
        <div className="topbar-left">
          <div className="brand-logo">MF</div>
          <div className="brand-text">
            <div className="brand-title">MacroFlow Atlas</div>
            <div className="brand-kpis">
              <span className="kpi-pill" data-testid="kpi-products-count">{allProducts.length || 64}+ Sản phẩm</span>
              <span className="kpi-pill">{healthStats?.geoNodes || allNodes.length || 103} Vùng</span>
              <span className="kpi-pill">{healthStats?.flowEdges || flows.length || 984} Luồng</span>
              <button
                type="button"
                data-testid="topbar-autoscan-badge"
                className={`autoscan-pill ${scannerStatus?.autoScanEnabled === false ? 'paused' : ''}`}
                onClick={() => {
                  setActiveTab('scanner');
                  setDrawerOpen(true);
                }}
              >
                <span className="autoscan-dot" />
                <span>Auto-Scan {scannerStatus?.intervalHours || 6}h</span>
              </button>
            </div>
          </div>

          <nav className="breadcrumb-pill" data-testid="geo-breadcrumb">
            <button
              type="button"
              className="crumb-btn"
              onClick={() => {
                setSelectedGeoCode('VN');
                mapInstanceRef.current?.flyTo([16.5, 106.5], 4, { duration: 0.7 });
              }}
            >
              🌍 Toàn cầu
            </button>
            {breadcrumb.slice(-2).map((node) => (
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
                style={{ width: 138, padding: '3px 6px', fontSize: 11 }}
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
          <div className="basemap-switcher" data-testid="basemap-switcher">
            {FREE_BASEMAPS.map((bm) => (
              <button
                key={bm.id}
                type="button"
                data-testid={`basemap-btn-${bm.id}`}
                className={`basemap-btn ${basemapId === bm.id ? 'active' : ''}`}
                title={bm.label}
                onClick={() => setBasemapId(bm.id)}
              >
                {bm.shortLabel}
              </button>
            ))}
            <button
              type="button"
              data-testid="basemap-btn-custom"
              className={`basemap-btn ${basemapId === 'custom' ? 'active' : ''}`}
              onClick={() => setApiModalOpen(true)}
            >
              🔑 API Free
            </button>
          </div>

          <a
            href="https://minisso.onrender.com/portal"
            target="_blank"
            rel="noopener noreferrer"
            data-testid="portal-link"
            className="pill-btn portal-btn"
          >
            Portal ↗
          </a>
        </div>
      </header>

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
        onSelectSector={setActiveSector}
        onSelectSubIndustry={setActiveSubIndustry}
        flowCount={flows.length}
      />

      {/* ICONIC WINDY FLOATING SECTOR LAYER SWITCHER (ALWAYS VISIBLE ON MAP!) */}
      <SectorRail
        sectors={sectors}
        subIndustries={subIndustries}
        activeSector={activeSector}
        activeSubIndustry={activeSubIndustry}
        onSelectSector={setActiveSector}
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
        activeSector={activeSector}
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
        onSelectGeo={handleSelectGeo}
        scannerLogs={scannerLogs}
        scannerStatus={scannerStatus}
        busyAction={busyAction}
        onSyncWorldBank={handleSyncWorldBank}
        onRecomputeForecast={handleRecomputeForecast}
        onAddFlowEdge={handleAddFlowEdge}
        onReloadKnowledgePacks={handleReloadKnowledgePacks}
        onAnalyzeFullText={handleAnalyzeFullText}
      />

      {/* BOTTOM TIMELINE + LIVE YEAR PRODUCT STRIP */}
      <TimelineScrubber
        year={year}
        onYearChange={setYear}
        isPlaying={isPlaying}
        onTogglePlay={() => setIsPlaying((p) => !p)}
        scenario={scenario}
        onScenarioChange={setScenario}
        allProducts={allProducts}
        onSelectProduct={handleSelectProduct}
      />

      <ApiMapModal
        isOpen={apiModalOpen}
        onClose={() => setApiModalOpen(false)}
        customProvider={customProvider}
        customApiKey={customApiKey}
        onApplyCustomMap={handleApplyCustomMap}
      />

      {toastMsg && (
        <div
          data-testid="atlas-toast"
          className="glass-panel"
          style={{
            position: 'absolute',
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
  );
}
