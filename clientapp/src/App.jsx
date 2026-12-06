import { useEffect, useMemo, useRef, useState } from 'react';
import L from 'leaflet';
import {
  analyzeFullTextKnowledge,
  fetchBreadcrumb,
  fetchFlows,
  fetchForecastSeries,
  fetchGeoNodes,
  fetchInvestmentAdvice,
  fetchKnowledgeDossiers,
  fetchMacroEvents,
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
import WindyFlowCanvas from './components/WindyFlowCanvas';
import SectorRail from './components/SectorRail';
import TimelineScrubber, { TIMELINE_ANCHORS } from './components/TimelineScrubber';
import IntelligenceDrawer from './components/IntelligenceDrawer';

/** Xác định cấp hành chính phù hợp dựa trên mức thu phóng bản đồ Leaflet. */
function resolveLevelFromZoom(zoom) {
  if (zoom >= 12) return 4;
  if (zoom >= 9) return 3;
  if (zoom >= 6) return 2;
  return 1;
}

/** Mức thu phóng đích khi người dùng khoan sâu vào một nút địa lý. */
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

/**
 * Thành phần gốc của MacroFlow Atlas:
 * Bản đồ Windy-style + Canvas dòng chảy + Khoan sâu 5 cấp + 2 tầng ngành +
 * Cố vấn Đầu tư toàn cầu + Chuyển đổi ngành (Checkbox) + Kho Tri thức Đọc hiểu Toàn văn.
 */
export default function App() {
  const mapContainerRef = useRef(null);
  const mapInstanceRef = useRef(null);
  const markerLayerRef = useRef(null);

  const [mapReady, setMapReady] = useState(null);
  const [zoomLevel, setZoomLevel] = useState(5);

  const [allNodes, setAllNodes] = useState([]);
  const [sectors, setSectors] = useState([]);
  const [subIndustries, setSubIndustries] = useState([]);
  const [selectedGeoCode, setSelectedGeoCode] = useState('VN');
  const [breadcrumb, setBreadcrumb] = useState([]);
  const [childNodes, setChildNodes] = useState([]);

  const [year, setYear] = useState(2026);
  const [activeSector, setActiveSector] = useState('ALL');
  const [activeSubIndustry, setActiveSubIndustry] = useState('ALL');
  const [scenario, setScenario] = useState('baseline');
  const [isPlaying, setIsPlaying] = useState(false);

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

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [activeTab, setActiveTab] = useState('services');
  const [busyAction, setBusyAction] = useState('');
  const [toastMsg, setToastMsg] = useState('');

  const showToast = (msg) => {
    setToastMsg(msg);
    setTimeout(() => setToastMsg(''), 3500);
  };

  // 1. Khởi tạo bản đồ Leaflet tại [21.018, 105.846], zoom 5
  useEffect(() => {
    if (!mapContainerRef.current || mapInstanceRef.current) return;

    const map = L.map(mapContainerRef.current, {
      center: [21.018, 105.846],
      zoom: 5,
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

    const darkTiles = L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
      attribution: '&copy; OpenStreetMap &copy; CARTO | MacroFlow Atlas',
      subdomains: 'abcd',
      maxZoom: 19
    });
    darkTiles.on('tileerror', () => {});
    darkTiles.addTo(map);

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
    map.on('move moveend', syncMapMeta);
    map.on('zoomend', () => {
      setZoomLevel(map.getZoom());
      syncMapMeta();
    });

    setMapReady(map);

    return () => {
      if (window.__macroflowMap === map) {
        delete window.__macroflowMap;
      }
      map.remove();
      mapInstanceRef.current = null;
    };
  }, []);

  // 2. Tải danh mục nút địa lý, 8 nhóm ngành & 28+ phân ngành cụ thể
  useEffect(() => {
    Promise.all([
      fetchGeoNodes(),
      fetchSectors(),
      fetchSubIndustries(),
      fetchScannerLogs(),
      fetchScannerStatus().catch(() => null)
    ])
      .then(([nodesData, sectorsData, subsData, logsData, statusData]) => {
        setAllNodes(nodesData);
        setSectors(sectorsData);
        setSubIndustries(subsData);
        setScannerLogs(logsData);
        if (statusData) setScannerStatus(statusData);
      })
      .catch((err) => showToast(`Lỗi khởi tạo dữ liệu: ${err.message}`));
  }, []);

  // 3. Tải breadcrumb & nút con trực tiếp
  useEffect(() => {
    Promise.all([
      fetchBreadcrumb(selectedGeoCode).catch(() => []),
      fetchGeoNodes({ parentCode: selectedGeoCode }).catch(() => [])
    ]).then(([crumb, children]) => {
      setBreadcrumb(crumb);
      setChildNodes(children);
    });
  }, [selectedGeoCode]);

  // 4. Tải luồng dòng chảy từ DB server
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

  // 5. Tải phân tích Dịch vụ, Dự báo 10 năm, Cố vấn Đầu tư và Sự kiện vĩ mô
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

  // 6. Tải danh sách chuyển đổi ngành theo multi-checkbox vùng & khoảng năm
  useEffect(() => {
    fetchTransitions(transitionFilters)
      .then(setTransitions)
      .catch((err) => showToast(`Lỗi tải chuyển đổi ngành: ${err.message}`));
  }, [transitionFilters]);

  // 7. Tải kho hồ sơ tri thức toàn văn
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

  // 8. Phát tự động dòng thời gian (-3000 TCN -> 2036)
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

  // 9. Vẽ marker địa bàn động theo cấp zoom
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
        ? allNodes.find((n) => n.code === nodeOrCode)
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

  useEffect(() => {
    const layer = markerLayerRef.current;
    if (!layer) return;
    layer.clearLayers();

    visibleMarkers.forEach((node) => {
      const isSelected = node.code === selectedGeoCode;
      const icon = L.divIcon({
        className: '',
        html: `<div class="geo-marker-wrap ${isSelected ? 'selected' : ''}" data-geo="${node.code}">
                 <span class="geo-marker-dot"></span>
                 <span>${node.name}</span>
               </div>`,
        iconSize: null,
        iconAnchor: [40, 12]
      });

      const marker = L.marker([node.lat, node.lng], { icon });
      marker.on('click', () => handleSelectGeo(node));
      marker.addTo(layer);
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visibleMarkers, selectedGeoCode]);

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

  return (
    <div className="atlas-shell">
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
      />

      <header className="top-hud">
        <div className="brand-bar glass-panel">
          <div className="brand-logo">MF</div>
          <div>
            <div className="brand-title">MacroFlow Atlas</div>
            <div className="brand-sub">Bản đồ Luồng Kinh tế (-3000 TCN → 2036)</div>
          </div>
        </div>

        <nav className="breadcrumb-pill glass-panel" data-testid="geo-breadcrumb">
          <button
            type="button"
            className="crumb-btn"
            onClick={() => {
              setSelectedGeoCode('VN');
              mapInstanceRef.current?.flyTo([21.018, 105.846], 5, { duration: 0.7 });
            }}
          >
            🌍 Thế giới
          </button>

          {breadcrumb.map((node) => (
            <span key={node.code} style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              <span style={{ color: '#64748b' }}>›</span>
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
              style={{ width: 170, padding: '4px 8px', fontSize: 11.5, marginLeft: 4 }}
              value=""
              onChange={(e) => {
                if (e.target.value) handleSelectGeo(e.target.value);
              }}
            >
              <option value="">↳ Khoan sâu cấp con ({childNodes.length})</option>
              {childNodes.map((ch) => (
                <option key={ch.code} value={ch.code}>
                  {ch.name}
                </option>
              ))}
            </select>
          )}
        </nav>

        <div className="hud-actions glass-panel" style={{ padding: '6px 10px', borderRadius: 14 }}>
          <button
            type="button"
            data-testid="topbar-autoscan-badge"
            className={`autoscan-pill ${scannerStatus?.autoScanEnabled === false ? 'paused' : ''}`}
            title="Nhấn để mở bảng trạng thái quét tự động World Bank Open Data API"
            onClick={() => {
              setActiveTab('scanner');
              setDrawerOpen(true);
            }}
          >
            <span
              className="autoscan-dot"
              style={scannerStatus?.autoScanEnabled === false ? { background: '#94a3b8', boxShadow: 'none' } : undefined}
            />
            <span>
              Tự động quét World Bank API:{' '}
              {scannerStatus?.autoScanEnabled === false
                ? 'Tắt'
                : `Bật · ${scannerStatus?.intervalHours || 6}h/lần`}
            </span>
          </button>
          <span style={{ fontSize: 11, color: '#94a3b8' }} data-testid="zoom-level-indicator">
            Zoom {Math.round(zoomLevel)} · Cấp {displayLevel}
          </span>
          <button
            type="button"
            data-testid="quick-vn-btn"
            className="pill-btn"
            onClick={() => handleSelectGeo('VN')}
          >
            🇻🇳 Việt Nam
          </button>
        </div>
      </header>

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
        scannerLogs={scannerLogs}
        scannerStatus={scannerStatus}
        busyAction={busyAction}
        onSyncWorldBank={handleSyncWorldBank}
        onRecomputeForecast={handleRecomputeForecast}
        onAddFlowEdge={handleAddFlowEdge}
        onReloadKnowledgePacks={handleReloadKnowledgePacks}
        onAnalyzeFullText={handleAnalyzeFullText}
      />

      <SectorRail
        sectors={sectors}
        subIndustries={subIndustries}
        activeSector={activeSector}
        activeSubIndustry={activeSubIndustry}
        onSelectSector={setActiveSector}
        onSelectSubIndustry={setActiveSubIndustry}
        flowCount={flows.length}
      />

      <TimelineScrubber
        year={year}
        onYearChange={setYear}
        isPlaying={isPlaying}
        onTogglePlay={() => setIsPlaying((p) => !p)}
        scenario={scenario}
        onScenarioChange={setScenario}
      />

      {toastMsg && (
        <div
          data-testid="atlas-toast"
          className="glass-panel"
          style={{
            position: 'absolute',
            top: 72,
            left: '50%',
            transform: 'translateX(-50%)',
            zIndex: 1200,
            padding: '8px 16px',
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
